namespace TechStoreWebApi.DTOs.Cart;

/// <summary>Thông tin giỏ hàng hiện tại và giá trị tạm tính.</summary>
/// <param name="Id">Mã giỏ hàng.</param>
/// <param name="Items">Danh sách sản phẩm trong giỏ hàng.</param>
/// <param name="TotalQuantity">Tổng số lượng sản phẩm trong giỏ hàng.</param>
/// <param name="Subtotal">Tổng tiền tạm tính theo giá hiện tại.</param>
/// <param name="CreatedAt">Thời điểm tạo giỏ hàng.</param>
/// <param name="UpdatedAt">Thời điểm cập nhật giỏ hàng gần nhất.</param>
public sealed record CartResponse(
    Guid Id,
    IReadOnlyList<CartItemResponse> Items,
    int TotalQuantity,
    decimal Subtotal,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
