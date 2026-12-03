using System.ComponentModel.DataAnnotations;

namespace TechStoreWebApi.DTOs.Auth;

/// <summary>Information required to register a customer account.</summary>
public sealed record RegisterRequest
{
    /// <summary>The user's display name.</summary>
    [Required, StringLength(150, MinimumLength = 1)]
    public required string FullName { get; init; }

    /// <summary>The user's email address.</summary>
    [Required, EmailAddress, StringLength(254)]
    public required string Email { get; init; }

    /// <summary>The user's optional phone number.</summary>
    [Phone, StringLength(20, MinimumLength = 10)]
    public string? Phone { get; init; }

    /// <summary>The user's password, which is hashed before persistence.</summary>
    [Required, StringLength(128, MinimumLength = 8)]
    public required string Password { get; init; }
}
