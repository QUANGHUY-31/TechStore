using System.ComponentModel.DataAnnotations;

namespace TechStoreWebApi.DTOs.Order;

/// <summary>Thông tin cần thiết để đặt hàng từ giỏ hàng hiện tại.</summary>
public sealed record CheckoutRequest
{
    /// <summary>Mã địa chỉ đã lưu thuộc tài khoản hiện tại; dùng thay cho địa chỉ nhập mới.</summary>
    public Guid? AddressId { get; init; }

    /// <summary>Địa chỉ nhập trực tiếp; dùng khi không truyền mã địa chỉ đã lưu.</summary>
    public ShippingAddressRequest? ShippingAddress { get; init; }

    /// <summary>Ghi chú của khách hàng cho đơn hàng.</summary>
    [StringLength(2000)]
    public string? Note { get; init; }
}
