using TechStoreWebApi.DTOs.Address;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.DTOs.User;

/// <summary>Thông tin chi tiết tài khoản, vai trò và địa chỉ đã lưu.</summary>
public sealed record UserDetailAdminResponse(
    Guid Id,
    string Email,
    string FullName,
    string? Phone,
    UserStatus Status,
    IReadOnlyList<string> Roles,
    IReadOnlyList<AddressResponse> Addresses,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? LastLoginAt);
