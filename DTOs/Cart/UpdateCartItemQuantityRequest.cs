using System.ComponentModel.DataAnnotations;

namespace TechStoreWebApi.DTOs.Cart;

/// <summary>Thông tin số lượng mới của một biến thể trong giỏ hàng.</summary>
public sealed record UpdateCartItemQuantityRequest
{
    /// <summary>Số lượng mới; giá trị không sẽ xóa biến thể khỏi giỏ hàng.</summary>
    [Range(0, int.MaxValue)]
    public int Quantity { get; init; }
}
