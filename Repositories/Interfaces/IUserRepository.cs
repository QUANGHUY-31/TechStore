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

        Task<Role?> GetRoleByNameAsync(
            string roleName,
            CancellationToken cancellationToken = default);

        Task AddAsync(User user, CancellationToken cancellationToken = default);

        Task SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}