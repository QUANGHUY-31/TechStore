using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Data;
using TechStoreWebApi.Models.Entities.Identity;
using TechStoreWebApi.Repositories.Interfaces;

namespace TechStoreWebApi.Repositories.Implementations
{
    public class UserRepository : IUserRepository
    {
        private readonly AppDbContext _dbContext;

        public UserRepository(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public Task<bool> ExistsByEmailAsync(
            string email,
            CancellationToken cancellationToken = default)
        {
            return _dbContext.Users
                .AsNoTracking()
                .AnyAsync(user => user.Email == email, cancellationToken);
        }

        public Task<User?> GetByEmailWithRolesAsync(
            string email,
            CancellationToken cancellationToken = default)
        {
            return _dbContext.Users
                .Include(user => user.UserRoles)
                    .ThenInclude(userRole => userRole.Role)
                .SingleOrDefaultAsync(user => user.Email == email, cancellationToken);
        }

        public Task<User?> GetByIdWithRolesAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            return _dbContext.Users
                .AsNoTracking()
                .Include(user => user.UserRoles)
                    .ThenInclude(userRole => userRole.Role)
                .SingleOrDefaultAsync(user => user.Id == userId, cancellationToken);
        }

        public Task<Role?> GetRoleByNameAsync(
            string roleName,
            CancellationToken cancellationToken = default)
        {
            return _dbContext.Roles
                .SingleOrDefaultAsync(role => role.Name == roleName, cancellationToken);
        }

        public Task AddAsync(User user, CancellationToken cancellationToken = default)
        {
            return _dbContext.Users.AddAsync(user, cancellationToken).AsTask();
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            return _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}