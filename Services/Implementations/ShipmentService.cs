using System.Text.Json;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Shipping;
using TechStoreWebApi.Models.Entities.Inventory;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Entities.Shipping;
using TechStoreWebApi.Models.Enums;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;
using TechStoreWebApi.Services.Interfaces;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Services.Implementations;

public sealed class ShipmentService(
    IShipmentRepository repository,
    ICurrentUserService currentUserService,
    IOrderInventoryService orderInventoryService,
    IEnumerable<IShippingProvider> providers) : IShipmentService
{
    private readonly IReadOnlyDictionary<string, IShippingProvider> _providers =
        providers.ToDictionary(
            provider => provider.ProviderName,
            StringComparer.OrdinalIgnoreCase);

    public Task<ShipmentDetailResponse> CreateAsync(
        CreateShipmentRequest request,
        CancellationToken cancellationToken)
    {
        var providerName = NormalizeProviderName(request.Provider);
        return providerName == "GHN"
            ? CreateGhnShipmentAsync(request, cancellationToken)
            : CreateOtherShipmentAsync(
                request, providerName, cancellationToken);
    }

    private Task<ShipmentDetailResponse> CreateOtherShipmentAsync(
        CreateShipmentRequest request,
        string providerName,
        CancellationToken cancellationToken) =>
        repository.ExecuteInTransactionAsync(async ct =>
        {
            RequireShipmentOperator(allowWarehouse: true);
            var order = await repository.GetOrderTrackedForShipmentAsync(
                request.OrderId, ct)
                ?? throw new ShippingNotFoundException(
                    $"Không tìm thấy đơn hàng '{request.OrderId}'.");
            ValidateOrderCanBeShipped(order);

            if (await repository.HasNonCancelledShipmentForOrderAsync(order.Id, ct))
            {
                throw new ShippingConflictException(
                    "Đơn hàng đã có vận đơn chưa bị hủy.");
            }

            var provider = GetProvider(providerName);
            var now = DateTime.UtcNow;
            var shipment = CreateShipment(order, providerName, request, now);
            provider.ValidateCreateShipment(shipment, order, options: null);
            var creation = await provider.CreateShipmentAsync(
                shipment, order, options: null, ct);
            ApplyCreationResult(shipment, creation, order.ShippingFee);
            shipment.StatusHistories.Add(CreateShipmentHistory(
                shipment.Id,
                "created",
                ShipmentStatus.Created,
                "Vận đơn được tạo.",
                now,
                now));

            var orderUserId = RequireUserId();
            AdvanceOrderToReadyToShip(order, orderUserId, now);
            await repository.AddAsync(shipment, ct);
            await repository.SaveChangesAsync(ct);
            return ToDetailResponse(shipment);
        }, cancellationToken);

    private async Task<ShipmentDetailResponse> CreateGhnShipmentAsync(
        CreateShipmentRequest request,
        CancellationToken cancellationToken)
    {
        var provider = GetProvider("GHN");
        var shipment = await repository.ExecuteInTransactionAsync(async ct =>
        {
            RequireShipmentOperator(allowWarehouse: true);
            var order = await repository.GetOrderTrackedForShipmentAsync(
                request.OrderId, ct)
                ?? throw new ShippingNotFoundException(
                    $"Không tìm thấy đơn hàng '{request.OrderId}'.");
            ValidateOrderCanBeShipped(order);

            var pendingShipment = await repository.GetPendingGhnShipmentForOrderAsync(
                order.Id, ct);
            if (pendingShipment is not null)
            {
                var existingOptions = CreateGhnOptions(order, request);
                pendingShipment.ServiceCode =
                    NormalizeOptional(request.ServiceCode) ??
                    pendingShipment.ServiceCode;
                provider.ValidateCreateShipment(
                    pendingShipment, order, existingOptions);
                return pendingShipment;
            }

            if (await repository.HasNonCancelledShipmentForOrderAsync(order.Id, ct))
            {
                throw new ShippingConflictException(
                    "Đơn hàng đã có vận đơn chưa bị hủy.");
            }

            var now = DateTime.UtcNow;
            var newShipment = CreateShipment(order, "GHN", request, now);
            var creationOptions = CreateGhnOptions(order, request);
            provider.ValidateCreateShipment(
                newShipment, order, creationOptions);
            newShipment.StatusHistories.Add(CreateShipmentHistory(
                newShipment.Id,
                "GHN:create_requested",
                ShipmentStatus.Created,
                "Đang đăng ký vận đơn với GHN.",
                now,
                now));
            await repository.AddAsync(newShipment, ct);
            await repository.SaveChangesAsync(ct);
            return newShipment;
        }, cancellationToken);

        var options = CreateGhnOptions(shipment.Order, request);
        var creation = await provider.CreateShipmentAsync(
            shipment, shipment.Order, options, cancellationToken);

        return await repository.ExecuteInTransactionAsync(async ct =>
        {
            var trackedShipment = await repository.GetTrackedByIdAsync(
                shipment.Id, ct)
                ?? throw new ShippingNotFoundException(
                    "Không tìm thấy bản ghi vận đơn đã khởi tạo.");
            ApplyCreationResult(
                trackedShipment, creation, trackedShipment.Order.ShippingFee);
            AdvanceOrderToReadyToShip(
                trackedShipment.Order, RequireUserId(), DateTime.UtcNow);
            await repository.SaveChangesAsync(ct);
            return ToDetailResponse(trackedShipment);
        }, cancellationToken);
    }

    public async Task<PagedResult<ShipmentDetailResponse>> ListAllAsync(
        PagedQuery query,
        string? status,
        CancellationToken cancellationToken)
    {
        RequireShipmentOperator(allowWarehouse: true);

        ShipmentStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<ShipmentStatus>(status.Trim(), true, out var parsed))
            {
                throw new ShippingBadRequestException(
                    $"Trạng thái vận đơn '{status}' không hợp lệ.");
            }
            parsedStatus = parsed;
        }

        var (items, totalCount) = await repository.ListAllAsync(
            query, parsedStatus, cancellationToken);

        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)query.PageSize);

        var responseItems = items.Select(ToDetailResponse).ToArray();
        return new PagedResult<ShipmentDetailResponse>(
            responseItems,
            query.PageNumber,
            query.PageSize,
            totalCount,
            totalPages);
    }

    public async Task<IReadOnlyList<ShipmentDetailResponse>> GetForOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        await EnsureCanReadOrderAsync(orderId, cancellationToken);
        var shipments = await repository.GetForOrderAsync(orderId, cancellationToken);
        return shipments.Select(ToDetailResponse).ToArray();
    }

    public async Task<ShipmentDetailResponse> GetByIdAsync(
        Guid shipmentId,
        CancellationToken cancellationToken)
    {
        var shipment = await repository.GetByIdForReadAsync(
            shipmentId, cancellationToken)
            ?? throw new ShippingNotFoundException(
                $"Không tìm thấy vận đơn '{shipmentId}'.");
        await EnsureCanReadOrderAsync(shipment.OrderId, cancellationToken);
        return ToDetailResponse(shipment);
    }

    public async Task<ShipmentTrackingResponse> GetTrackingAsync(
        string trackingCode,
        CancellationToken cancellationToken)
    {
        var normalizedCode = trackingCode.Trim();
        if (normalizedCode.Length == 0 || normalizedCode.Length > 150)
        {
            throw new ShippingBadRequestException(
                "Mã vận đơn phải có độ dài từ 1 đến 150 ký tự.");
        }

        var shipment = await repository.GetByTrackingCodeAsync(
            normalizedCode, cancellationToken)
            ?? throw new ShippingNotFoundException(
                "Không tìm thấy vận đơn với mã tra cứu đã cung cấp.");
        if (string.Equals(shipment.Provider, "GHN", StringComparison.OrdinalIgnoreCase))
        {
            var trackingProvider = GetProvider("GHN");
            var providerTracking = await trackingProvider.GetTrackingAsync(
                normalizedCode, cancellationToken);
            if (providerTracking is not null)
            {
                if (!string.Equals(
                        providerTracking.TrackingCode,
                        normalizedCode,
                        StringComparison.Ordinal))
                {
                    throw new ShippingProviderException(
                        "Mã vận đơn GHN trả về không khớp mã đang tra cứu.");
                }

                if (providerTracking.InternalStatus.HasValue)
                {
                    await ApplyProviderStatusAsync(
                        shipment.Id,
                        "tracking",
                        providerTracking.ProviderStatus,
                        providerTracking.Description,
                        providerTracking.OccurredAt,
                        providerTracking.InternalStatus.Value,
                        cancellationToken);
                }
            }

            shipment = await repository.GetByTrackingCodeAsync(
                normalizedCode, cancellationToken)
                ?? throw new ShippingNotFoundException(
                    "Không tìm thấy vận đơn sau khi đồng bộ trạng thái GHN.");
        }

        return new ShipmentTrackingResponse(
            shipment.TrackingCode ?? normalizedCode,
            shipment.Provider,
            shipment.Status.ToString(),
            ToUtcOffset(shipment.EstimatedDeliveryAt),
            ToUtcOffset(shipment.HandedOverAt),
            ToUtcOffset(shipment.DeliveredAt),
            ToHistoryResponses(shipment.StatusHistories));
    }

    public Task<ShipmentDetailResponse> UpdateStatusAsync(
        Guid shipmentId,
        UpdateShipmentStatusRequest request,
        CancellationToken cancellationToken) =>
        repository.ExecuteInTransactionAsync(async ct =>
        {
            RequireShipmentOperator(allowWarehouse: false);
            var targetStatus = ParseStatus(request.Status);
            if (targetStatus == ShipmentStatus.Cancelled)
            {
                throw new ShippingBadRequestException(
                    "Hãy sử dụng endpoint hủy vận đơn dành riêng cho quản trị viên.");
            }

            var shipment = await repository.GetTrackedByIdAsync(shipmentId, ct)
                ?? throw new ShippingNotFoundException(
                    $"Không tìm thấy vận đơn '{shipmentId}'.");
            if (shipment.Status != targetStatus &&
                !IsAllowedShipmentTransition(shipment.Status, targetStatus))
            {
                throw new ShippingConflictException(
                    $"Không thể chuyển vận đơn từ {shipment.Status} sang {targetStatus}.");
            }

            if (shipment.Status == targetStatus)
            {
                return ToDetailResponse(shipment);
            }

            var now = DateTime.UtcNow;
            ApplyShipmentStatus(shipment, targetStatus, now);
            var transactions = SynchronizeOrderStatus(
                shipment,
                targetStatus,
                RequireUserId(),
                GetActorSource(),
                now);
            if (transactions.Count > 0)
            {
                await repository.AddInventoryTransactionsAsync(transactions, ct);
            }

            shipment.UpdatedAt = now;
            shipment.StatusHistories.Add(CreateShipmentHistory(
                shipment.Id,
                NormalizeOptional(request.ProviderStatus) ?? targetStatus.ToString(),
                targetStatus,
                NormalizeOptional(request.Description),
                request.OccurredAt?.UtcDateTime ?? now,
                now));
            await repository.SaveChangesAsync(ct);
            return ToDetailResponse(shipment);
        }, cancellationToken);

    public Task CancelAsync(Guid shipmentId, CancellationToken cancellationToken) =>
        CancelShipmentAsync(shipmentId, cancellationToken);

    private async Task CancelShipmentAsync(
        Guid shipmentId,
        CancellationToken cancellationToken)
    {
        var shipment = await repository.ExecuteInTransactionAsync(async ct =>
        {
            RequireAdmin();
            var trackedShipment = await repository.GetTrackedByIdAsync(
                shipmentId, ct)
                ?? throw new ShippingNotFoundException(
                    $"Không tìm thấy vận đơn '{shipmentId}'.");
            EnsureShipmentCanBeCancelled(trackedShipment);
            return trackedShipment;
        }, cancellationToken);

        var provider = GetProvider(shipment.Provider);
        var cancelResult = await provider.CancelShipmentAsync(
            shipment, cancellationToken);
        if (!cancelResult.Cancelled)
        {
            throw new ShippingConflictException(
                "Đối tác vận chuyển không xác nhận yêu cầu hủy vận đơn.");
        }

        await repository.ExecuteInTransactionAsync(async ct =>
        {
            RequireAdmin();
            var trackedShipment = await repository.GetTrackedByIdAsync(
                shipmentId, ct)
                ?? throw new ShippingNotFoundException(
                    $"Không tìm thấy vận đơn '{shipmentId}'.");
            if (trackedShipment.Status == ShipmentStatus.Cancelled)
            {
                return true;
            }

            EnsureShipmentCanBeCancelled(trackedShipment);
            var now = DateTime.UtcNow;
            ApplyShipmentStatus(trackedShipment, ShipmentStatus.Cancelled, now);
            trackedShipment.StatusHistories.Add(CreateShipmentHistory(
                trackedShipment.Id,
                $"{trackedShipment.Provider}:cancel",
                ShipmentStatus.Cancelled,
                "Vận đơn được hủy bởi quản trị viên trước khi bàn giao.",
                now,
                now));
            await repository.SaveChangesAsync(ct);
            return true;
        }, cancellationToken);
    }

    public async Task<ShipmentWebhookResponse> ProcessWebhookAsync(
        string providerName,
        JsonElement payload,
        CancellationToken cancellationToken)
    {
        var normalizedProvider = NormalizeProviderName(providerName);
        var provider = GetProvider(normalizedProvider);
        var webhook = await provider.ProcessWebhookAsync(payload, cancellationToken);

        return await repository.ExecuteInTransactionAsync(async ct =>
        {
            var shipment = await repository.GetTrackedByProviderOrderCodeAsync(
                    normalizedProvider,
                    webhook.ProviderOrderCode,
                    ct)
                ?? await repository.GetTrackedByProviderClientOrderCodeAsync(
                    normalizedProvider,
                    webhook.ClientOrderCode ?? string.Empty,
                    ct)
                ?? throw new ShippingNotFoundException(
                    "Không tìm thấy vận đơn tương ứng với mã callback của đối tác.");
            if (!string.Equals(
                    shipment.Order.OrderCode,
                    webhook.ClientOrderCode,
                    StringComparison.Ordinal))
            {
                throw new ShippingBadRequestException(
                    "ClientOrderCode trong callback không khớp vận đơn.");
            }

            if (shipment.ProviderOrderCode is not null &&
                !string.Equals(
                    shipment.ProviderOrderCode,
                    webhook.ProviderOrderCode,
                    StringComparison.Ordinal))
            {
                throw new ShippingConflictException(
                    "OrderCode trong callback không khớp mã GHN đã lưu.");
            }

            shipment.ProviderOrderCode = webhook.ProviderOrderCode;
            shipment.TrackingCode = webhook.ProviderOrderCode;
            if (webhook.ShippingFee.HasValue)
            {
                if (webhook.ShippingFee.Value < 0)
                {
                    throw new ShippingBadRequestException(
                        "TotalFee trong callback GHN không hợp lệ.");
                }

                shipment.ShippingFee = webhook.ShippingFee.Value;
            }

            if (webhook.InternalStatus is null)
            {
                shipment.UpdatedAt = DateTime.UtcNow;
                await repository.SaveChangesAsync(ct);
                return new ShipmentWebhookResponse(
                    Accepted: true,
                    Duplicate: false,
                    Ignored: true,
                    "Callback GHN đã được xác thực; sự kiện không đổi trạng thái nội bộ.");
            }

            var eventPrefix = webhook.ProviderStatus;
            if (await repository.WebhookEventExistsAsync(
                    shipment.Id,
                    eventPrefix,
                    webhook.OccurredAt,
                    ct))
            {
                return new ShipmentWebhookResponse(
                    Accepted: true,
                    Duplicate: true,
                    Ignored: false,
                    "Callback trùng lặp đã được xác nhận.");
            }

            var latestOccurredAt = GetLatestRelevantOccurredAt(shipment);
            if (latestOccurredAt.HasValue &&
                webhook.OccurredAt < latestOccurredAt.Value)
            {
                return new ShipmentWebhookResponse(
                    Accepted: true,
                    Duplicate: false,
                    Ignored: true,
                    "Callback cũ hơn trạng thái đã ghi nhận nên được bỏ qua.");
            }

            var targetStatus = webhook.InternalStatus.Value;
            if (shipment.Status != targetStatus &&
                !IsAllowedShipmentTransition(shipment.Status, targetStatus))
            {
                throw new ShippingConflictException(
                    $"Callback không thể chuyển vận đơn từ {shipment.Status} sang {targetStatus}.");
            }

            var now = DateTime.UtcNow;
            var transactions = new List<InventoryTransaction>();
            if (shipment.Status != targetStatus)
            {
                ApplyShipmentStatus(shipment, targetStatus, now);
                transactions = SynchronizeOrderStatus(
                    shipment, targetStatus, null, "SYSTEM", now);
            }

            shipment.StatusHistories.Add(CreateShipmentHistory(
                shipment.Id,
                webhook.ProviderStatus,
                targetStatus,
                webhook.Description,
                webhook.OccurredAt,
                now));
            shipment.UpdatedAt = now;
            if (transactions.Count > 0)
            {
                await repository.AddInventoryTransactionsAsync(transactions, ct);
            }

            await repository.SaveChangesAsync(ct);
            return new ShipmentWebhookResponse(
                Accepted: true,
                Duplicate: false,
                Ignored: false,
                "Callback GHN đã được xác thực và xử lý.");
        }, cancellationToken);
    }

    private async Task ApplyProviderStatusAsync(
        Guid shipmentId,
        string eventType,
        string providerStatus,
        string? description,
        DateTime occurredAt,
        ShipmentStatus targetStatus,
        CancellationToken cancellationToken) =>
        _ = await repository.ExecuteInTransactionAsync(async ct =>
        {
            var shipment = await repository.GetTrackedByIdAsync(shipmentId, ct)
                ?? throw new ShippingNotFoundException(
                    $"Không tìm thấy vận đơn '{shipmentId}'.");
            if (!string.Equals(
                    shipment.Provider, "GHN", StringComparison.OrdinalIgnoreCase))
            {
                throw new ShippingConflictException(
                    "Nhà vận chuyển của vận đơn không khớp phản hồi GHN.");
            }

            var providerHistory = $"GHN:{eventType}:{providerStatus}";
            if (await repository.WebhookEventExistsAsync(
                    shipment.Id, providerHistory, occurredAt, ct) ||
                shipment.StatusHistories.Any(history =>
                    history.InternalStatus == targetStatus &&
                    history.OccurredAt == occurredAt))
            {
                return true;
            }

            var latestOccurredAt = GetLatestRelevantOccurredAt(shipment);
            if (latestOccurredAt.HasValue &&
                occurredAt < latestOccurredAt.Value)
            {
                return true;
            }

            if (shipment.Status != targetStatus &&
                !IsAllowedShipmentTransition(shipment.Status, targetStatus))
            {
                if (IsStaleShipmentTransition(shipment.Status, targetStatus))
                {
                    return true;
                }

                throw new ShippingConflictException(
                    $"GHN không thể chuyển vận đơn từ {shipment.Status} sang {targetStatus}.");
            }

            var now = DateTime.UtcNow;
            var transactions = new List<InventoryTransaction>();
            if (shipment.Status != targetStatus)
            {
                ApplyShipmentStatus(shipment, targetStatus, now);
                transactions = SynchronizeOrderStatus(
                    shipment, targetStatus, null, "SYSTEM", now);
            }

            shipment.StatusHistories.Add(CreateShipmentHistory(
                shipment.Id,
                providerHistory,
                targetStatus,
                description,
                occurredAt,
                now));
            shipment.UpdatedAt = now;
            if (transactions.Count > 0)
            {
                await repository.AddInventoryTransactionsAsync(transactions, ct);
            }

            await repository.SaveChangesAsync(ct);
            return true;
        }, cancellationToken);

    private static Shipment CreateShipment(
        Order order,
        string providerName,
        CreateShipmentRequest request,
        DateTime now) =>
        new()
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            Order = order,
            Provider = providerName,
            ServiceCode = NormalizeOptional(request.ServiceCode),
            ShippingFee = order.ShippingFee,
            Status = ShipmentStatus.Created,
            CreatedAt = now,
            UpdatedAt = now
        };

    private static ShippingCreationOptions CreateGhnOptions(
        Order order,
        CreateShipmentRequest request) =>
        new(
            CalculateCodAmount(order),
            NormalizeOptional(request.RequiredNote),
            request.ParcelLengthCm,
            request.ParcelWidthCm,
            request.ParcelHeightCm);

    private static int CalculateCodAmount(Order order)
    {
        var paidAmount = order.Payments
            .Where(payment => payment.Status == PaymentStatus.Paid)
            .Sum(payment => payment.Amount);
        if (paidAmount < 0 || paidAmount > order.GrandTotal)
        {
            throw new ShippingConflictException(
                "Các giao dịch đã thanh toán không khớp tổng tiền đơn hàng.");
        }

        var remainingAmount = order.GrandTotal - paidAmount;
        if (remainingAmount < 0 ||
            remainingAmount > 50_000_000 ||
            remainingAmount != decimal.Truncate(remainingAmount) ||
            remainingAmount > int.MaxValue)
        {
            throw new ShippingConflictException(
                "Số tiền còn phải thu không nằm trong giới hạn COD của GHN.");
        }

        if (remainingAmount == 0)
        {
            return 0;
        }

        var hasPendingCodPayment = order.Payments.Any(payment =>
            payment.Method == PaymentMethod.Cod &&
            payment.Status == PaymentStatus.Pending);
        if (!hasPendingCodPayment)
        {
            throw new ShippingConflictException(
                "Không thể xác định tiền COD: đơn còn dư nợ nhưng không có giao dịch COD đang chờ.");
        }

        return decimal.ToInt32(remainingAmount);
    }

    private static void ApplyCreationResult(
        Shipment shipment,
        ShippingCreationResult creation,
        decimal fallbackShippingFee)
    {
        shipment.ProviderOrderCode = creation.ProviderOrderCode;
        shipment.TrackingCode = creation.TrackingCode;
        shipment.EstimatedDeliveryAt = creation.EstimatedDeliveryAt;
        shipment.ServiceCode = creation.ServiceCode ?? shipment.ServiceCode;
        shipment.ShippingFee = creation.ShippingFee ?? fallbackShippingFee;
        shipment.UpdatedAt = DateTime.UtcNow;
    }

    private static void ValidateOrderCanBeShipped(Order order)
    {
        if (order.Status is not (
                OrderStatus.Confirmed or
                OrderStatus.Packing or
                OrderStatus.ReadyToShip))
        {
            throw new ShippingConflictException(
                $"Không thể tạo vận đơn khi đơn hàng đang ở trạng thái {order.Status}.");
        }

        if (order.ShippingFee < 0 || order.GrandTotal < 0)
        {
            throw new ShippingConflictException(
                "Tổng tiền hoặc phí vận chuyển của đơn hàng không hợp lệ.");
        }
    }

    private static void EnsureShipmentCanBeCancelled(Shipment shipment)
    {
        if (shipment.HandedOverAt.HasValue ||
            shipment.Status is not (
                ShipmentStatus.Created or ShipmentStatus.ReadyForPickup))
        {
            throw new ShippingConflictException(
                "Chỉ có thể hủy vận đơn trước khi bàn giao cho đơn vị vận chuyển.");
        }
    }

    private static bool IsStaleShipmentTransition(
        ShipmentStatus current,
        ShipmentStatus target) =>
        current switch
        {
            ShipmentStatus.PickedUp => target is
                ShipmentStatus.Created or ShipmentStatus.ReadyForPickup,
            ShipmentStatus.InTransit => target is
                ShipmentStatus.Created or ShipmentStatus.ReadyForPickup or
                    ShipmentStatus.PickedUp,
            ShipmentStatus.Delivering => target is
                ShipmentStatus.Created or ShipmentStatus.ReadyForPickup or
                    ShipmentStatus.PickedUp or ShipmentStatus.InTransit,
            ShipmentStatus.Delivered => target is not (
                ShipmentStatus.Returning or ShipmentStatus.Returned or
                ShipmentStatus.Cancelled),
            ShipmentStatus.Returning => target is
                ShipmentStatus.Created or ShipmentStatus.ReadyForPickup or
                    ShipmentStatus.PickedUp or ShipmentStatus.InTransit or
                    ShipmentStatus.Delivering or ShipmentStatus.Delivered or
                    ShipmentStatus.DeliveryFailed,
            ShipmentStatus.Returned or ShipmentStatus.Cancelled => true,
            _ => false
        };

    private static DateTime? GetLatestRelevantOccurredAt(Shipment shipment) =>
        shipment.StatusHistories
            .Where(history => history.ProviderStatus != "GHN:create_requested")
            .Select(history => (DateTime?)history.OccurredAt)
            .Max();

    private async Task EnsureCanReadOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        if (IsShipperOrAdmin() || currentUserService.IsInRole("WAREHOUSE_STAFF"))
        {
            return;
        }

        var currentUserId = RequireUserId();
        var orderCustomerId = await repository.GetOrderCustomerIdAsync(
            orderId, cancellationToken);
        if (!orderCustomerId.HasValue)
        {
            throw new ShippingNotFoundException(
                $"Không tìm thấy đơn hàng '{orderId}'.");
        }

        if (orderCustomerId.Value != currentUserId)
        {
            throw new ShippingForbiddenException(
                "Bạn không có quyền xem vận đơn của đơn hàng này.");
        }
    }

    private void AdvanceOrderToReadyToShip(
        Order order,
        Guid changedByUserId,
        DateTime now)
    {
        if (order.Status == OrderStatus.Confirmed)
        {
            ChangeOrderStatus(
                order,
                OrderStatus.Packing,
                changedByUserId,
                GetActorSource(),
                "Đơn hàng được chuyển sang đóng gói khi tạo vận đơn.",
                now);
        }

        if (order.Status == OrderStatus.Packing)
        {
            ChangeOrderStatus(
                order,
                OrderStatus.ReadyToShip,
                changedByUserId,
                GetActorSource(),
                "Đơn hàng sẵn sàng bàn giao cho đơn vị vận chuyển.",
                now);
        }
    }

    private List<InventoryTransaction> SynchronizeOrderStatus(
        Shipment shipment,
        ShipmentStatus shipmentStatus,
        Guid? changedByUserId,
        string source,
        DateTime now)
    {
        var targetOrderStatus = shipmentStatus switch
        {
            ShipmentStatus.PickedUp or ShipmentStatus.InTransit or
                ShipmentStatus.Delivering => OrderStatus.Shipped,
            ShipmentStatus.Delivered => OrderStatus.Delivered,
            ShipmentStatus.DeliveryFailed => OrderStatus.DeliveryFailed,
            ShipmentStatus.Returning => OrderStatus.Returning,
            ShipmentStatus.Returned => OrderStatus.Returned,
            _ => (OrderStatus?)null
        };
        if (!targetOrderStatus.HasValue)
        {
            return [];
        }

        var order = shipment.Order;
        if (order.Status is OrderStatus.Completed or OrderStatus.Cancelled or OrderStatus.Returned)
        {
            return [];
        }

        var path = FindOrderStatusPath(order.Status, targetOrderStatus.Value);
        if (path is null)
        {
            if (IsStaleOrderStatus(order.Status, targetOrderStatus.Value))
            {
                return [];
            }

            throw new ShippingConflictException(
                $"Không thể đồng bộ đơn hàng từ {order.Status} sang {targetOrderStatus.Value}.");
        }

        var transactions = new List<InventoryTransaction>();
        foreach (var nextStatus in path)
        {
            var previousStatus = order.Status;
            if (nextStatus == OrderStatus.Shipped)
            {
                try
                {
                    transactions.AddRange(orderInventoryService.ConsumeReservations(
                        order, previousStatus, changedByUserId, now));
                }
                catch (OrderConflictException exception)
                {
                    throw new ShippingConflictException(exception.Message);
                }
            }
            else if (nextStatus == OrderStatus.Returned)
            {
                try
                {
                    transactions.AddRange(orderInventoryService.RestockReturnedItems(
                        order, changedByUserId, now));
                }
                catch (OrderConflictException exception)
                {
                    throw new ShippingConflictException(exception.Message);
                }
            }

            ChangeOrderStatus(
                order,
                nextStatus,
                changedByUserId,
                source,
                $"Đồng bộ theo vận đơn {shipment.TrackingCode ?? shipment.Id.ToString()}.",
                now);
        }

        return transactions;
    }

    private static IReadOnlyList<OrderStatus>? FindOrderStatusPath(
        OrderStatus source,
        OrderStatus destination)
    {
        if (source == destination)
        {
            return [];
        }

        var queue = new Queue<(OrderStatus Status, IReadOnlyList<OrderStatus> Path)>();
        var visited = new HashSet<OrderStatus> { source };
        queue.Enqueue((source, Array.Empty<OrderStatus>()));
        while (queue.TryDequeue(out var current))
        {
            foreach (var next in GetNextOrderStatuses(current.Status))
            {
                if (!visited.Add(next))
                {
                    continue;
                }

                var path = current.Path.Append(next).ToArray();
                if (next == destination)
                {
                    return path;
                }

                queue.Enqueue((next, path));
            }
        }

        return null;
    }

    private static IEnumerable<OrderStatus> GetNextOrderStatuses(OrderStatus status) =>
        status switch
        {
            OrderStatus.PendingPayment => [OrderStatus.Confirmed],
            OrderStatus.Confirmed => [OrderStatus.Packing],
            OrderStatus.Packing => [OrderStatus.ReadyToShip],
            OrderStatus.ReadyToShip => [OrderStatus.Shipped],
            OrderStatus.Shipped =>
                [OrderStatus.Delivered, OrderStatus.DeliveryFailed, OrderStatus.Returning],
            OrderStatus.Delivered => [OrderStatus.Completed, OrderStatus.Returning],
            OrderStatus.DeliveryFailed =>
                [OrderStatus.Delivered, OrderStatus.Returned, OrderStatus.Returning],
            OrderStatus.Returning => [OrderStatus.Returned],
            _ => []
        };

    private static bool IsStaleOrderStatus(
        OrderStatus current,
        OrderStatus target) =>
        target switch
        {
            OrderStatus.Shipped => current is
                OrderStatus.DeliveryFailed or OrderStatus.Delivered or
                OrderStatus.Returning or OrderStatus.Returned or OrderStatus.Completed,
            OrderStatus.Delivered => current is
                OrderStatus.Returning or OrderStatus.Returned or OrderStatus.Completed,
            OrderStatus.DeliveryFailed => current is
                OrderStatus.Delivered or OrderStatus.Returning or
                OrderStatus.Returned or OrderStatus.Completed,
            OrderStatus.Returning => current == OrderStatus.Returned,
            _ => false
        };

    private static void ChangeOrderStatus(
        Order order,
        OrderStatus targetStatus,
        Guid? changedByUserId,
        string source,
        string? note,
        DateTime now)
    {
        var previousStatus = order.Status;
        order.Status = targetStatus;
        order.UpdatedAt = now;
        if (targetStatus == OrderStatus.Confirmed)
        {
            order.ConfirmedAt = now;
        }

        order.StatusHistories.Add(new OrderStatusHistory
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            FromStatus = previousStatus,
            ToStatus = targetStatus,
            ChangedByUserId = changedByUserId,
            Source = source,
            Note = note,
            CreatedAt = now
        });
    }

    private static void ApplyShipmentStatus(
        Shipment shipment,
        ShipmentStatus targetStatus,
        DateTime now)
    {
        shipment.Status = targetStatus;
        if (targetStatus is ShipmentStatus.PickedUp or ShipmentStatus.InTransit or
            ShipmentStatus.Delivering or ShipmentStatus.Delivered)
        {
            shipment.HandedOverAt ??= now;
        }

        if (targetStatus == ShipmentStatus.Delivered)
        {
            shipment.DeliveredAt ??= now;
        }

        shipment.UpdatedAt = now;
    }

    private static bool IsAllowedShipmentTransition(
        ShipmentStatus from,
        ShipmentStatus to) =>
        (from, to) switch
        {
            (ShipmentStatus.Created, ShipmentStatus.ReadyForPickup or
                ShipmentStatus.PickedUp or ShipmentStatus.Cancelled) => true,
            (ShipmentStatus.ReadyForPickup, ShipmentStatus.PickedUp or
                ShipmentStatus.Cancelled) => true,
            (ShipmentStatus.PickedUp, ShipmentStatus.InTransit or
                ShipmentStatus.Delivering or ShipmentStatus.DeliveryFailed or
                ShipmentStatus.Returning) => true,
            (ShipmentStatus.InTransit, ShipmentStatus.Delivering or
                ShipmentStatus.DeliveryFailed or ShipmentStatus.Returning) => true,
            (ShipmentStatus.Delivering, ShipmentStatus.Delivered or
                ShipmentStatus.DeliveryFailed or ShipmentStatus.Returning) => true,
            (ShipmentStatus.DeliveryFailed, ShipmentStatus.Delivering or
                ShipmentStatus.Returning) => true,
            (ShipmentStatus.Returning, ShipmentStatus.Returned) => true,
            _ => false
        };

    private static ShipmentStatus ParseStatus(string value)
    {
        if (!Enum.TryParse<ShipmentStatus>(value, ignoreCase: true, out var status) ||
            !Enum.IsDefined(status))
        {
            throw new ShippingBadRequestException("Trạng thái vận đơn không hợp lệ.");
        }

        return status;
    }

    private IShippingProvider GetProvider(string providerName) =>
        _providers.TryGetValue(providerName, out var provider)
            ? provider
            : throw new ShippingBadRequestException(
                $"Nhà vận chuyển '{providerName}' chưa được đăng ký.");

    private static string NormalizeProviderName(string providerName)
    {
        var normalized = providerName.Trim().ToUpperInvariant();
        if (normalized.Length == 0)
        {
            throw new ShippingBadRequestException(
                "Nhà vận chuyển không được để trống.");
        }

        return normalized;
    }

    private bool IsShipperOrAdmin() =>
        currentUserService.IsInRole("OWNER") ||
        currentUserService.IsInRole("ADMIN") ||
        currentUserService.IsInRole("SHIPPER");

    private void RequireShipmentOperator(bool allowWarehouse)
    {
        if (!IsShipperOrAdmin() && !(allowWarehouse && currentUserService.IsInRole("WAREHOUSE_STAFF")))
        {
            throw new ShippingForbiddenException(
                "Chỉ quản trị viên hoặc nhân viên giao hàng mới được thao tác vận đơn.");
        }

        _ = RequireUserId();
    }

    private void RequireAdmin()
    {
        if (!currentUserService.IsInRole("OWNER") &&
            !currentUserService.IsInRole("ADMIN"))
        {
            throw new ShippingForbiddenException(
                "Chỉ quản trị viên mới được hủy vận đơn.");
        }

        _ = RequireUserId();
    }

    private Guid RequireUserId() =>
        currentUserService.UserId
        ?? throw new UnauthorizedAccessException(
            "Không thể xác định người dùng hiện tại.");

    private string GetActorSource()
    {
        if (currentUserService.IsInRole("OWNER") || currentUserService.IsInRole("ADMIN")) return "ADMIN";
        return currentUserService.IsInRole("SHIPPER") ? "SHIPPER" : "WAREHOUSE_STAFF";
    }

    private static string? NormalizeOptional(string? value)
    {
        var normalized = value?.Trim();
        return string.IsNullOrEmpty(normalized) ? null : normalized;
    }

    private static ShipmentStatusHistory CreateShipmentHistory(
        Guid shipmentId,
        string providerStatus,
        ShipmentStatus internalStatus,
        string? description,
        DateTime occurredAt,
        DateTime createdAt) =>
        new()
        {
            Id = Guid.NewGuid(),
            ShipmentId = shipmentId,
            ProviderStatus = providerStatus,
            InternalStatus = internalStatus,
            Description = description,
            OccurredAt = DateTime.SpecifyKind(occurredAt, DateTimeKind.Utc),
            CreatedAt = createdAt
        };

    private static ShipmentDetailResponse ToDetailResponse(Shipment shipment) =>
        new(
            shipment.Id,
            shipment.OrderId,
            shipment.Order.OrderCode,
            shipment.Provider,
            shipment.ServiceCode,
            shipment.ProviderOrderCode,
            shipment.TrackingCode,
            shipment.ShippingFee,
            shipment.Status.ToString(),
            ToUtcOffset(shipment.EstimatedDeliveryAt),
            ToUtcOffset(shipment.HandedOverAt),
            ToUtcOffset(shipment.DeliveredAt),
            ToUtcOffset(shipment.CreatedAt),
            ToUtcOffset(shipment.UpdatedAt),
            ToHistoryResponses(shipment.StatusHistories));

    private static IReadOnlyList<ShipmentStatusHistoryResponse> ToHistoryResponses(
        IEnumerable<ShipmentStatusHistory> histories) =>
        histories.OrderBy(history => history.OccurredAt)
            .ThenBy(history => history.CreatedAt)
            .Select(history => new ShipmentStatusHistoryResponse(
                history.ProviderStatus,
                history.InternalStatus.ToString(),
                history.Description,
                ToUtcOffset(history.OccurredAt),
                ToUtcOffset(history.CreatedAt)))
            .ToArray();

    private static DateTimeOffset? ToUtcOffset(DateTime? value) =>
        value.HasValue ? ToUtcOffset(value.Value) : null;

    private static DateTimeOffset ToUtcOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
