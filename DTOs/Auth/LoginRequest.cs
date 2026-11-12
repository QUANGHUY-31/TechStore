using System.ComponentModel.DataAnnotations;

namespace TechStoreWebApi.DTOs.Auth;

/// <summary>Credentials used to authenticate a user.</summary>
public sealed record LoginRequest
{
    /// <summary>The user's email address.</summary>
    [Required, EmailAddress, StringLength(254)]
    public required string Email { get; init; }

    /// <summary>The user's plaintext password submitted over HTTPS.</summary>
    [Required, StringLength(128, MinimumLength = 8)]
    public required string Password { get; init; }
}
