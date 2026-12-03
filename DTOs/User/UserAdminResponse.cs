using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.DTOs.User;

/// <summary>Thông tin tài khoản hiển thị trong công cụ quản trị.</summary>
public sealed record UserAdminResponse(
    Guid Id,
    string Email,
    string FullName,
    string? Phone,
    UserStatus Status,
    IReadOnlyList<string> Roles,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? LastLoginAt);
