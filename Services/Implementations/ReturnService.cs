using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Return;
using TechStoreWebApi.Models.Entities.Inventory;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Entities.Return;
using TechStoreWebApi.Models.Enums;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Services.Implementations;

public sealed class ReturnService(
    IReturnRepository repository,
    ICurrentUserService currentUserService) : IReturnService
{
    public Task<ReturnDetailResponse> CreateAsync(
        CreateReturnRequest request,
        CancellationToken cancellationToken) =>
        repository.ExecuteInSerializableTransactionAsync(async ct =>
        {
            var userId = RequireUserId();
            var order = await repository.GetOrderForRequestAsync(
                request.OrderId, userId, ct)
                ?? throw new ReturnNotFoundException("Không tìm thấy đơn hàng.");

            if (order.Status is not (OrderStatus.Delivered or OrderStatus.Completed))
            {
                throw new ReturnConflictException(
                    "Chỉ có thể yêu cầu trả hàng cho đơn đã giao hoặc hoàn tất.");
            }

            if (await repository.HasOpenReturnForOrderAsync(order.Id, ct))
            {
                throw new ReturnConflictException(
                    "Đơn hàng đang có một yêu cầu trả hàng chưa kết thúc.");
            }

            if (request.Items is null || request.Items.Count == 0)
            {
                throw new ReturnBadRequestException(
                    "Phiếu trả hàng phải có ít nhất một dòng sản phẩm.");
            }

            var requestedItemIds = new HashSet<Guid>();
            foreach (var requestedItem in request.Items)
            {
                if (requestedItem.Quantity <= 0)
                {
                    throw new ReturnBadRequestException(
                        "Số lượng trả hàng phải lớn hơn 0.");
                }

                if (!requestedItemIds.Add(requestedItem.OrderItemId))
                {
                    throw new ReturnBadRequestException(
                        "Không được gửi trùng OrderItemId trong cùng một phiếu trả.");
                }
            }

            var previouslyReturned = await repository.GetCompletedReturnQuantitiesAsync(
                order.Id, ct);
            var orderItems = order.Items.ToDictionary(item => item.Id);
            foreach (var requestedItem in request.Items)
            {
                if (!orderItems.TryGetValue(requestedItem.OrderItemId, out var orderItem))
                {
                    throw new ReturnBadRequestException(
                        "Mỗi OrderItemId phải thuộc về đơn hàng được yêu cầu trả.");
                }

                previouslyReturned.TryGetValue(orderItem.Id, out var alreadyReturned);
                if (requestedItem.Quantity > orderItem.Quantity - alreadyReturned)
                {
                    throw new ReturnBadRequestException(
                        $"Số lượng trả vượt quá số lượng còn được trả cho sản phẩm '{orderItem.ProductNameSnapshot}'.");
                }
            }

            var reason = RequiredTrimmed(request.Reason, nameof(request.Reason));
            var now = DateTime.UtcNow;
            var returnRequest = new Return
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                RequestedByUserId = userId,
                Status = ReturnStatus.Requested,
                Reason = reason,
                RequestedAt = now,
                Items = request.Items.Select(item => new ReturnItem
                {
                    Id = Guid.NewGuid(),
                    OrderItemId = item.OrderItemId,
                    Quantity = item.Quantity,
                    Condition = RequiredTrimmed(
                        item.Condition, nameof(item.Condition), maximumLength: 50),
                    RestockQuantity = 0,
                    Note = OptionalTrimmed(item.Note)
                }).ToList()
            };

            await repository.AddAsync(returnRequest, ct);
            await repository.SaveChangesAsync(ct);
            var created = await repository.GetByIdForResponseAsync(returnRequest.Id, ct)
                ?? throw new InvalidOperationException(
                    "Phiếu trả hàng vừa được tạo nhưng không thể tải lại.");
            return ToDetailResponse(created);
        }, cancellationToken);

    public async Task<PagedResult<ReturnResponse>> ListMyReturnsAsync(
        PagedQuery query,
        string? status,
        CancellationToken cancellationToken)
    {
        var parsedStatus = ParseOptionalStatus(status);
        var result = await repository.ListForCustomerAsync(
            RequireUserId(), query, parsedStatus, cancellationToken);
        return ToPagedResult(result, query);
    }

    public async Task<PagedResult<ReturnResponse>> ListAllAsync(
        PagedQuery query,
        ReturnQueryFilter filter,
        CancellationToken cancellationToken)
    {
        RequireOperator(allowWarehouse: true);
        if (filter.Status.HasValue && !Enum.IsDefined(filter.Status.Value))
        {
            throw new ReturnBadRequestException(
                "Status không phải trạng thái phiếu trả hàng hợp lệ.");
        }

        if (filter.FromDate.HasValue && filter.ToDate.HasValue &&
            filter.FromDate.Value > filter.ToDate.Value)
        {
            throw new ReturnBadRequestException(
                "FromDate không được lớn hơn ToDate.");
        }

        var result = await repository.ListAllAsync(query, filter, cancellationToken);
        return ToPagedResult(result, query);
    }

    public async Task<ReturnDetailResponse> GetByIdAsync(
        Guid id, CancellationToken cancellationToken)
    {
        var userId = RequireUserId();
        var returnRequest = IsAdministrator() || currentUserService.IsInRole("WAREHOUSE_STAFF")
            ? await repository.GetByIdForReadAsync(id, cancellationToken)
            : await repository.GetByIdForCustomerReadAsync(id, userId, cancellationToken);
        return returnRequest is null
            ? throw new ReturnNotFoundException("Không tìm thấy phiếu trả hàng.")
            : ToDetailResponse(returnRequest);
    }

    public Task<ReturnDetailResponse> ApproveAsync(
        Guid id, CancellationToken cancellationToken) =>
        UpdateTrackedAsync(id, async (returnRequest, userId, now, ct) =>
        {
            RequireStatus(returnRequest, ReturnStatus.Requested);
            returnRequest.Status = ReturnStatus.Approved;
            returnRequest.ApprovedByUserId = userId;
            returnRequest.ApprovedAt = now;
            if (returnRequest.Order.Status == OrderStatus.Delivered)
            {
                ChangeOrderStatus(
                    returnRequest.Order, OrderStatus.Returning, userId, now,
                    $"Đã duyệt phiếu trả hàng {returnRequest.Id}.");
            }

            await repository.SaveChangesAsync(ct);
        }, cancellationToken);

    public Task<ReturnDetailResponse> RejectAsync(
        Guid id,
        RejectReturnRequest request,
        CancellationToken cancellationToken) =>
        UpdateTrackedAsync(id, async (returnRequest, userId, now, ct) =>
        {
            RequireStatus(returnRequest, ReturnStatus.Requested);
            returnRequest.Status = ReturnStatus.Rejected;
            returnRequest.ApprovedByUserId = userId;
            returnRequest.ApprovedAt = now;
            returnRequest.RejectionReason = OptionalTrimmed(request.RejectionReason);
            await repository.SaveChangesAsync(ct);
        }, cancellationToken);

    public Task<ReturnDetailResponse> MarkReturningAsync(
        Guid id, CancellationToken cancellationToken) =>
        UpdateTrackedAsync(id, async (returnRequest, _, _, ct) =>
        {
            RequireStatus(returnRequest, ReturnStatus.Approved);
            returnRequest.Status = ReturnStatus.Returning;
            await repository.SaveChangesAsync(ct);
        }, cancellationToken, allowWarehouse: true);

    public Task<ReturnDetailResponse> ReceiveAsync(
        Guid id,
        ReceiveReturnRequest request,
        CancellationToken cancellationToken) =>
        UpdateTrackedAsync(id, async (returnRequest, userId, now, ct) =>
        {
            if (returnRequest.Status is not (ReturnStatus.Approved or ReturnStatus.Returning))
            {
                throw new ReturnConflictException(
                    "Chỉ có thể nhận hàng khi phiếu ở trạng thái Approved hoặc Returning.");
            }

            if (request.Items is null)
            {
                throw new ReturnBadRequestException(
                    "Cần gửi danh sách kiểm tra các dòng hàng.");
            }

            var checksByItemId = new Dictionary<Guid, ReceiveReturnItemRequest>();
            foreach (var check in request.Items)
            {
                if (!checksByItemId.TryAdd(check.ReturnItemId, check))
                {
                    throw new ReturnBadRequestException(
                        "Không được gửi trùng ReturnItemId trong yêu cầu nhận hàng.");
                }
            }

            if (checksByItemId.Count != returnRequest.Items.Count ||
                returnRequest.Items.Any(item => !checksByItemId.ContainsKey(item.Id)))
            {
                throw new ReturnBadRequestException(
                    "Cần gửi thông tin kiểm tra cho tất cả các dòng hàng trong phiếu.");
            }

            var itemChecks = returnRequest.Items.Select(item =>
            {
                var check = checksByItemId[item.Id];
                if (check.RestockQuantity < 0 || check.RestockQuantity > item.Quantity)
                {
                    throw new ReturnBadRequestException(
                        "RestockQuantity phải nằm trong khoảng từ 0 đến Quantity của dòng trả hàng.");
                }

                return (ReturnItem: item, Check: check);
            }).ToArray();

            var inventories = await repository.GetTrackedInventoriesAsync(
                itemChecks
                    .Where(item => item.Check.RestockQuantity > 0)
                    .Select(item => item.ReturnItem.OrderItem.VariantId)
                    .Distinct()
                    .ToArray(),
                ct);
            var inventoriesByVariantId = inventories.ToDictionary(
                inventory => inventory.VariantId);
            var transactions = new List<InventoryTransaction>();

            foreach (var (returnItem, check) in itemChecks)
            {
                returnItem.Condition = RequiredTrimmed(
                    check.Condition, nameof(check.Condition), maximumLength: 50);
                returnItem.RestockQuantity = check.RestockQuantity;
                returnItem.Note = OptionalTrimmed(check.Note);
                if (check.RestockQuantity == 0)
                {
                    continue;
                }

                var variantId = returnItem.OrderItem.VariantId;
                if (!inventoriesByVariantId.TryGetValue(variantId, out var inventory))
                {
                    throw new ReturnConflictException(
                        $"Không tìm thấy tồn kho cho biến thể '{variantId}'.");
                }

                try
                {
                    inventory.OnHand = checked(inventory.OnHand + check.RestockQuantity);
                    inventory.Version = checked(inventory.Version + 1);
                }
                catch (OverflowException)
                {
                    throw new ReturnConflictException(
                        "Số lượng tồn kho vượt giới hạn và không thể cập nhật.");
                }

                inventory.UpdatedAt = now;
                transactions.Add(new InventoryTransaction
                {
                    Id = Guid.NewGuid(),
                    VariantId = variantId,
                    Type = InventoryTransactionType.Return,
                    OnHandDelta = check.RestockQuantity,
                    ReservedDelta = 0,
                    OrderId = returnRequest.OrderId,
                    CreatedByUserId = userId,
                    Note = $"Hoàn kho từ phiếu trả hàng {returnRequest.Id}",
                    CreatedAt = now
                });
            }

            returnRequest.Status = ReturnStatus.Received;
            returnRequest.ReceivedAt = now;
            await repository.AddInventoryTransactionsAsync(transactions, ct);
            await repository.SaveChangesAsync(ct);
        }, cancellationToken, allowWarehouse: true);

    public Task<ReturnDetailResponse> CompleteAsync(
        Guid id, CancellationToken cancellationToken) =>
        UpdateTrackedAsync(id, async (returnRequest, userId, now, ct) =>
        {
            RequireStatus(returnRequest, ReturnStatus.Received);
            returnRequest.Status = ReturnStatus.Completed;
            returnRequest.CompletedAt = now;
            if (returnRequest.Order.Status != OrderStatus.Returned)
            {
                ChangeOrderStatus(
                    returnRequest.Order, OrderStatus.Returned, userId, now,
                    $"Hoàn tất phiếu trả hàng {returnRequest.Id}; tồn kho đã xử lý khi nhận hàng.");
            }

            await repository.SaveChangesAsync(ct);
        }, cancellationToken);

    private Task<ReturnDetailResponse> UpdateTrackedAsync(
        Guid id,
        Func<Return, Guid, DateTime, CancellationToken, Task> update,
        CancellationToken cancellationToken, bool allowWarehouse = false) =>
        repository.ExecuteInSerializableTransactionAsync(async ct =>
        {
            RequireOperator(allowWarehouse);
            var returnRequest = await repository.GetTrackedByIdAsync(id, ct)
                ?? throw new ReturnNotFoundException("Không tìm thấy phiếu trả hàng.");
            var userId = RequireUserId();
            var now = DateTime.UtcNow;
            await update(returnRequest, userId, now, ct);
            return ToDetailResponse(returnRequest);
        }, cancellationToken);

    private Guid RequireUserId() =>
        currentUserService.UserId
        ?? throw new UnauthorizedAccessException(
            "Không thể xác định người dùng hiện tại.");

    private void RequireOperator(bool allowWarehouse)
    {
        if (!IsAdministrator() && !(allowWarehouse && currentUserService.IsInRole("WAREHOUSE_STAFF")))
        {
            throw new ReturnForbiddenException(
                "Chỉ OWNER hoặc ADMIN mới được thực hiện thao tác này.");
        }
    }

    private bool IsAdministrator() =>
        currentUserService.IsInRole("OWNER") ||
        currentUserService.IsInRole("ADMIN");

    private static void RequireStatus(Return returnRequest, ReturnStatus requiredStatus)
    {
        if (returnRequest.Status != requiredStatus)
        {
            throw new ReturnConflictException(
                $"Thao tác chỉ hợp lệ khi phiếu ở trạng thái {requiredStatus}.");
        }
    }

    private static string RequiredTrimmed(
        string value, string parameterName, int? maximumLength = null)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new ReturnBadRequestException($"{parameterName} không được để trống.");
        }

        if (maximumLength.HasValue && trimmed.Length > maximumLength.Value)
        {
            throw new ReturnBadRequestException(
                $"{parameterName} không được dài quá {maximumLength.Value} ký tự.");
        }

        return trimmed;
    }

    private static string? OptionalTrimmed(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static ReturnStatus? ParseOptionalStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return null;
        }

        return Enum.TryParse<ReturnStatus>(status.Trim(), true, out var parsed) &&
            Enum.IsDefined(parsed)
            ? parsed
            : throw new ReturnBadRequestException(
                "Status không phải trạng thái phiếu trả hàng hợp lệ.");
    }

    private static void ChangeOrderStatus(
        Order order,
        OrderStatus targetStatus,
        Guid changedByUserId,
        DateTime now,
        string note)
    {
        var previousStatus = order.Status;
        order.Status = targetStatus;
        order.UpdatedAt = now;
        order.StatusHistories.Add(new OrderStatusHistory
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            FromStatus = previousStatus,
            ToStatus = targetStatus,
            ChangedByUserId = changedByUserId,
            Source = "RETURN",
            Note = note,
            CreatedAt = now
        });
    }

    private static PagedResult<ReturnResponse> ToPagedResult(
        ReturnPageResult result, PagedQuery query) =>
        new(result.Items.Select(ToResponse).ToArray(),
            query.PageNumber,
            query.PageSize,
            result.TotalCount,
            result.TotalCount == 0
                ? 0
                : (int)Math.Ceiling(result.TotalCount / (double)query.PageSize));

    private static ReturnResponse ToResponse(Return returnRequest) =>
        new(
            returnRequest.Id,
            returnRequest.OrderId,
            returnRequest.Order.OrderCode,
            returnRequest.RequestedByUserId,
            returnRequest.RequestedByUser.FullName,
            returnRequest.RequestedByUser.Email,
            returnRequest.Status.ToString(),
            returnRequest.Reason,
            returnRequest.RejectionReason,
            ToUtcOffset(returnRequest.RequestedAt),
            ToUtcOffset(returnRequest.ApprovedAt),
            ToUtcOffset(returnRequest.ReceivedAt),
            ToUtcOffset(returnRequest.CompletedAt),
            returnRequest.Items.Count);

    private static ReturnDetailResponse ToDetailResponse(Return returnRequest) =>
        new(
            returnRequest.Id,
            returnRequest.OrderId,
            returnRequest.Order.OrderCode,
            returnRequest.RequestedByUserId,
            returnRequest.RequestedByUser.FullName,
            returnRequest.RequestedByUser.Email,
            returnRequest.Status.ToString(),
            returnRequest.Reason,
            returnRequest.RejectionReason,
            returnRequest.ApprovedByUserId,
            ToUtcOffset(returnRequest.RequestedAt),
            ToUtcOffset(returnRequest.ApprovedAt),
            ToUtcOffset(returnRequest.ReceivedAt),
            ToUtcOffset(returnRequest.CompletedAt),
            returnRequest.Items.Select(item => new ReturnItemResponse(
                item.Id,
                item.OrderItemId,
                item.OrderItem.SkuSnapshot,
                item.OrderItem.ProductNameSnapshot,
                item.OrderItem.VariantNameSnapshot,
                item.OrderItem.UnitPrice,
                item.Quantity,
                item.Condition,
                item.RestockQuantity,
                item.Note)).ToArray());

    private static DateTimeOffset ToUtcOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static DateTimeOffset? ToUtcOffset(DateTime? value) =>
        value.HasValue ? ToUtcOffset(value.Value) : null;
}
