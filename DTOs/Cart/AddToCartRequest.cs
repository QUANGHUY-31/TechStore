using System.ComponentModel.DataAnnotations;

namespace TechStoreWebApi.DTOs.Cart;

/// <summary>Thông tin biến thể và số lượng cần thêm vào giỏ hàng.</summary>
public sealed record AddToCartRequest
{
    /// <summary>Mã biến thể sản phẩm cần thêm.</summary>
    [Required]
    public Guid VariantId { get; init; }

    /// <summary>Số lượng cần thêm, phải lớn hơn không.</summary>
    [Range(1, int.MaxValue)]
    public int Quantity { get; init; }
}
