using System.ComponentModel.DataAnnotations;

namespace TechStoreWebApi.DTOs.Supplier;

/// <summary>Thông tin tạo nhà cung cấp.</summary>
public sealed record CreateSupplierRequest
{
    /// <summary>Tên nhà cung cấp.</summary>
    [Required, StringLength(200, MinimumLength = 1)]
    public required string Name { get; init; }

    /// <summary>Số điện thoại liên hệ.</summary>
    [StringLength(20), Phone]
    public string? Phone { get; init; }

    /// <summary>Địa chỉ thư điện tử liên hệ.</summary>
    [StringLength(254), EmailAddress]
    public string? Email { get; init; }

    /// <summary>Địa chỉ nhà cung cấp.</summary>
    public string? Address { get; init; }
}

/// <summary>Thông tin thay thế nhà cung cấp.</summary>
public sealed record UpdateSupplierRequest
{
    /// <summary>Tên nhà cung cấp.</summary>
    [Required, StringLength(200, MinimumLength = 1)]
    public required string Name { get; init; }

    /// <summary>Số điện thoại liên hệ.</summary>
    [StringLength(20), Phone]
    public string? Phone { get; init; }

    /// <summary>Địa chỉ thư điện tử liên hệ.</summary>
    [StringLength(254), EmailAddress]
    public string? Email { get; init; }

    /// <summary>Địa chỉ nhà cung cấp.</summary>
    public string? Address { get; init; }

    /// <summary>Trạng thái hợp tác: ACTIVE hoặc INACTIVE.</summary>
    [Required, RegularExpression("^(ACTIVE|INACTIVE)$")]
    public required string Status { get; init; }
}

/// <summary>Bộ lọc nhà cung cấp, sử dụng cùng PagedQuery.</summary>
public sealed record SupplierQueryFilter
{
    /// <summary>Trạng thái hợp tác; bỏ trống để lấy tất cả.</summary>
    [RegularExpression("^(ACTIVE|INACTIVE)$")]
    public string? Status { get; init; }
}

/// <summary>Thông tin nhà cung cấp và thời gian theo UTC.</summary>
public sealed record SupplierResponse(
    Guid Id, string Name, string? Phone, string? Email, string? Address,
    string Status, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
