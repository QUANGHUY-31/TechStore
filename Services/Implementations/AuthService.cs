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

        public async Task<AuthResponse> RegisterAsync(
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

            return CreateAuthResponse(user, new[] { customerRole.Name });
        }

        public async Task<AuthResponse> LoginAsync(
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

            return CreateAuthResponse(user, roles);
        }

        private AuthResponse CreateAuthResponse(User user, IReadOnlyCollection<string> roles)
        {
            ValidateJwtSettings();

            var expiresAtUtc = DateTime.UtcNow.AddMinutes(_jwtSettings.AccessTokenExpirationMinutes);
            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Name, user.FullName),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

            var signingCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Key)),
                SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _jwtSettings.Issuer,
                audience: _jwtSettings.Audience,
                claims: claims,
                notBefore: DateTime.UtcNow,
                expires: expiresAtUtc,
                signingCredentials: signingCredentials);

            return new AuthResponse
            {
                AccessToken = new JwtSecurityTokenHandler().WriteToken(token),
                ExpiresAtUtc = expiresAtUtc,
                UserId = user.Id,
                Email = user.Email,
                FullName = user.FullName,
                Roles = roles
            };
        }

        private void ValidateJwtSettings()
        {
            if (string.IsNullOrWhiteSpace(_jwtSettings.Issuer) ||
                string.IsNullOrWhiteSpace(_jwtSettings.Audience) ||
                _jwtSettings.AccessTokenExpirationMinutes <= 0 ||
                Encoding.UTF8.GetByteCount(_jwtSettings.Key) < 32)
            {
                throw new InvalidOperationException(
                    "Cấu hình JWT không hợp lệ. Jwt:Key phải có ít nhất 32 byte.");
            }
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