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
    public async Task<CatalogPageResult<Category>> ListAsync(
        PagedQuery query, Guid? parentId, CancellationToken cancellationToken)
    {
        var categories = DbContext.Categories.AsNoTracking()
            .Where(category => category.Status == "ACTIVE" &&
                (category.ParentId == null || category.Parent!.Status == "ACTIVE"));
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
            (_, true) => categories.OrderByDescending(category => category.Name),
            _ => categories.OrderBy(category => category.Name)
        };
        var totalItems = await categories.CountAsync(cancellationToken);
        var items = await categories
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        return CreatePage(items, totalItems);
    }

    public Task<Category?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.Categories.AsNoTracking()
            .FirstOrDefaultAsync(category => category.Id == id && category.Status == "ACTIVE" &&
                (category.ParentId == null || category.Parent!.Status == "ACTIVE"), cancellationToken);

    public Task<Category?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.Categories.FirstOrDefaultAsync(category => category.Id == id, cancellationToken);

    public Task<bool> SlugExistsAsync(string slug, Guid? exceptId, CancellationToken cancellationToken) =>
        DbContext.Categories.AnyAsync(category =>
            category.Slug == slug && (!exceptId.HasValue || category.Id != exceptId.Value),
            cancellationToken);

    public Task<bool> IsActiveParentAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.Categories.AnyAsync(category => category.Id == id && category.Status == "ACTIVE", cancellationToken);

    public Task<Guid?> GetParentIdAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.Categories.AsNoTracking()
            .Where(category => category.Id == id)
            .Select(category => category.ParentId)
            .FirstOrDefaultAsync(cancellationToken);

    public Task AddAsync(Category category, CancellationToken cancellationToken) =>
        DbContext.Categories.AddAsync(category, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        SaveChangesCoreAsync(cancellationToken);
}
