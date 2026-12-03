using Microsoft.AspNetCore.Identity;
using TechStoreWebApi.DTOs.Address;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Profile;
using TechStoreWebApi.DTOs.User;
using TechStoreWebApi.Models.Entities.Identity;
using TechStoreWebApi.Models.Enums;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Services.Implementations;

public sealed class UserService(
    IUserRepository userRepository,
    ICurrentUserService currentUserService,
    IPasswordHasher<User> passwordHasher,
    ILogger<UserService> logger) : IUserService
{
    private static readonly HashSet<string> PrivilegedRoleNames =
        new(StringComparer.OrdinalIgnoreCase) { "OWNER", "ADMIN" };

    public async Task<UserProfileResponse> GetProfileAsync(
        CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdWithRolesAsync(
            RequireCurrentUserId(), cancellationToken)
            ?? throw new UserNotFoundException("Không tìm thấy hồ sơ người dùng.");
        return ToProfileResponse(user);
    }

    public async Task<UserProfileResponse> UpdateProfileAsync(
        UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        var userId = RequireCurrentUserId();
        var user = await userRepository.GetTrackedByIdWithRolesAsync(userId, cancellationToken)
            ?? throw new UserNotFoundException("Không tìm thấy hồ sơ người dùng.");
        var phone = NormalizeOptional(request.Phone);

        if (phone is not null && await userRepository.ExistsByPhoneAsync(
                phone, userId, cancellationToken))
        {
            throw new UserConflictException("Số điện thoại đã được sử dụng bởi tài khoản khác.");
        }

        user.FullName = NormalizeRequired(request.FullName, nameof(request.FullName));
        user.Phone = phone;
        user.UpdatedAt = DateTime.UtcNow;
        await userRepository.SaveChangesAsync(cancellationToken);
        return ToProfileResponse(user);
    }

    public async Task ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(
                request.NewPassword,
                request.ConfirmNewPassword,
                StringComparison.Ordinal))
        {
            throw new UserBadRequestException("Mật khẩu mới và phần xác nhận không trùng khớp.");
        }

        if (string.Equals(request.NewPassword, request.CurrentPassword, StringComparison.Ordinal))
        {
            throw new UserBadRequestException("Mật khẩu mới phải khác mật khẩu hiện tại.");
        }

        var user = await userRepository.GetTrackedByIdWithRolesAsync(
            RequireCurrentUserId(), cancellationToken)
            ?? throw new UserNotFoundException("Không tìm thấy tài khoản người dùng.");
        var verification = passwordHasher.VerifyHashedPassword(
            user, user.PasswordHash, request.CurrentPassword);

        if (verification == PasswordVerificationResult.Failed)
        {
            throw new UserBadRequestException("Mật khẩu hiện tại không chính xác.");
        }

        user.PasswordHash = passwordHasher.HashPassword(user, request.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;
        await userRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task<PagedResult<UserAdminResponse>> ListAsync(
        PagedQuery query,
        UserQueryFilter filter,
        CancellationToken cancellationToken)
    {
        ValidatePaging(query);
        if (filter.Status.HasValue && !Enum.IsDefined(filter.Status.Value))
        {
            throw new UserBadRequestException("Trạng thái tài khoản không hợp lệ.");
        }

        var (users, totalCount) = await userRepository.ListAsync(
            query, filter, cancellationToken);
        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)query.PageSize);
        return new PagedResult<UserAdminResponse>(
            users.Select(ToAdminResponse).ToArray(),
            query.PageNumber,
            query.PageSize,
            totalCount,
            totalPages);
    }

    public async Task<UserDetailAdminResponse> GetByIdAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdWithRolesAndAddressesAsync(
            userId, cancellationToken)
            ?? throw new UserNotFoundException($"Không tìm thấy tài khoản '{userId}'.");

        return new UserDetailAdminResponse(
            user.Id,
            user.Email,
            user.FullName,
            user.Phone,
            user.Status,
            GetRoleNames(user),
            user.Addresses.Select(ToAddressResponse).ToArray(),
            ToUtcOffset(user.CreatedAt),
            ToUtcOffset(user.UpdatedAt),
            ToUtcOffsetNullable(user.LastLoginAt));
    }

    public async Task<UserAdminResponse> UpdateStatusAsync(
        Guid userId,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(request.Status))
        {
            throw new UserBadRequestException("Trạng thái tài khoản không hợp lệ.");
        }

        var reason = NormalizeRequired(request.Reason, nameof(request.Reason));
        var currentUserId = RequireCurrentUserId();
        if (currentUserId == userId)
        {
            throw new UserBadRequestException("Không thể tự thay đổi trạng thái tài khoản của mình.");
        }

        var user = await userRepository.GetTrackedByIdWithRolesAsync(
            userId, cancellationToken)
            ?? throw new UserNotFoundException($"Không tìm thấy tài khoản '{userId}'.");
        if (!currentUserService.IsInRole("OWNER") && HasRole(user, "OWNER"))
        {
            throw new UserForbiddenException("Chỉ OWNER mới được thay đổi trạng thái tài khoản OWNER.");
        }

        user.Status = request.Status;
        user.UpdatedAt = DateTime.UtcNow;
        await userRepository.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "User {TargetUserId} status changed to {Status} by {ActorUserId}. Reason: {Reason}",
            user.Id, user.Status, currentUserId, reason);
        return ToAdminResponse(user);
    }

    public async Task<UserAdminResponse> UpdateRolesAsync(
        Guid userId,
        UpdateUserRolesRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Roles is null || request.Roles.Count == 0)
        {
            throw new UserBadRequestException("Phải chỉ định ít nhất một vai trò.");
        }

        var requestedNames = request.Roles
            .Select(roleName => NormalizeRequired(roleName, nameof(request.Roles)))
            .ToArray();
        if (requestedNames.Any(roleName => roleName.Length > 50))
        {
            throw new UserBadRequestException("Tên vai trò không được vượt quá 50 ký tự.");
        }

        if (requestedNames.Distinct(StringComparer.OrdinalIgnoreCase).Count() != requestedNames.Length)
        {
            throw new UserBadRequestException("Danh sách vai trò không được chứa giá trị trùng lặp.");
        }

        RequireCurrentUserId();
        var user = await userRepository.GetTrackedByIdWithRolesAsync(userId, cancellationToken)
            ?? throw new UserNotFoundException($"Không tìm thấy tài khoản '{userId}'.");
        var isOwner = currentUserService.IsInRole("OWNER");
        var requestedRoleNames = requestedNames
            .Select(roleName => roleName.ToUpperInvariant())
            .ToArray();
        var roles = await userRepository.GetRolesByNamesAsync(
            requestedRoleNames, cancellationToken);
        var foundNames = roles
            .Select(role => role.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var unknownNames = requestedNames
            .Where(roleName => !foundNames.Contains(roleName))
            .ToArray();

        if (unknownNames.Length > 0)
        {
            throw new UserBadRequestException(
                $"Không tìm thấy vai trò: {string.Join(", ", unknownNames)}.");
        }

        var currentPrivilegedRoles = user.UserRoles
            .Select(userRole => userRole.Role.Name)
            .Where(PrivilegedRoleNames.Contains)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var requestedPrivilegedRoles = requestedNames
            .Where(PrivilegedRoleNames.Contains)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!isOwner && !currentPrivilegedRoles.SetEquals(requestedPrivilegedRoles))
        {
            throw new UserForbiddenException(
                "Chỉ OWNER mới được gán hoặc gỡ vai trò OWNER và ADMIN.");
        }

        var existingUserRoles = user.UserRoles.ToArray();
        var existingRoleIds = existingUserRoles
            .Select(userRole => userRole.RoleId)
            .ToHashSet();
        var requestedRoleIds = roles
            .Select(role => role.Id)
            .ToHashSet();
        var rolesToRemove = existingUserRoles
            .Where(userRole => !requestedRoleIds.Contains(userRole.RoleId))
            .ToArray();
        userRepository.RemoveUserRoles(rolesToRemove);
        foreach (var userRole in rolesToRemove)
        {
            user.UserRoles.Remove(userRole);
        }

        foreach (var role in roles.Where(role => !existingRoleIds.Contains(role.Id)))
        {
            user.UserRoles.Add(new UserRole
            {
                UserId = user.Id,
                RoleId = role.Id,
                User = user,
                Role = role
            });
        }

        user.UpdatedAt = DateTime.UtcNow;
        await userRepository.SaveChangesAsync(cancellationToken);
        return ToAdminResponse(user);
    }

    private Guid RequireCurrentUserId() =>
        currentUserService.UserId
        ?? throw new UserUnauthorizedException("Không xác định được người dùng hiện tại.");

    private static void ValidatePaging(PagedQuery query)
    {
        if (query.PageNumber < 1 || query.PageSize is < 1 or > 100)
        {
            throw new UserBadRequestException("Tham số phân trang không hợp lệ.");
        }
    }

    private static string NormalizeRequired(string value, string parameterName)
    {
        var normalized = value?.Trim();
        return string.IsNullOrWhiteSpace(normalized)
            ? throw new UserBadRequestException($"'{parameterName}' không được để trống.")
            : normalized;
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool HasRole(User user, string roleName) =>
        user.UserRoles.Any(userRole => string.Equals(
            userRole.Role.Name, roleName, StringComparison.OrdinalIgnoreCase));

    private static IReadOnlyList<string> GetRoleNames(User user) =>
        user.UserRoles
            .Select(userRole => userRole.Role.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(roleName => roleName, StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static UserProfileResponse ToProfileResponse(User user) =>
        new(
            user.Id,
            user.Email,
            user.FullName,
            user.Phone,
            user.Status,
            GetRoleNames(user),
            ToUtcOffset(user.CreatedAt),
            ToUtcOffset(user.UpdatedAt),
            ToUtcOffsetNullable(user.LastLoginAt));

    private static UserAdminResponse ToAdminResponse(User user) =>
        new(
            user.Id,
            user.Email,
            user.FullName,
            user.Phone,
            user.Status,
            GetRoleNames(user),
            ToUtcOffset(user.CreatedAt),
            ToUtcOffset(user.UpdatedAt),
            ToUtcOffsetNullable(user.LastLoginAt));

    private static AddressResponse ToAddressResponse(Address address) =>
        new(
            address.Id,
            address.ReceiverName,
            address.ReceiverPhone,
            address.Province,
            address.ProvinceCode,
            address.District,
            address.DistrictCode,
            address.Ward,
            address.WardCode,
            address.AddressLine,
            address.IsDefault,
            ToUtcOffset(address.CreatedAt),
            ToUtcOffset(address.UpdatedAt));

    private static DateTimeOffset? ToUtcOffsetNullable(DateTime? value) =>
        value.HasValue ? ToUtcOffset(value.Value) : null;

    private static DateTimeOffset ToUtcOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
