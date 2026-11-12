using System.ComponentModel.DataAnnotations;

namespace TechStoreWebApi.DTOs.Address;

/// <summary>Thông tin địa chỉ giao hàng do khách hàng cung cấp.</summary>
public sealed record AddressRequest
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

    /// <summary>Cho biết đây có phải địa chỉ mặc định hay không.</summary>
    public bool IsDefault { get; init; }
}

/// <summary>Thông tin địa chỉ đã lưu trong sổ địa chỉ của khách hàng.</summary>
public sealed record AddressResponse(
    Guid Id,
    string ReceiverName,
    string ReceiverPhone,
    string Province,
    string ProvinceCode,
    string District,
    string DistrictCode,
    string Ward,
    string WardCode,
    string AddressLine,
    bool IsDefault,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
