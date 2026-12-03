using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Data;
using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Models.Entities.Catalog;
using TechStoreWebApi.Repositories.Interfaces;

namespace TechStoreWebApi.Repositories.Implementations;

public sealed class BrandRepository(AppDbContext dbContext)
    : CatalogRepositoryBase(dbContext), IBrandRepository
{
    public async Task<CatalogPageResult<Brand>> ListAsync(
        PagedQuery query, CancellationToken cancellationToken)
    {
        var brands = DbContext.Brands.AsNoTracking().Where(brand => brand.Status == "ACTIVE");
        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var search = query.SearchTerm.Trim();
            brands = brands.Where(brand => brand.Name.Contains(search) || brand.Slug.Contains(search));
        }
        brands = (query.SortBy?.ToLowerInvariant(), query.IsDescending) switch
        {
            ("slug", false) => brands.OrderBy(brand => brand.Slug),
            ("slug", true) => brands.OrderByDescending(brand => brand.Slug),
            ("createdat", false) => brands.OrderBy(brand => brand.CreatedAt),
            ("createdat", true) => brands.OrderByDescending(brand => brand.CreatedAt),
            (_, true) => brands.OrderByDescending(brand => brand.Name),
            _ => brands.OrderBy(brand => brand.Name)
        };
        var totalItems = await brands.CountAsync(cancellationToken);
        var items = await brands.Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize).ToListAsync(cancellationToken);
        return CreatePage(items, totalItems);
    }

    public Task<Brand?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.Brands.AsNoTracking()
            .FirstOrDefaultAsync(brand => brand.Id == id && brand.Status == "ACTIVE", cancellationToken);

    public Task<Brand?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.Brands.FirstOrDefaultAsync(brand => brand.Id == id, cancellationToken);

    public Task<Brand?> GetTrackedByNameAsync(string name, CancellationToken cancellationToken) =>
        DbContext.Brands.FirstOrDefaultAsync(brand => brand.Name == name, cancellationToken);

    public Task<bool> NameOrSlugExistsAsync(
        string name, string slug, Guid? exceptId, CancellationToken cancellationToken) =>
        DbContext.Brands.AnyAsync(brand =>
            (brand.Name == name || brand.Slug == slug) &&
            (!exceptId.HasValue || brand.Id != exceptId.Value), cancellationToken);

    public Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken) =>
        DbContext.Brands.AnyAsync(brand => brand.Slug == slug, cancellationToken);

    public Task AddAsync(Brand brand, CancellationToken cancellationToken) =>
        DbContext.Brands.AddAsync(brand, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        SaveChangesCoreAsync(cancellationToken);
}
