namespace TechStoreWebApi.DTOs.Auth;

/// <summary>Authentication response returned after successful login or registration.</summary>
/// <param name="AccessToken">The signed access token.</param>
/// <param name="TokenType">The access-token scheme, normally Bearer.</param>
/// <param name="ExpiresAtUtc">The UTC expiration time of the access token.</param>
/// <param name="User">The authenticated user's summary.</param>
public sealed record AuthResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset ExpiresAtUtc,
    UserSummaryDto User);
