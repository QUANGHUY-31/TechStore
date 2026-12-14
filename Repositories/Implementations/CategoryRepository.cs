using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Data;
using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Models.Entities.Catalog;
using TechStoreWebApi.Repositories.Interfaces;

namespace TechStoreWebApi.Repositories.Implementations;

public sealed class CategoryRepository(AppDbContext dbContext)
    : CatalogRepositoryBase(dbContext), ICategoryRepository
{
    public async Task<T> ExecuteHierarchyMutationAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken)
    {
        await using var transaction = await DbContext.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        // Serialize hierarchy writers before checking parents, preventing concurrent A->B / B->A cycles.
        await DbContext.Categories.FromSqlRaw("SELECT * FROM categories WITH (UPDLOCK, HOLDLOCK)")
            .AsNoTracking().ToListAsync(cancellationToken);
        var result = await operation(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken) =>
        await DbContext.Categories.AsNoTracking().ToListAsync(cancellationToken);

    public async Task<CatalogPageResult<Category>> ListAsync(
        PagedQuery query, Guid? parentId, CancellationToken cancellationToken, bool admin = false)
    {
        var categories = DbContext.Categories.AsNoTracking();
        if (!admin)
        {
            var visible = (await LoadHierarchyAsync(cancellationToken)).VisibleIds().ToArray();
            categories = categories.Where(c => visible.Contains(c.Id));
        }
        if (parentId.HasValue)
        {
            categories = categories.Where(category => category.ParentId == parentId.Value);
        }
        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var search = query.SearchTerm.Trim();
            categories = categories.Where(category =>
                category.Name.Contains(search) || category.Slug.Contains(search));
        }

        categories = (query.SortBy?.ToLowerInvariant(), query.IsDescending) switch
        {
            ("slug", false) => categories.OrderBy(category => category.Slug),
            ("slug", true) => categories.OrderByDescending(category => category.Slug),
            ("createdat", false) => categories.OrderBy(category => category.CreatedAt),
            ("createdat", true) => categories.OrderByDescending(category => category.CreatedAt),
            ("updatedat", false) => categories.OrderBy(category => category.UpdatedAt),
            ("updatedat", true) => categories.OrderByDescending(category => category.UpdatedAt),
            ("name", true) => categories.OrderByDescending(category => category.Name),
            ("name", false) => categories.OrderBy(category => category.Name),
            (_, true) => categories.OrderByDescending(category => category.SortOrder).ThenBy(category => category.Name),
            _ => categories.OrderBy(category => category.SortOrder).ThenBy(category => category.Name)
        };
        categories = ((IOrderedQueryable<Category>)categories).ThenBy(c => c.Id);
        var totalItems = await categories.CountAsync(cancellationToken);
        var items = await categories
            .Skip((int)Math.Min((long)(query.PageNumber - 1) * query.PageSize, int.MaxValue))
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        return CreatePage(items, totalItems);
    }

    public async Task<Category?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var hierarchy = await LoadHierarchyAsync(cancellationToken);
        return hierarchy.VisibleIds().Contains(id) ? hierarchy.Categories.First(c => c.Id == id) : null;
    }

    public Task<Category?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.Categories.FirstOrDefaultAsync(category => category.Id == id, cancellationToken);

    public Task<bool> SlugExistsAsync(string slug, Guid? exceptId, CancellationToken cancellationToken) =>
        DbContext.Categories.AnyAsync(category =>
            category.Slug == slug && (!exceptId.HasValue || category.Id != exceptId.Value),
            cancellationToken);

    public Task AddAsync(Category category, CancellationToken cancellationToken) =>
        DbContext.Categories.AddAsync(category, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        SaveChangesCoreAsync(cancellationToken);
}
