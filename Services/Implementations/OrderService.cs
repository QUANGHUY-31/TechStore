using System.Security.Cryptography;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Order;
using TechStoreWebApi.Models.Entities.Cart;
using TechStoreWebApi.Models.Entities.Catalog;
using TechStoreWebApi.Models.Entities.Identity;
using TechStoreWebApi.Models.Entities.Inventory;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Enums;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;
using TechStoreWebApi.Services.Interfaces;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Services.Implementations;

public sealed class OrderService(
    IOrderRepository repository,
    ICurrentUserService currentUserService,
    IShippingFeeCalculatorService shippingFeeCalculator) : IOrderService
{
    private static readonly TimeSpan PaymentWindow = TimeSpan.FromMinutes(15);

    public Task<OrderDetailResponse> CheckoutAsync(
        CheckoutRequest request, CancellationToken cancellationToken) =>
        InTransactionAsync(async ct =>
        {
            var customerId = RequireUserId();
            ValidateShippingAddressChoice(request);
            var cart = await repository.GetActiveCartForCheckoutAsync(customerId, ct)
                ?? throw new OrderConflictException("Giỏ hàng hiện tại không tồn tại.");
            if (cart.Items.Count == 0)
            {
                throw new OrderConflictException("Không thể đặt hàng với giỏ hàng trống.");
            }

            var cartItems = cart.Items.ToArray();
            var shippingAddress = await ResolveShippingAddressAsync(
                request, customerId, ct);
            var now = DateTime.UtcNow;
            var orderItems = CreateOrderItems(cartItems);
            var subtotal = orderItems.Sum(item => item.LineTotal);
            var shippingFee = await shippingFeeCalculator.CalculateAsync(
                CreateShippingFeeRequest(shippingAddress, cartItems), ct);
            if (shippingFee < 0)
            {
                throw new InvalidOperationException(
                    "Dịch vụ tính phí vận chuyển không được trả về giá trị âm.");
            }

            const decimal discountTotal = 0m;
            var grandTotal = subtotal - discountTotal + shippingFee;
            if (subtotal < 0 || grandTotal < 0)
            {
                throw new OrderConflictException("Tổng tiền đơn hàng không hợp lệ.");
            }

            var paymentExpiresAt = now.Add(PaymentWindow);
            var order = new Order
            {
                Id = Guid.NewGuid(),
                OrderCode = CreateOrderCode(now),
                CustomerId = customerId,
                Status = OrderStatus.PendingPayment,
                Subtotal = subtotal,
                DiscountTotal = discountTotal,
                ShippingFee = shippingFee,
                GrandTotal = grandTotal,
                Note = NormalizeOptional(request.Note),
                PaymentExpiresAt = paymentExpiresAt,
                CreatedAt = now,
                UpdatedAt = now,
                Items = orderItems,
                ShippingAddress = CreateShippingAddress(shippingAddress),
                StatusHistories =
                [
                    CreateStatusHistory(
                        orderId: Guid.Empty,
                        fromStatus: null,
                        toStatus: OrderStatus.PendingPayment,
                        changedByUserId: customerId,
                        source: "CUSTOMER",
                        note: "Khách hàng tạo đơn hàng.",
                        now)
                ]
            };
            foreach (var history in order.StatusHistories)
            {
                history.OrderId = order.Id;
            }

            var reservations = new List<InventoryReservation>(cartItems.Length);
            var inventoryTransactions = new List<InventoryTransaction>(cartItems.Length);
            for (var index = 0; index < cartItems.Length; index++)
            {
                var cartItem = cartItems[index];
                var orderItem = orderItems[index];
                var variant = cartItem.Variant;
                var inventory = variant.Inventory;
                if (variant.Status != "ACTIVE" || variant.Product.Status != "ACTIVE")
                {
                    throw new OrderConflictException(
                        $"Sản phẩm '{variant.Product.Name}' hoặc biến thể '{variant.VariantName}' không còn hoạt động.");
                }

                if (inventory is null || inventory.Available < cartItem.Quantity)
                {
                    throw new OrderConflictException(
                        $"Tồn kho khả dụng không đủ cho biến thể '{variant.VariantName}'.");
                }

                inventory.Reserved = checked(inventory.Reserved + cartItem.Quantity);
                inventory.Version = checked(inventory.Version + 1);
                inventory.UpdatedAt = now;
                reservations.Add(new InventoryReservation
                {
                    Id = Guid.NewGuid(),
                    OrderId = order.Id,
                    OrderItemId = orderItem.Id,
                    VariantId = variant.Id,
                    Quantity = cartItem.Quantity,
                    Status = ReservationStatus.Active,
                    ExpiresAt = paymentExpiresAt,
                    CreatedAt = now,
                    UpdatedAt = now
                });
                inventoryTransactions.Add(CreateInventoryTransaction(
                    variant.Id,
                    InventoryTransactionType.Reserve,
                    onHandDelta: 0,
                    reservedDelta: cartItem.Quantity,
                    order.Id,
                    customerId,
                    "Giữ chỗ tồn kho khi checkout.",
                    now));
            }

            cart.Status = "CHECKED_OUT";
            cart.UpdatedAt = now;
            await repository.AddAsync(order, ct);
            await repository.AddReservationsAsync(reservations, ct);
            await repository.AddInventoryTransactionsAsync(inventoryTransactions, ct);
            await repository.SaveChangesAsync(ct);
            return ToDetailResponse(order);
        }, cancellationToken);

    public async Task<PagedResult<OrderResponse>> ListMyOrdersAsync(
        PagedQuery query, string? status, CancellationToken cancellationToken)
    {
        var customerId = RequireUserId();
        var parsedStatus = ParseOptionalStatus(status);
        var result = await repository.ListForCustomerAsync(
            customerId, query, parsedStatus, cancellationToken);
        return ToPagedResult(result, query);
    }

    public async Task<PagedResult<OrderResponse>> ListAllAsync(
        PagedQuery query, string? status, CancellationToken cancellationToken)
    {
        if (!IsAdministrator())
        {
            throw new UnauthorizedAccessException("Chỉ quản trị viên mới được xem toàn bộ đơn hàng.");
        }

        var parsedStatus = ParseOptionalStatus(status);
        var result = await repository.ListAllAsync(query, parsedStatus, cancellationToken);
        return ToPagedResult(result, query);
    }

    public async Task<OrderDetailResponse?> GetByIdAsync(
        Guid id, CancellationToken cancellationToken)
    {
        var userId = RequireUserId();
        var order = IsAdministrator()
            ? await repository.GetByIdForReadAsync(id, cancellationToken)
            : await repository.GetByIdForCustomerReadAsync(id, userId, cancellationToken);
        return order is null ? null : ToDetailResponse(order);
    }

    public Task CancelAsync(
        Guid id, CancelOrderRequest request, CancellationToken cancellationToken) =>
        InTransactionAsync(async ct =>
        {
            var userId = RequireUserId();
            var order = await repository.GetTrackedByIdAsync(id, ct)
                ?? throw new KeyNotFoundException("Không tìm thấy đơn hàng.");
            var isAdmin = IsAdministrator();
            if (!isAdmin && order.CustomerId != userId)
            {
                throw new KeyNotFoundException("Không tìm thấy đơn hàng.");
            }

            if (order.Status is not (OrderStatus.PendingPayment or OrderStatus.Confirmed))
            {
                throw new OrderConflictException(
                    "Chỉ có thể hủy đơn hàng đang chờ thanh toán hoặc đã xác nhận.");
            }

            var currentStatus = order.Status;
            var now = DateTime.UtcNow;
            var reason = RequiredTrimmed(request.CancelReason, nameof(request.CancelReason));
            var transactions = ReleaseReservations(order, userId, now, reason);
            order.Status = OrderStatus.Cancelled;
            order.CancelledAt = now;
            order.CancelReason = reason;
            order.UpdatedAt = now;
            order.StatusHistories.Add(CreateStatusHistory(
                order.Id, currentStatus,
                OrderStatus.Cancelled, userId, isAdmin ? "ADMIN" : "CUSTOMER", reason, now));
            if (transactions.Count > 0)
            {
                await repository.AddInventoryTransactionsAsync(transactions, ct);
            }

            await repository.SaveChangesAsync(ct);
            return true;
        }, cancellationToken);

    public Task<OrderDetailResponse> UpdateStatusAsync(
        Guid id, UpdateOrderStatusRequest request, CancellationToken cancellationToken) =>
        InTransactionAsync(async ct =>
        {
            if (!IsAdministrator())
            {
                throw new UnauthorizedAccessException("Chỉ quản trị viên mới được cập nhật trạng thái.");
            }

            var targetStatus = ParseRequiredStatus(request.Status);
            var order = await repository.GetTrackedByIdAsync(id, ct)
                ?? throw new KeyNotFoundException("Không tìm thấy đơn hàng.");
            var currentStatus = order.Status;
            if (!IsAllowedTransition(currentStatus, targetStatus))
            {
                throw new OrderConflictException(
                    $"Không thể chuyển đơn hàng từ {currentStatus} sang {targetStatus}.");
            }

            var now = DateTime.UtcNow;
            var transactions = new List<InventoryTransaction>();
            var changedByUserId = RequireUserId();
            if (targetStatus == OrderStatus.Shipped)
            {
                ConsumeReservations(order, currentStatus, changedByUserId, now, transactions);
            }
            else if (targetStatus == OrderStatus.Returned)
            {
                RestockReturnedItems(order, changedByUserId, now, transactions);
            }

            order.Status = targetStatus;
            order.UpdatedAt = now;
            if (targetStatus == OrderStatus.Confirmed)
            {
                order.ConfirmedAt = now;
            }
            else if (targetStatus == OrderStatus.Completed)
            {
                order.CompletedAt = now;
            }

            order.StatusHistories.Add(CreateStatusHistory(
                order.Id, currentStatus, targetStatus, changedByUserId, "ADMIN",
                NormalizeOptional(request.Note), now));
            if (transactions.Count > 0)
            {
                await repository.AddInventoryTransactionsAsync(transactions, ct);
            }

            await repository.SaveChangesAsync(ct);
            return ToDetailResponse(order);
        }, cancellationToken);

    public Task<int> ExpirePendingOrdersAsync(CancellationToken cancellationToken) =>
        InTransactionAsync(async ct =>
        {
            var now = DateTime.UtcNow;
            var orders = await repository.GetExpiredPendingOrdersTrackedAsync(now, ct);
            var transactions = new List<InventoryTransaction>();
            foreach (var order in orders)
            {
                transactions.AddRange(ReleaseReservations(
                    order,
                    changedByUserId: null,
                    now,
                    "Hết hạn thanh toán.",
                    ReservationStatus.Expired));
                order.Status = OrderStatus.Cancelled;
                order.CancelledAt = now;
                order.CancelReason = "Hết hạn thanh toán.";
                order.UpdatedAt = now;
                order.StatusHistories.Add(CreateStatusHistory(
                    order.Id, OrderStatus.PendingPayment, OrderStatus.Cancelled,
                    null, "SYSTEM", "Hết hạn thanh toán.", now));
            }

            if (transactions.Count > 0)
            {
                await repository.AddInventoryTransactionsAsync(transactions, ct);
            }

            await repository.SaveChangesAsync(ct);
            return orders.Count;
        }, cancellationToken);

    private async Task<OrderShippingAddress> ResolveShippingAddressAsync(
        CheckoutRequest request, Guid customerId, CancellationToken cancellationToken)
    {
        if (request.AddressId.HasValue)
        {
            var address = await repository.GetAddressForUserAsync(
                request.AddressId.Value, customerId, cancellationToken)
                ?? throw new KeyNotFoundException(
                    "Không tìm thấy địa chỉ thuộc tài khoản hiện tại.");
            return new OrderShippingAddress
            {
                ReceiverName = address.ReceiverName,
                ReceiverPhone = address.ReceiverPhone,
                Province = address.Province,
                ProvinceCode = address.ProvinceCode,
                District = address.District,
                DistrictCode = address.DistrictCode,
                Ward = address.Ward,
                WardCode = address.WardCode,
                AddressLine = address.AddressLine
            };
        }

        var input = request.ShippingAddress
            ?? throw new ArgumentException(
                "Phải truyền AddressId hoặc ShippingAddress.", nameof(request));
        return new OrderShippingAddress
        {
            ReceiverName = RequiredTrimmed(input.ReceiverName, nameof(input.ReceiverName)),
            ReceiverPhone = RequiredTrimmed(input.ReceiverPhone, nameof(input.ReceiverPhone)),
            Province = RequiredTrimmed(input.Province, nameof(input.Province)),
            ProvinceCode = RequiredTrimmed(input.ProvinceCode, nameof(input.ProvinceCode)),
            District = RequiredTrimmed(input.District, nameof(input.District)),
            DistrictCode = RequiredTrimmed(input.DistrictCode, nameof(input.DistrictCode)),
            Ward = RequiredTrimmed(input.Ward, nameof(input.Ward)),
            WardCode = RequiredTrimmed(input.WardCode, nameof(input.WardCode)),
            AddressLine = RequiredTrimmed(input.AddressLine, nameof(input.AddressLine))
        };
    }

    private static List<OrderItem> CreateOrderItems(IReadOnlyCollection<CartItem> cartItems) =>
        cartItems.Select(item =>
        {
            var variant = item.Variant;
            if (item.Quantity <= 0)
            {
                throw new OrderConflictException("Giỏ hàng có số lượng sản phẩm không hợp lệ.");
            }

            return new OrderItem
            {
                Id = Guid.NewGuid(),
                VariantId = variant.Id,
                SkuSnapshot = variant.Sku,
                ProductNameSnapshot = variant.Product.Name,
                VariantNameSnapshot = variant.VariantName,
                UnitPrice = variant.Price,
                Quantity = item.Quantity,
                LineTotal = checked(variant.Price * item.Quantity)
            };
        }).ToList();

    private static ShippingFeeCalculationRequest CreateShippingFeeRequest(
        OrderShippingAddress address, IReadOnlyCollection<CartItem> cartItems) =>
        new(
            address.ProvinceCode,
            address.DistrictCode,
            address.WardCode,
            cartItems.Select(item => new ShippingFeeItem(
                item.Quantity,
                item.Variant.WeightGrams,
                item.Variant.LengthCm,
                item.Variant.WidthCm,
                item.Variant.HeightCm)).ToArray());

    private static OrderShippingAddress CreateShippingAddress(
        OrderShippingAddress address) =>
        new()
        {
            Id = Guid.NewGuid(),
            ReceiverName = address.ReceiverName,
            ReceiverPhone = address.ReceiverPhone,
            Province = address.Province,
            ProvinceCode = address.ProvinceCode,
            District = address.District,
            DistrictCode = address.DistrictCode,
            Ward = address.Ward,
            WardCode = address.WardCode,
            AddressLine = address.AddressLine
        };

    private static List<InventoryTransaction> ReleaseReservations(
        Order order,
        Guid? changedByUserId,
        DateTime now,
        string note,
        ReservationStatus releasedStatus = ReservationStatus.Released)
    {
        var transactions = new List<InventoryTransaction>();
        foreach (var reservation in order.InventoryReservations.Where(
                     reservation => reservation.Status == ReservationStatus.Active))
        {
            var inventory = reservation.Variant.Inventory
                ?? throw new OrderConflictException("Không tìm thấy kho của biến thể đã giữ chỗ.");
            if (inventory.Reserved < reservation.Quantity)
            {
                throw new OrderConflictException(
                    "Số lượng đã giữ chỗ trong kho không nhất quán.");
            }

            inventory.Reserved -= reservation.Quantity;
            inventory.Version = checked(inventory.Version + 1);
            inventory.UpdatedAt = now;
            reservation.Status = releasedStatus;
            reservation.UpdatedAt = now;
            transactions.Add(CreateInventoryTransaction(
                reservation.VariantId,
                InventoryTransactionType.ReservationRelease,
                0,
                -reservation.Quantity,
                order.Id,
                changedByUserId,
                note,
                now));
        }

        return transactions;
    }

    private static void ConsumeReservations(
        Order order,
        OrderStatus currentStatus,
        Guid changedByUserId,
        DateTime now,
        ICollection<InventoryTransaction> transactions)
    {
        var activeReservations = order.InventoryReservations
            .Where(reservation => reservation.Status == ReservationStatus.Active)
            .ToArray();
        if (activeReservations.Length != order.Items.Count)
        {
            throw new OrderConflictException("Đơn hàng không có đủ reservation đang hoạt động.");
        }

        foreach (var reservation in activeReservations)
        {
            var inventory = reservation.Variant.Inventory
                ?? throw new OrderConflictException("Không tìm thấy kho của biến thể đã giữ chỗ.");
            if (inventory.OnHand < reservation.Quantity ||
                inventory.Reserved < reservation.Quantity)
            {
                throw new OrderConflictException(
                    "Tồn kho không nhất quán khi xác nhận giao hàng.");
            }

            inventory.OnHand -= reservation.Quantity;
            inventory.Reserved -= reservation.Quantity;
            inventory.Version = checked(inventory.Version + 1);
            inventory.UpdatedAt = now;
            reservation.Status = ReservationStatus.Consumed;
            reservation.UpdatedAt = now;
            transactions.Add(CreateInventoryTransaction(
                reservation.VariantId,
                InventoryTransactionType.Sale,
                -reservation.Quantity,
                -reservation.Quantity,
                order.Id,
                changedByUserId,
                $"Xuất kho giao đơn hàng ở trạng thái {currentStatus}.",
                now));
        }
    }

    private static void RestockReturnedItems(
        Order order,
        Guid changedByUserId,
        DateTime now,
        ICollection<InventoryTransaction> transactions)
    {
        foreach (var item in order.Items)
        {
            var reservation = order.InventoryReservations.FirstOrDefault(
                candidate => candidate.OrderItemId == item.Id);
            if (reservation is null || reservation.Status != ReservationStatus.Consumed)
            {
                throw new OrderConflictException(
                    "Không thể hoàn kho vì reservation của đơn hàng chưa được tiêu thụ.");
            }

            var inventory = reservation.Variant.Inventory
                ?? throw new OrderConflictException("Không tìm thấy kho của biến thể cần hoàn.");
            inventory.OnHand = checked(inventory.OnHand + item.Quantity);
            inventory.Version = checked(inventory.Version + 1);
            inventory.UpdatedAt = now;
            transactions.Add(CreateInventoryTransaction(
                item.VariantId,
                InventoryTransactionType.Return,
                item.Quantity,
                0,
                order.Id,
                changedByUserId,
                "Hoàn kho khi đơn hàng được chuyển sang Returned.",
                now));
        }
    }

    private static InventoryTransaction CreateInventoryTransaction(
        Guid variantId,
        InventoryTransactionType type,
        int onHandDelta,
        int reservedDelta,
        Guid orderId,
        Guid? createdByUserId,
        string note,
        DateTime now) =>
        new()
        {
            Id = Guid.NewGuid(),
            VariantId = variantId,
            Type = type,
            OnHandDelta = onHandDelta,
            ReservedDelta = reservedDelta,
            OrderId = orderId,
            CreatedByUserId = createdByUserId,
            Note = note,
            CreatedAt = now
        };

    private static OrderStatusHistory CreateStatusHistory(
        Guid orderId,
        OrderStatus? fromStatus,
        OrderStatus toStatus,
        Guid? changedByUserId,
        string source,
        string? note,
        DateTime now) =>
        new()
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            FromStatus = fromStatus,
            ToStatus = toStatus,
            ChangedByUserId = changedByUserId,
            Source = source,
            Note = NormalizeOptional(note),
            CreatedAt = now
        };

    private Task<TResult> InTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken) =>
        repository.ExecuteInSerializableTransactionAsync(operation, cancellationToken);

    private Guid RequireUserId() =>
        currentUserService.UserId
        ?? throw new UnauthorizedAccessException("Không xác định được người dùng hiện tại.");

    private bool IsAdministrator() =>
        currentUserService.IsInRole("OWNER") || currentUserService.IsInRole("ADMIN");

    private static void ValidateShippingAddressChoice(CheckoutRequest request)
    {
        if (request.AddressId.HasValue == (request.ShippingAddress is not null))
        {
            throw new ArgumentException(
                "Phải truyền chính xác một trong AddressId hoặc ShippingAddress.",
                nameof(request));
        }
    }

    private static bool IsAllowedTransition(OrderStatus from, OrderStatus to) =>
        (from, to) switch
        {
            (OrderStatus.PendingPayment, OrderStatus.Confirmed) => true,
            (OrderStatus.Confirmed, OrderStatus.Packing) => true,
            (OrderStatus.Packing, OrderStatus.ReadyToShip) => true,
            (OrderStatus.ReadyToShip, OrderStatus.Shipped) => true,
            (OrderStatus.Shipped, OrderStatus.Delivered or OrderStatus.DeliveryFailed) => true,
            (OrderStatus.Delivered, OrderStatus.Completed or OrderStatus.Returning) => true,
            (OrderStatus.DeliveryFailed, OrderStatus.Returned or OrderStatus.Returning) => true,
            (OrderStatus.Returning, OrderStatus.Returned) => true,
            _ => false
        };

    private static OrderStatus? ParseOptionalStatus(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : ParseRequiredStatus(value);

    private static OrderStatus ParseRequiredStatus(string value)
    {
        if (!Enum.TryParse<OrderStatus>(value, ignoreCase: true, out var status) ||
            !Enum.IsDefined(status))
        {
            throw new ArgumentException("Trạng thái đơn hàng không hợp lệ.", nameof(value));
        }

        return status;
    }

    private static string CreateOrderCode(DateTime now)
    {
        const string alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        var suffix = new char[5];
        var random = RandomNumberGenerator.GetInt32(0, 60_466_176);
        for (var index = suffix.Length - 1; index >= 0; index--)
        {
            suffix[index] = alphabet[random % alphabet.Length];
            random /= alphabet.Length;
        }

        return $"ORD-{now:yyyyMMdd}-{new string(suffix)}";
    }

    private static string RequiredTrimmed(string value, string parameterName)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrWhiteSpace(trimmed)
            ? throw new ArgumentException("Giá trị không được để trống.", parameterName)
            : trimmed;
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static PagedResult<OrderResponse> ToPagedResult(
        OrderPageResult result, PagedQuery query)
    {
        var totalPages = result.TotalCount == 0
            ? 0
            : (int)Math.Ceiling(result.TotalCount / (double)query.PageSize);
        return new PagedResult<OrderResponse>(
            result.Items.Select(ToResponse).ToArray(),
            query.PageNumber,
            query.PageSize,
            result.TotalCount,
            totalPages);
    }

    private static OrderResponse ToResponse(Order order) =>
        new(
            order.Id,
            order.OrderCode,
            order.Status.ToString(),
            order.Subtotal,
            order.DiscountTotal,
            order.ShippingFee,
            order.GrandTotal,
            AsUtcOffset(order.PaymentExpiresAt),
            AsUtcOffset(order.CreatedAt),
            AsUtcOffset(order.UpdatedAt));

    private static OrderDetailResponse ToDetailResponse(Order order) =>
        new(
            order.Id,
            order.OrderCode,
            order.CustomerId,
            order.Status.ToString(),
            order.Subtotal,
            order.DiscountTotal,
            order.ShippingFee,
            order.GrandTotal,
            order.Note,
            AsUtcOffset(order.PaymentExpiresAt),
            AsUtcOffset(order.ConfirmedAt),
            AsUtcOffset(order.CompletedAt),
            AsUtcOffset(order.CancelledAt),
            order.CancelReason,
            AsUtcOffset(order.CreatedAt),
            AsUtcOffset(order.UpdatedAt),
            order.Items.Select(item => new OrderItemResponse(
                item.Id,
                item.VariantId,
                item.SkuSnapshot,
                item.ProductNameSnapshot,
                item.VariantNameSnapshot,
                item.UnitPrice,
                item.Quantity,
                item.LineTotal)).ToArray(),
            new OrderShippingAddressResponse(
                order.ShippingAddress.ReceiverName,
                order.ShippingAddress.ReceiverPhone,
                order.ShippingAddress.Province,
                order.ShippingAddress.ProvinceCode,
                order.ShippingAddress.District,
                order.ShippingAddress.DistrictCode,
                order.ShippingAddress.Ward,
                order.ShippingAddress.WardCode,
                order.ShippingAddress.AddressLine),
            order.StatusHistories.OrderBy(history => history.CreatedAt)
                .Select(history => new OrderStatusHistoryResponse(
                    history.FromStatus?.ToString(),
                    history.ToStatus.ToString(),
                    history.ChangedByUserId,
                    history.Source,
                    history.Note,
                    AsUtcOffset(history.CreatedAt)))
                .ToArray());

    private static DateTimeOffset? AsUtcOffset(DateTime? value) =>
        value.HasValue ? AsUtcOffset(value.Value) : null;

    private static DateTimeOffset AsUtcOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
