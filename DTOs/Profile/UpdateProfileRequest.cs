using System.ComponentModel.DataAnnotations;

namespace TechStoreWebApi.DTOs.Profile;

/// <summary>Thông tin được phép cập nhật trong hồ sơ cá nhân.</summary>
public sealed record UpdateProfileRequest
{
    /// <summary>Họ tên hiển thị của người dùng.</summary>
    [Required, StringLength(150, MinimumLength = 1)]
    public required string FullName { get; init; }

    /// <summary>Số điện thoại liên hệ; có thể để trống.</summary>
    [Phone, StringLength(20, MinimumLength = 10)]
    public string? Phone { get; init; }
}
