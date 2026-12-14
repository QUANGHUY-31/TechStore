using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Data;
using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Models.Entities.Catalog;
using TechStoreWebApi.Repositories.Interfaces;

namespace TechStoreWebApi.Repositories.Implementations;

public sealed class ProductRepository(AppDbContext dbContext)
    : CatalogRepositoryBase(dbContext), IProductRepository
{
    public async Task<CatalogPageResult<Product>> ListAsync(
        PagedQuery query, Guid? categoryId, Guid? brandId, string? status, CancellationToken cancellationToken, bool includeDescendants = false, bool admin = false)
    {
        var products = DbContext.Products.AsNoTracking();

        var hierarchy = await LoadHierarchyAsync(cancellationToken);
        if (!admin)
        {
            var visibleIds = hierarchy.VisibleIds().ToArray();
            products = products.Where(p => p.Status == "ACTIVE" && p.Brand.Status == "ACTIVE" && visibleIds.Contains(p.CategoryId));
        }
        if (categoryId.HasValue)
        {
            var categoryIds = includeDescendants ? hierarchy.DescendantIds(categoryId.Value).ToArray() : new[] { categoryId.Value };
            products = products.Where(p => categoryIds.Contains(p.CategoryId));
        }
        if (brandId.HasValue) products = products.Where(p => p.BrandId == brandId.Value);
        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status.Trim(), "ALL", StringComparison.OrdinalIgnoreCase))
        {
            var normalizedStatus = status.Trim().ToUpperInvariant();
            if (normalizedStatus is not ("ACTIVE" or "INACTIVE"))
                throw new ArgumentException("Status phải là ACTIVE, INACTIVE hoặc ALL.", nameof(status));
            products = products.Where(p => p.Status == normalizedStatus);
        }

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var search = query.SearchTerm.Trim();
            products = products.Where(product => product.Name.Contains(search) || product.Slug.Contains(search));
        }
        products = (query.SortBy?.ToLowerInvariant(), query.IsDescending) switch
        {
            ("slug", false) => products.OrderBy(product => product.Slug),
            ("slug", true) => products.OrderByDescending(product => product.Slug),
            ("createdat", false) => products.OrderBy(product => product.CreatedAt),
            ("createdat", true) => products.OrderByDescending(product => product.CreatedAt),
            ("updatedat", false) => products.OrderBy(product => product.UpdatedAt),
            ("updatedat", true) => products.OrderByDescending(product => product.UpdatedAt),
            (_, true) => products.OrderByDescending(product => product.Name),
            _ => products.OrderBy(product => product.Name)
        };
        products = ((IOrderedQueryable<Product>)products).ThenBy(p => p.Id);
        var totalItems = await products.CountAsync(cancellationToken);
        var items = await products.Skip((int)Math.Min((long)(query.PageNumber - 1) * query.PageSize, int.MaxValue))
            .Take(query.PageSize).ToListAsync(cancellationToken);
        return CreatePage(items, totalItems);
    }

    public async Task<Product?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var visible = (await LoadHierarchyAsync(cancellationToken)).VisibleIds().ToArray();
        return await DbContext.Products.AsNoTracking().FirstOrDefaultAsync(product =>
            product.Id == id && product.Status == "ACTIVE" &&
            visible.Contains(product.CategoryId) && product.Brand.Status == "ACTIVE", cancellationToken);
    }

    public Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.Products.AsNoTracking().FirstOrDefaultAsync(product =>
            product.Id == id, cancellationToken);

    public Task<Product?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.Products.FirstOrDefaultAsync(product => product.Id == id, cancellationToken);

    public Task<bool> SlugExistsAsync(string slug, Guid? exceptId, CancellationToken cancellationToken) =>
        DbContext.Products.AnyAsync(product =>
            product.Slug == slug && (!exceptId.HasValue || product.Id != exceptId.Value),
            cancellationToken);

    public Task<bool> CategoryExistsAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.Categories.AnyAsync(category => category.Id == id, cancellationToken);

    public Task<bool> BrandExistsAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.Brands.AnyAsync(brand => brand.Id == id, cancellationToken);

    public Task AddAsync(Product product, CancellationToken cancellationToken) =>
        DbContext.Products.AddAsync(product, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        SaveChangesCoreAsync(cancellationToken);
}
