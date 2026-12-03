using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Profile;
using TechStoreWebApi.DTOs.User;

namespace TechStoreWebApi.Services.Interfaces;

public interface IUserService
{
    Task<UserProfileResponse> GetProfileAsync(CancellationToken cancellationToken);

    Task<UserProfileResponse> UpdateProfileAsync(
        UpdateProfileRequest request,
        CancellationToken cancellationToken);

    Task ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken cancellationToken);

    Task<PagedResult<UserAdminResponse>> ListAsync(
        PagedQuery query,
        UserQueryFilter filter,
        CancellationToken cancellationToken);

    Task<UserDetailAdminResponse> GetByIdAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<UserAdminResponse> UpdateStatusAsync(
        Guid userId,
        UpdateUserStatusRequest request,
        CancellationToken cancellationToken);

    Task<UserAdminResponse> UpdateRolesAsync(
        Guid userId,
        UpdateUserRolesRequest request,
        CancellationToken cancellationToken);
}
