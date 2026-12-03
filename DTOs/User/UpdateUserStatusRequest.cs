using System.ComponentModel.DataAnnotations;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.DTOs.User;

/// <summary>Trạng thái tài khoản mới và lý do thay đổi.</summary>
public sealed record UpdateUserStatusRequest
{
    /// <summary>Trạng thái Active (1), Locked (2) </summary>
    [EnumDataType(typeof(UserStatus))]
    public UserStatus Status { get; init; }

    /// <summary>Lý do khóa, mở khóa hoặc tắt tài khoản.</summary>
    [Required, StringLength(500, MinimumLength = 1)]
    public required string Reason { get; init; }
}
