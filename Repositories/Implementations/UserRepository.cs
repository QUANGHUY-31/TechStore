using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Data;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.User;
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

        public Task<User?> GetTrackedByIdWithRolesAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            return _dbContext.Users
                .Include(user => user.UserRoles)
                    .ThenInclude(userRole => userRole.Role)
                .SingleOrDefaultAsync(user => user.Id == userId, cancellationToken);
        }

        public Task<User?> GetByIdWithRolesAndAddressesAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            return _dbContext.Users
                .AsNoTracking()
                .AsSplitQuery()
                .Include(user => user.UserRoles)
                    .ThenInclude(userRole => userRole.Role)
                .Include(user => user.Addresses
                    .OrderByDescending(address => address.IsDefault)
                    .ThenBy(address => address.CreatedAt))
                .SingleOrDefaultAsync(user => user.Id == userId, cancellationToken);
        }

        public async Task<(IReadOnlyList<User> Items, int TotalCount)> ListAsync(
            PagedQuery query,
            UserQueryFilter filter,
            CancellationToken cancellationToken = default)
        {
            var users = _dbContext.Users.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var search = filter.Search.Trim();
                users = users.Where(user =>
                    user.Email.Contains(search) ||
                    user.FullName.Contains(search) ||
                    (user.Phone != null && user.Phone.Contains(search)));
            }

            if (!string.IsNullOrWhiteSpace(filter.Role))
            {
                var roleName = filter.Role.Trim().ToUpperInvariant();
                users = users.Where(user => user.UserRoles.Any(userRole =>
                    userRole.Role.Name == roleName));
            }

            if (filter.Status.HasValue)
            {
                users = users.Where(user => user.Status == filter.Status.Value);
            }

            var totalCount = await users.CountAsync(cancellationToken);
            var offset = (int)Math.Min(
                (long)(query.PageNumber - 1) * query.PageSize,
                int.MaxValue);
            var items = await Sort(users, query)
                .AsSplitQuery()
                .Include(user => user.UserRoles)
                    .ThenInclude(userRole => userRole.Role)
                .Skip(offset)
                .Take(query.PageSize)
                .ToListAsync(cancellationToken);

            return (items, totalCount);
        }

        public async Task<IReadOnlyList<Role>> GetRolesByNamesAsync(
            IReadOnlyCollection<string> roleNames,
            CancellationToken cancellationToken = default)
        {
            if (roleNames.Count == 0)
            {
                return Array.Empty<Role>();
            }

            return await _dbContext.Roles
                .Where(role => roleNames.Contains(role.Name))
                .ToListAsync(cancellationToken);
        }

        public Task<bool> ExistsByPhoneAsync(
            string phone,
            Guid exceptUserId,
            CancellationToken cancellationToken = default)
        {
            return _dbContext.Users
                .AsNoTracking()
                .AnyAsync(user => user.Phone == phone && user.Id != exceptUserId,
                    cancellationToken);
        }

        public void RemoveUserRoles(IEnumerable<UserRole> userRoles)
        {
            _dbContext.UserRoles.RemoveRange(userRoles);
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

        private static IOrderedQueryable<User> Sort(
            IQueryable<User> users,
            PagedQuery query) =>
            (query.SortBy?.ToLowerInvariant(), query.IsDescending) switch
            {
                ("email", false) => users.OrderBy(user => user.Email).ThenBy(user => user.Id),
                ("email", true) => users.OrderByDescending(user => user.Email).ThenByDescending(user => user.Id),
                ("fullname", false) => users.OrderBy(user => user.FullName).ThenBy(user => user.Id),
                ("fullname", true) => users.OrderByDescending(user => user.FullName).ThenByDescending(user => user.Id),
                ("status", false) => users.OrderBy(user => user.Status).ThenBy(user => user.Id),
                ("status", true) => users.OrderByDescending(user => user.Status).ThenByDescending(user => user.Id),
                ("updatedat", false) => users.OrderBy(user => user.UpdatedAt).ThenBy(user => user.Id),
                ("updatedat", true) => users.OrderByDescending(user => user.UpdatedAt).ThenByDescending(user => user.Id),
                ("createdat", false) => users.OrderBy(user => user.CreatedAt).ThenBy(user => user.Id),
                ("createdat", true) => users.OrderByDescending(user => user.CreatedAt).ThenByDescending(user => user.Id),
                (_, true) => users.OrderByDescending(user => user.CreatedAt).ThenByDescending(user => user.Id),
                _ => users.OrderBy(user => user.CreatedAt).ThenBy(user => user.Id)
            };
    }
}
