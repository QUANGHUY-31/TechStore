using System.ComponentModel.DataAnnotations;

namespace TechStoreWebApi.DTOs.Order;

/// <summary>Địa chỉ giao hàng được chụp độc lập vào đơn hàng.</summary>
public sealed record ShippingAddressRequest
{
    /// <summary>Tên người nhận.</summary>
    [Required, StringLength(150, MinimumLength = 1)]
    public required string ReceiverName { get; init; }

    /// <summary>Số điện thoại người nhận.</summary>
    [Required, StringLength(20, MinimumLength = 1)]
    public required string ReceiverPhone { get; init; }

    /// <summary>Tên tỉnh hoặc thành phố.</summary>
    [Required, StringLength(100, MinimumLength = 1)]
    public required string Province { get; init; }

    /// <summary>Mã tỉnh hoặc thành phố.</summary>
    [Required, StringLength(20, MinimumLength = 1)]
    public required string ProvinceCode { get; init; }

    /// <summary>Tên quận hoặc huyện.</summary>
    [Required, StringLength(100, MinimumLength = 1)]
    public required string District { get; init; }

    /// <summary>Mã quận hoặc huyện.</summary>
    [Required, StringLength(20, MinimumLength = 1)]
    public required string DistrictCode { get; init; }

    /// <summary>Tên phường hoặc xã.</summary>
    [Required, StringLength(100, MinimumLength = 1)]
    public required string Ward { get; init; }

    /// <summary>Mã phường hoặc xã.</summary>
    [Required, StringLength(20, MinimumLength = 1)]
    public required string WardCode { get; init; }

    /// <summary>Số nhà, tên đường và thông tin địa chỉ chi tiết.</summary>
    [Required, StringLength(500, MinimumLength = 1)]
    public required string AddressLine { get; init; }
}
