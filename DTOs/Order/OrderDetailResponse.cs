namespace TechStoreWebApi.DTOs.Order;

/// <summary>Chi tiết đơn hàng gồm sản phẩm, địa chỉ giao hàng và lịch sử trạng thái.</summary>
public sealed record OrderDetailResponse(
    Guid Id,
    string OrderCode,
    Guid CustomerId,
    string Status,
    decimal Subtotal,
    decimal DiscountTotal,
    decimal ShippingFee,
    decimal GrandTotal,
    string? Note,
    DateTimeOffset? PaymentExpiresAt,
    DateTimeOffset? ConfirmedAt,
    DateTimeOffset? CompletedAt,
    DateTimeOffset? CancelledAt,
    string? CancelReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<OrderItemResponse> Items,
    OrderShippingAddressResponse ShippingAddress,
    IReadOnlyList<OrderStatusHistoryResponse> StatusHistory,
    string? PaymentStatus = null);
