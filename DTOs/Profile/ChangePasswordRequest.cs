using System.ComponentModel.DataAnnotations;

namespace TechStoreWebApi.DTOs.Profile;

/// <summary>Thông tin xác thực để đổi mật khẩu.</summary>
public sealed record ChangePasswordRequest
{
    /// <summary>Mật khẩu hiện tại.</summary>
    [Required, StringLength(128, MinimumLength = 8)]
    public required string CurrentPassword { get; init; }

    /// <summary>Mật khẩu mới, tối thiểu 8 và tối đa 128 ký tự.</summary>
    [Required, StringLength(128, MinimumLength = 8)]
    public required string NewPassword { get; init; }

    /// <summary>Xác nhận lại mật khẩu mới.</summary>
    [Required, Compare(nameof(NewPassword))]
    public required string ConfirmNewPassword { get; init; }
}
