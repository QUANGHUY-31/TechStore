using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechStoreWebApi.DTOs.Auth;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Controllers
{
    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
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

                return Created(string.Empty, response);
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

                return Ok(response);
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

        [Authorize]
        [HttpGet("me")]
        [ProducesResponseType(typeof(CurrentUserResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public ActionResult<CurrentUserResponse> GetCurrentUser()
        {
            if (!_currentUserService.UserId.HasValue)
            {
                return Unauthorized();
            }

            return Ok(new CurrentUserResponse
            {
                UserId = _currentUserService.UserId.Value,
                Email = _currentUserService.Email,
                Roles = User.Claims
                    .Where(claim => claim.Type == System.Security.Claims.ClaimTypes.Role)
                    .Select(claim => claim.Value)
                    .ToArray()
            });
        }
    }
}