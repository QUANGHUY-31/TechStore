using System.ComponentModel.DataAnnotations;

namespace TechStoreWebApi.DTOs.User;

/// <summary>Danh sách vai trò sẽ được gán cho tài khoản.</summary>
public sealed record UpdateUserRolesRequest
{
    /// <summary>Tên các vai trò cần giữ hoặc gán cho người dùng.</summary>
    [Required, MinLength(1), MaxLength(20)]
    public IReadOnlyList<string> Roles { get; init; } = Array.Empty<string>();
}
