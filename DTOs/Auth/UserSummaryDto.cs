namespace TechStoreWebApi.DTOs.Auth;

/// <summary>Summary information for an authenticated user.</summary>
/// <param name="Id">The user identifier.</param>
/// <param name="Email">The user's email address.</param>
/// <param name="FullName">The user's display name.</param>
/// <param name="Roles">The user's assigned roles.</param>
public sealed record UserSummaryDto(
    Guid Id,
    string Email,
    string FullName,
    IReadOnlyCollection<string> Roles);
