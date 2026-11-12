namespace TechStoreWebApi.DTOs.Order;

/// <summary>Thông tin sản phẩm được đóng băng tại thời điểm đặt hàng.</summary>
public sealed record OrderItemResponse(
    Guid Id,
    Guid VariantId,
    string SkuSnapshot,
    string ProductNameSnapshot,
    string VariantNameSnapshot,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);
