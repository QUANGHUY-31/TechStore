using TechStoreWebApi.DTOs.Auth;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Services.Interfaces
{
    public interface IAuthService
    {
        Task<AuthenticationTokens> RegisterAsync(
            RegisterRequest request,
            CancellationToken cancellationToken = default);

        Task<AuthenticationTokens> LoginAsync(
            LoginRequest request,
            CancellationToken cancellationToken = default);

        Task<AuthenticationTokens> RefreshAsync(
            string refreshToken,
            CancellationToken cancellationToken = default);

        Task LogoutAsync(CancellationToken cancellationToken = default);
    }
}