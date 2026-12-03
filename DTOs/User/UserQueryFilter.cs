using System.ComponentModel.DataAnnotations;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.DTOs.User;

/// <summary>Bộ lọc danh sách tài khoản quản trị.</summary>
public sealed record UserQueryFilter
{
    /// <summary>Từ khóa tìm trong email, họ tên hoặc số điện thoại.</summary>
    [MaxLength(200)]
    public string? Search { get; init; }

    /// <summary>Lọc theo tên vai trò, ví dụ CUSTOMER hoặc ADMIN.</summary>
    [StringLength(50, MinimumLength = 1)]
    public string? Role { get; init; }

    /// <summary>Lọc theo trạng thái tài khoản.</summary>
    public UserStatus? Status { get; init; }
}
