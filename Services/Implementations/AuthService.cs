using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using TechStoreWebApi.DTOs.Auth;
using TechStoreWebApi.Helpers;
using TechStoreWebApi.Models.Entities.Identity;
using TechStoreWebApi.Models.Enums;
using TechStoreWebApi.Repositories.Interfaces;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Services.Implementations
{
    public class AuthService : IAuthService
    {
        private const string CustomerRoleName = "CUSTOMER";
        private const string RefreshTokenType = "refresh";
        private const string TokenTypeClaimName = "token_type";

        private readonly IUserRepository _userRepository;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly JwtSettings _jwtSettings;

        public AuthService(
            IUserRepository userRepository,
            IPasswordHasher<User> passwordHasher,
            IOptions<JwtSettings> jwtOptions)
        {
            _userRepository = userRepository;
            _passwordHasher = passwordHasher;
            _jwtSettings = jwtOptions.Value;
        }

        public async Task<AuthenticationTokens> RegisterAsync(
            RegisterRequest request,
            CancellationToken cancellationToken = default)
        {
            var email = NormalizeEmail(request.Email);

            if (await _userRepository.ExistsByEmailAsync(email, cancellationToken))
            {
                throw new InvalidOperationException("Email đã được sử dụng.");
            }

            var customerRole = await _userRepository.GetRoleByNameAsync(
                CustomerRoleName,
                cancellationToken);

            if (customerRole is null)
            {
                throw new InvalidOperationException(
                    "Không tìm thấy role CUSTOMER trong cơ sở dữ liệu.");
            }

            var now = DateTime.UtcNow;
            var user = new User
            {
                Id = Guid.NewGuid(),
                Email = email,
                Phone = NormalizeOptionalValue(request.Phone),
                FullName = request.FullName.Trim(),
                Status = UserStatus.Active,
                CreatedAt = now,
                UpdatedAt = now
            };

            user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
            user.UserRoles.Add(new UserRole
            {
                UserId = user.Id,
                RoleId = customerRole.Id,
                User = user,
                Role = customerRole
            });

            await _userRepository.AddAsync(user, cancellationToken);
            await _userRepository.SaveChangesAsync(cancellationToken);

            return CreateAuthenticationTokens(user, new[] { customerRole.Name });
        }

        public async Task<AuthenticationTokens> LoginAsync(
            LoginRequest request,
            CancellationToken cancellationToken = default)
        {
            var email = NormalizeEmail(request.Email);
            var user = await _userRepository.GetByEmailWithRolesAsync(email, cancellationToken);

            if (user is null ||
                _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password)
                    == PasswordVerificationResult.Failed)
            {
                throw new UnauthorizedAccessException("Email hoặc mật khẩu không chính xác.");
            }

            if (user.Status != UserStatus.Active)
            {
                throw new UnauthorizedAccessException("Tài khoản hiện không thể đăng nhập.");
            }

            var roles = user.UserRoles
                .Select(userRole => userRole.Role.Name)
                .Distinct(StringComparer.Ordinal)
                .ToArray();

            if (roles.Length == 0)
            {
                throw new UnauthorizedAccessException("Tài khoản chưa được gán role.");
            }

            user.LastLoginAt = DateTime.UtcNow;
            user.UpdatedAt = user.LastLoginAt.Value;

            await _userRepository.SaveChangesAsync(cancellationToken);

            return CreateAuthenticationTokens(user, roles);
        }

        public async Task<AuthenticationTokens> RefreshAsync(
            string refreshToken,
            CancellationToken cancellationToken = default)
        {
            var userId = ValidateRefreshToken(refreshToken);
            var user = await _userRepository.GetByIdWithRolesAsync(userId, cancellationToken);

            if (user is null || user.Status != UserStatus.Active)
            {
                throw new UnauthorizedAccessException("Tài khoản hiện không thể làm mới phiên đăng nhập.");
            }

            var roles = user.UserRoles
                .Select(userRole => userRole.Role.Name)
                .Distinct(StringComparer.Ordinal)
                .ToArray();

            if (roles.Length == 0)
            {
                throw new UnauthorizedAccessException("Tài khoản chưa được gán role.");
            }

            return CreateAuthenticationTokens(user, roles);
        }

        public Task LogoutAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Access/refresh tokens are stateless and no revocation store exists in the current schema.
            // The controller removes the refresh-token cookie from the current client.
            return Task.CompletedTask;
        }

        private AuthenticationTokens CreateAuthenticationTokens(
            User user,
            IReadOnlyCollection<string> roles)
        {
            ValidateJwtSettings();

            var accessTokenExpiresAtUtc = DateTime.UtcNow.AddMinutes(
                _jwtSettings.AccessTokenExpirationMinutes);
            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Name, user.FullName),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

            var accessTokenSigningCredentials = new SigningCredentials(
                CreateSymmetricSecurityKey(_jwtSettings.Key),
                SecurityAlgorithms.HmacSha256);

            var accessToken = new JwtSecurityToken(
                issuer: _jwtSettings.Issuer,
                audience: _jwtSettings.Audience,
                claims: claims,
                notBefore: DateTime.UtcNow,
                expires: accessTokenExpiresAtUtc,
                signingCredentials: accessTokenSigningCredentials);

            var refreshTokenExpiresAtUtc = DateTime.UtcNow.AddDays(
                _jwtSettings.RefreshTokenExpirationDays);
            var refreshTokenClaims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new(TokenTypeClaimName, RefreshTokenType)
            };

            var refreshToken = new JwtSecurityToken(
                issuer: _jwtSettings.Issuer,
                audience: _jwtSettings.Audience,
                claims: refreshTokenClaims,
                notBefore: DateTime.UtcNow,
                expires: refreshTokenExpiresAtUtc,
                signingCredentials: new SigningCredentials(
                    CreateSymmetricSecurityKey(_jwtSettings.RefreshTokenKey),
                    SecurityAlgorithms.HmacSha256));

            return new AuthenticationTokens
            {
                Response = new AuthResponse
                {
                    AccessToken = new JwtSecurityTokenHandler().WriteToken(accessToken),
                    ExpiresAtUtc = accessTokenExpiresAtUtc,
                    UserId = user.Id,
                    Email = user.Email,
                    FullName = user.FullName,
                    Roles = roles
                },
                RefreshToken = new JwtSecurityTokenHandler().WriteToken(refreshToken),
                RefreshTokenExpiresAtUtc = refreshTokenExpiresAtUtc
            };
        }

        private Guid ValidateRefreshToken(string refreshToken)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                throw new UnauthorizedAccessException("Refresh token không hợp lệ.");
            }

            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
                var principal = tokenHandler.ValidateToken(
                    refreshToken,
                    new TokenValidationParameters
                    {
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = CreateSymmetricSecurityKey(_jwtSettings.RefreshTokenKey),
                        ValidateIssuer = true,
                        ValidIssuer = _jwtSettings.Issuer,
                        ValidateAudience = true,
                        ValidAudience = _jwtSettings.Audience,
                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.Zero
                    },
                    out _);

                var tokenType = principal.FindFirst(TokenTypeClaimName)?.Value;
                var userIdValue = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

                if (!string.Equals(tokenType, RefreshTokenType, StringComparison.Ordinal) ||
                    !Guid.TryParse(userIdValue, out var userId))
                {
                    throw new UnauthorizedAccessException("Refresh token không hợp lệ.");
                }

                return userId;
            }
            catch (SecurityTokenException)
            {
                throw new UnauthorizedAccessException("Refresh token không hợp lệ hoặc đã hết hạn.");
            }
            catch (ArgumentException)
            {
                throw new UnauthorizedAccessException("Refresh token không hợp lệ.");
            }
        }

        private void ValidateJwtSettings()
        {
            if (string.IsNullOrWhiteSpace(_jwtSettings.Issuer) ||
                string.IsNullOrWhiteSpace(_jwtSettings.Audience) ||
                _jwtSettings.AccessTokenExpirationMinutes <= 0 ||
                _jwtSettings.RefreshTokenExpirationDays <= 0 ||
                Encoding.UTF8.GetByteCount(_jwtSettings.Key) < 32 ||
                Encoding.UTF8.GetByteCount(_jwtSettings.RefreshTokenKey) < 32)
            {
                throw new InvalidOperationException(
                    "Cấu hình JWT không hợp lệ. Jwt:Key và Jwt:RefreshTokenKey phải có ít nhất 32 byte.");
            }
        }

        private static SymmetricSecurityKey CreateSymmetricSecurityKey(string key)
        {
            return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        }

        private static string NormalizeEmail(string email)
        {
            return email.Trim().ToUpperInvariant();
        }

        private static string? NormalizeOptionalValue(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}