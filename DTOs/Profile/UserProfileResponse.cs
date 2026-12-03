using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.DTOs.Profile;

/// <summary>Thông tin hồ sơ của người dùng hiện tại.</summary>
public sealed record UserProfileResponse(
    Guid Id,
    string Email,
    string FullName,
    string? Phone,
    UserStatus Status,
    IReadOnlyList<string> Roles,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? LastLoginAt);
