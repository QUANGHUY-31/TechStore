using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.User;
using TechStoreWebApi.Models.Entities.Identity;

namespace TechStoreWebApi.Repositories.Interfaces
{
    public interface IUserRepository
    {
        Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default);

        Task<User?> GetByEmailWithRolesAsync(
            string email,
            CancellationToken cancellationToken = default);

        Task<User?> GetByIdWithRolesAsync(
            Guid userId,
            CancellationToken cancellationToken = default);

        Task<User?> GetTrackedByIdWithRolesAsync(
            Guid userId,
            CancellationToken cancellationToken = default);

        Task<User?> GetByIdWithRolesAndAddressesAsync(
            Guid userId,
            CancellationToken cancellationToken = default);

        Task<(IReadOnlyList<User> Items, int TotalCount)> ListAsync(
            PagedQuery query,
            UserQueryFilter filter,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<Role>> GetRolesByNamesAsync(
            IReadOnlyCollection<string> roleNames,
            CancellationToken cancellationToken = default);

        Task<bool> ExistsByPhoneAsync(
            string phone,
            Guid exceptUserId,
            CancellationToken cancellationToken = default);

        void RemoveUserRoles(IEnumerable<UserRole> userRoles);

        Task<Role?> GetRoleByNameAsync(
            string roleName,
            CancellationToken cancellationToken = default);

        Task AddAsync(User user, CancellationToken cancellationToken = default);

        Task SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
