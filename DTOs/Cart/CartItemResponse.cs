namespace TechStoreWebApi.DTOs.Cart;

/// <summary>Thông tin một sản phẩm trong giỏ hàng với giá hiện tại.</summary>
/// <param name="Id">Mã dòng sản phẩm trong giỏ hàng.</param>
/// <param name="VariantId">Mã biến thể sản phẩm.</param>
/// <param name="Sku">Mã SKU của biến thể.</param>
/// <param name="ProductName">Tên sản phẩm.</param>
/// <param name="VariantName">Tên biến thể.</param>
/// <param name="ImageUrl">Đường dẫn ảnh đại diện nếu có.</param>
/// <param name="Price">Giá hiện tại của biến thể.</param>
/// <param name="Quantity">Số lượng trong giỏ hàng.</param>
/// <param name="LineTotal">Tổng tiền hiện tại của dòng hàng.</param>
/// <param name="CreatedAt">Thời điểm thêm dòng hàng.</param>
/// <param name="UpdatedAt">Thời điểm cập nhật dòng hàng gần nhất.</param>
public sealed record CartItemResponse(
    Guid Id,
    Guid VariantId,
    string Sku,
    string ProductName,
    string VariantName,
    string? ImageUrl,
    decimal Price,
    int Quantity,
    decimal LineTotal,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
