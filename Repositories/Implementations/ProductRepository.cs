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
        PagedQuery query, Guid? categoryId, Guid? brandId, string? status, CancellationToken cancellationToken)
    {
        var products = DbContext.Products.AsNoTracking();

        if (categoryId.HasValue)
        {
            products = products.Where(product => product.CategoryId == categoryId.Value);
        }
        if (brandId.HasValue)
        {
            products = products.Where(product => product.BrandId == brandId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "ALL", StringComparison.OrdinalIgnoreCase))
        {
            var normalizedStatus = status.Trim().ToUpperInvariant();
            products = products.Where(product => product.Status == normalizedStatus);
        }
        else if (status is null)
        {
            // Mặc định: lấy các sản phẩm (cả ACTIVE và INACTIVE) có Category và Brand đang hoạt động
            products = products.Where(product => product.Category.Status == "ACTIVE" && product.Brand.Status == "ACTIVE");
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
        var totalItems = await products.CountAsync(cancellationToken);
        var items = await products.Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize).ToListAsync(cancellationToken);
        return CreatePage(items, totalItems);
    }

    public Task<Product?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.Products.AsNoTracking().FirstOrDefaultAsync(product =>
            product.Id == id && product.Status == "ACTIVE" &&
            product.Category.Status == "ACTIVE" && product.Brand.Status == "ACTIVE", cancellationToken);

    public Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.Products.AsNoTracking().FirstOrDefaultAsync(product =>
            product.Id == id, cancellationToken);

    public Task<Product?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.Products.FirstOrDefaultAsync(product => product.Id == id, cancellationToken);

    public Task<bool> SlugExistsAsync(string slug, Guid? exceptId, CancellationToken cancellationToken) =>
        DbContext.Products.AnyAsync(product =>
            product.Slug == slug && (!exceptId.HasValue || product.Id != exceptId.Value),
            cancellationToken);

    public Task<bool> ActiveCategoryExistsAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.Categories.AnyAsync(category => category.Id == id && category.Status == "ACTIVE", cancellationToken);

    public Task<bool> ActiveBrandExistsAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.Brands.AnyAsync(brand => brand.Id == id && brand.Status == "ACTIVE", cancellationToken);

    public Task AddAsync(Product product, CancellationToken cancellationToken) =>
        DbContext.Products.AddAsync(product, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        SaveChangesCoreAsync(cancellationToken);
}
