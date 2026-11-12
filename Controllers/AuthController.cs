using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TechStoreWebApi.DTOs.Auth;
using TechStoreWebApi.Services.Interfaces;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Controllers
{
    [ApiController]
    [Route("api/v1/auth")]
    public class AuthController : ControllerBase
    {
        private const string RefreshTokenCookieName = "techstore.refresh_token";

        private readonly IAuthService _authService;
        private readonly ICurrentUserService _currentUserService;

        public AuthController(
            IAuthService authService,
            ICurrentUserService currentUserService)
        {
            _authService = authService;
            _currentUserService = currentUserService;
        }

        [AllowAnonymous]
        [HttpPost("register")]
        [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
        public async Task<ActionResult<AuthResponse>> Register(
            [FromBody] RegisterRequest request,
            CancellationToken cancellationToken)
        {
            try
            {
                var response = await _authService.RegisterAsync(request, cancellationToken);
                AppendRefreshTokenCookie(response);

                return Created(string.Empty, response.Response);
            }
            catch (InvalidOperationException exception)
            {
                return Conflict(new ProblemDetails
                {
                    Title = "Không thể đăng ký tài khoản.",
                    Detail = exception.Message,
                    Status = StatusCodes.Status409Conflict
                });
            }
        }

        [AllowAnonymous]
        [HttpPost("login")]
        [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<AuthResponse>> Login(
            [FromBody] LoginRequest request,
            CancellationToken cancellationToken)
        {
            try
            {
                var response = await _authService.LoginAsync(request, cancellationToken);
                AppendRefreshTokenCookie(response);

                return Ok(response.Response);
            }
            catch (UnauthorizedAccessException exception)
            {
                return Unauthorized(new ProblemDetails
                {
                    Title = "Đăng nhập không thành công.",
                    Detail = exception.Message,
                    Status = StatusCodes.Status401Unauthorized
                });
            }
        }

        [AllowAnonymous]
        [HttpPost("refresh")]
        [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<AuthResponse>> Refresh(CancellationToken cancellationToken)
        {
            var refreshToken = Request.Cookies[RefreshTokenCookieName];

            try
            {
                var response = await _authService.RefreshAsync(refreshToken ?? string.Empty, cancellationToken);
                AppendRefreshTokenCookie(response);

                return Ok(response.Response);
            }
            catch (UnauthorizedAccessException exception)
            {
                DeleteRefreshTokenCookie();

                return Unauthorized(new ProblemDetails
                {
                    Title = "Không thể làm mới phiên đăng nhập.",
                    Detail = exception.Message,
                    Status = StatusCodes.Status401Unauthorized
                });
            }
        }

        [Authorize]
        [HttpPost("logout")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> Logout(CancellationToken cancellationToken)
        {
            await _authService.LogoutAsync(cancellationToken);
            DeleteRefreshTokenCookie();

            return NoContent();
        }

        [Authorize]
        [HttpGet("me")]
        [ProducesResponseType(typeof(UserSummaryDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public ActionResult<UserSummaryDto> GetCurrentUser()
        {
            if (!_currentUserService.UserId.HasValue)
            {
                return Unauthorized();
            }

            var email = _currentUserService.Email;
            var fullName = User.FindFirstValue(ClaimTypes.Name);
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(fullName))
            {
                return Unauthorized();
            }

            return Ok(new UserSummaryDto(
                _currentUserService.UserId.Value,
                email,
                fullName,
                User.Claims
                    .Where(claim => claim.Type == ClaimTypes.Role)
                    .Select(claim => claim.Value)
                    .Distinct(StringComparer.Ordinal)
                    .ToArray()));
        }

        private void AppendRefreshTokenCookie(AuthenticationTokens tokens)
        {
            Response.Cookies.Append(RefreshTokenCookieName, tokens.RefreshToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = Request.IsHttps,
                SameSite = SameSiteMode.Strict,
                Path = "/api/v1/auth",
                Expires = tokens.RefreshTokenExpiresAtUtc
            });
        }

        private void DeleteRefreshTokenCookie()
        {
            Response.Cookies.Delete(RefreshTokenCookieName, new CookieOptions
            {
                HttpOnly = true,
                Secure = Request.IsHttps,
                SameSite = SameSiteMode.Strict,
                Path = "/api/v1/auth"
            });
        }
    }
}