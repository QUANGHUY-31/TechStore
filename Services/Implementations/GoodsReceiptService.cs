using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Supplier;
using TechStoreWebApi.Helpers;
using TechStoreWebApi.Models.Entities.Inventory;
using TechStoreWebApi.Models.Entities.Supplier;
using TechStoreWebApi.Models.Enums;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Services.Implementations;

public sealed class GoodsReceiptService(
    IGoodsReceiptRepository repository, ICurrentUserService currentUserService,
    INotificationWriter notifications) : IGoodsReceiptService
{
    public async Task<PagedResult<GoodsReceiptResponse>> ListAsync(
        PagedQuery query, GoodsReceiptQueryFilter filter, CancellationToken cancellationToken)
    {
        if (filter.FromDate.HasValue && filter.ToDate.HasValue && filter.FromDate > filter.ToDate)
        {
            throw new GoodsReceiptBadRequestException("Thời điểm bắt đầu không được lớn hơn thời điểm kết thúc.");
        }
        if (filter.Status.HasValue && !Enum.IsDefined(filter.Status.Value))
        {
            throw new GoodsReceiptBadRequestException("Trạng thái phiếu nhập không hợp lệ.");
        }

        var (items, totalCount) = await repository.ListAsync(query, filter, cancellationToken);
        return new PagedResult<GoodsReceiptResponse>(items.Select(ToResponse).ToArray(),
            query.PageNumber, query.PageSize, totalCount,
            (int)Math.Ceiling(totalCount / (double)query.PageSize));
    }

    public async Task<GoodsReceiptDetailResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        ToDetailResponse(await repository.GetByIdAsync(id, cancellationToken)
            ?? throw new GoodsReceiptNotFoundException("Không tìm thấy phiếu nhập kho."));

    public Task<GoodsReceiptDetailResponse> CreateAsync(
        CreateGoodsReceiptRequest request, CancellationToken cancellationToken) =>
        repository.ExecuteInSerializableTransactionAsync(async ct =>
        {
            var userId = RequireUserId();
            var items = CreateItems(request.Items);
            await ValidateReferencesAsync(request.SupplierId, items.Select(item => item.VariantId).ToArray(), ct);
            var now = DateTime.UtcNow;
            var receipt = new GoodsReceipt
            {
                ReceiptCode = $"GR-{now:yyyyMMdd}-{Guid.NewGuid():N}",
                SupplierId = request.SupplierId,
                CreatedByUserId = userId,
                Status = GoodsReceiptStatus.Draft,
                Note = NormalizeOptional(request.Note),
                CreatedAt = now,
                UpdatedAt = now,
                Items = items
            };
            await repository.AddAsync(receipt, ct);
            if (currentUserService.IsInRole(StaffAccess.Warehouse) &&
                !currentUserService.IsInRole("ADMIN") && !currentUserService.IsInRole("OWNER"))
            {
                await notifications.EnqueueAsync($"goods-receipt-created:{receipt.Id}", "GOODS_RECEIPT_PENDING_APPROVAL",
                    "Phiếu nhập kho chờ xác nhận", $"Nhân viên kho vừa tạo phiếu {receipt.ReceiptCode}.",
                    "GoodsReceipt", receipt.Id, ct);
            }
            await repository.SaveChangesAsync(ct);
            return await GetByIdAsync(receipt.Id, ct);
        }, cancellationToken);

    public Task<GoodsReceiptDetailResponse> UpdateAsync(
        Guid id, UpdateGoodsReceiptRequest request, CancellationToken cancellationToken) =>
        repository.ExecuteInSerializableTransactionAsync(async ct =>
        {
            var receipt = await RequireDraftAsync(id, ct);
            var items = CreateItems(request.Items);
            await ValidateReferencesAsync(request.SupplierId, items.Select(item => item.VariantId).ToArray(), ct);
            receipt.SupplierId = request.SupplierId;
            receipt.Note = NormalizeOptional(request.Note);
            receipt.UpdatedAt = DateTime.UtcNow;
            await repository.ReplaceItemsAsync(receipt, items, ct);
            await repository.SaveChangesAsync(ct);
            return await GetByIdAsync(id, ct);
        }, cancellationToken);

    public Task<GoodsReceiptDetailResponse> CompleteAsync(Guid id, CancellationToken cancellationToken) =>
        repository.ExecuteInSerializableTransactionAsync(async ct =>
        {
            var userId = RequireUserId();
            var receipt = await RequireDraftAsync(id, ct);
            if (receipt.Items.Count == 0)
            {
                throw new GoodsReceiptConflictException("Phiếu nhập phải có ít nhất một dòng hàng.");
            }

            await ValidateReferencesAsync(receipt.SupplierId,
                receipt.Items.Select(item => item.VariantId).ToArray(), ct, completing: true);
            var now = DateTime.UtcNow;
            var transactions = new List<InventoryTransaction>();
            // Cùng thứ tự khóa tồn kho giữa các phiếu để giảm nguy cơ deadlock.
            foreach (var item in receipt.Items.OrderBy(item => item.VariantId))
            {
                var inventory = await repository.GetTrackedInventoryAsync(item.VariantId, ct);
                if (inventory is null)
                {
                    inventory = new Inventory
                    {
                        VariantId = item.VariantId,
                        OnHand = 0,
                        Reserved = 0,
                        LowStockThreshold = 0,
                        Version = 0,
                        UpdatedAt = now
                    };
                    await repository.AddInventoryAsync(inventory, ct);
                }

                try
                {
                    inventory.OnHand = checked(inventory.OnHand + item.Quantity);
                    inventory.Version = checked(inventory.Version + 1);
                }
                catch (OverflowException)
                {
                    throw new GoodsReceiptConflictException("Số lượng hoặc phiên bản tồn kho vượt giới hạn lưu trữ.");
                }
                inventory.UpdatedAt = now;
                transactions.Add(new InventoryTransaction
                {
                    VariantId = item.VariantId,
                    Type = InventoryTransactionType.Import,
                    OnHandDelta = item.Quantity,
                    ReservedDelta = 0,
                    GoodsReceiptId = receipt.Id,
                    CreatedByUserId = userId,
                    Note = $"Nhập kho từ phiếu {receipt.ReceiptCode}",
                    CreatedAt = now
                });
            }

            await repository.AddInventoryTransactionsAsync(transactions, ct);
            receipt.Status = GoodsReceiptStatus.Completed;
            receipt.ReceivedAt = now;
            receipt.UpdatedAt = now;
            await repository.SaveChangesAsync(ct);
            return await GetByIdAsync(id, ct);
        }, cancellationToken);

    public async Task CancelAsync(Guid id, CancellationToken cancellationToken)
    {
        await repository.ExecuteInSerializableTransactionAsync(async ct =>
        {
            var receipt = await RequireDraftAsync(id, ct);
            receipt.Status = GoodsReceiptStatus.Cancelled;
            receipt.UpdatedAt = DateTime.UtcNow;
            await repository.SaveChangesAsync(ct);
            return true;
        }, cancellationToken);
    }

    private async Task<GoodsReceipt> RequireDraftAsync(Guid id, CancellationToken cancellationToken)
    {
        var receipt = await repository.GetTrackedByIdAsync(id, cancellationToken)
            ?? throw new GoodsReceiptNotFoundException("Không tìm thấy phiếu nhập kho.");
        if (receipt.Status != GoodsReceiptStatus.Draft)
        {
            throw new GoodsReceiptConflictException("Chỉ được thao tác với phiếu nhập kho ở trạng thái Draft.");
        }
        return receipt;
    }

    private async Task ValidateReferencesAsync(
        Guid supplierId, IReadOnlyCollection<Guid> variantIds, CancellationToken cancellationToken,
        bool completing = false)
    {
        var supplier = await repository.GetSupplierAsync(supplierId, cancellationToken);
        if (supplier is null || supplier.Status != "ACTIVE")
        {
            ThrowReferenceError("Nhà cung cấp không tồn tại hoặc đã ngừng hoạt động.", completing);
        }

        var variants = await repository.GetVariantsAsync(variantIds, cancellationToken);
        if (variants.Count != variantIds.Count || variants.Any(variant => variant.Status != "ACTIVE"))
        {
            ThrowReferenceError("Biến thể không tồn tại hoặc đã ngừng hoạt động.", completing);
        }
    }

    private static void ThrowReferenceError(string message, bool completing)
    {
        if (completing)
        {
            throw new GoodsReceiptConflictException($"{message} Vui lòng sửa phiếu trước khi hoàn thành.");
        }
        throw new GoodsReceiptBadRequestException(message);
    }

    private static List<GoodsReceiptItem> CreateItems(IReadOnlyList<GoodsReceiptItemRequest> items)
    {
        if (items is null || items.Count == 0)
        {
            throw new GoodsReceiptBadRequestException("Phiếu nhập phải có ít nhất một dòng hàng.");
        }

        var seen = new HashSet<Guid>();
        var result = new List<GoodsReceiptItem>(items.Count);
        foreach (var item in items)
        {
            if (item is null || item.VariantId == Guid.Empty || item.Quantity <= 0 ||
                item.UnitCost < 0 || item.UnitCost > 9999999999999999.99m)
            {
                throw new GoodsReceiptBadRequestException("Dòng hàng nhập có biến thể, số lượng hoặc đơn giá không hợp lệ.");
            }
            if (!seen.Add(item.VariantId))
            {
                throw new GoodsReceiptBadRequestException("Không được trùng biến thể trong cùng một phiếu nhập.");
            }
            result.Add(new GoodsReceiptItem
            {
                VariantId = item.VariantId,
                Quantity = item.Quantity,
                UnitCost = decimal.Round(item.UnitCost, 2, MidpointRounding.AwayFromZero)
            });
        }
        return result;
    }

    private Guid RequireUserId() =>
        currentUserService.UserId is { } userId && userId != Guid.Empty
            ? userId
            : throw new UnauthorizedAccessException("Không xác định được người dùng hiện tại.");

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static DateTimeOffset AsUtcOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static GoodsReceiptResponse ToResponse(GoodsReceipt receipt) =>
        new(receipt.Id, receipt.ReceiptCode, receipt.SupplierId, receipt.Supplier.Name,
            receipt.CreatedByUserId, receipt.Status.ToString(), receipt.Note,
            receipt.ReceivedAt.HasValue ? AsUtcOffset(receipt.ReceivedAt.Value) : null,
            AsUtcOffset(receipt.CreatedAt), AsUtcOffset(receipt.UpdatedAt));

    private static GoodsReceiptDetailResponse ToDetailResponse(GoodsReceipt receipt) =>
        new(receipt.Id, receipt.ReceiptCode, SupplierService.ToResponse(receipt.Supplier),
            receipt.CreatedByUserId, receipt.CreatedByUser.FullName, receipt.Status.ToString(), receipt.Note,
            receipt.ReceivedAt.HasValue ? AsUtcOffset(receipt.ReceivedAt.Value) : null,
            AsUtcOffset(receipt.CreatedAt), AsUtcOffset(receipt.UpdatedAt),
            receipt.Items.OrderBy(item => item.Id).Select(item => new GoodsReceiptItemResponse(
                item.Id, item.VariantId, item.Variant.Sku, item.Variant.VariantName, item.Variant.Product.Name,
                item.Quantity, item.UnitCost, checked(item.UnitCost * item.Quantity))).ToArray());
}
