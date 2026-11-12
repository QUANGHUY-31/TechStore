namespace TechStoreWebApi.DTOs.Order;

/// <summary>Thông tin tổng quan của một đơn hàng.</summary>
public sealed record OrderResponse(
    Guid Id,
    string OrderCode,
    string Status,
    decimal Subtotal,
    decimal DiscountTotal,
    decimal ShippingFee,
    decimal GrandTotal,
    DateTimeOffset? PaymentExpiresAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
