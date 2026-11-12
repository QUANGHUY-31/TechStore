using TechStoreWebApi.DTOs.Auth;

namespace TechStoreWebApi.Services.Models;

public sealed record AuthenticationTokens(
    AuthResponse Response,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAtUtc);
