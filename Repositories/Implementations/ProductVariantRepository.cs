using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Data;
using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Models.Entities.Catalog;
using TechStoreWebApi.Repositories.Interfaces;

namespace TechStoreWebApi.Repositories.Implementations;

public sealed class ProductVariantRepository(AppDbContext dbContext)
    : CatalogRepositoryBase(dbContext), IProductVariantRepository
{
    public async Task<CatalogPageResult<ProductVariant>> ListAsync(
        PagedQuery query, Guid? productId, string? status, CancellationToken cancellationToken)
    {
        var variants = DbContext.ProductVariants.AsNoTracking();

        if (productId.HasValue)
        {
            variants = variants.Where(variant => variant.ProductId == productId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "ALL", StringComparison.OrdinalIgnoreCase))
        {
            var normalizedStatus = status.Trim().ToUpperInvariant();
            variants = variants.Where(variant => variant.Status == normalizedStatus);
        }
        else if (status is null && !productId.HasValue)
        {
            variants = variants.Where(variant => variant.Status == "ACTIVE" &&
                variant.Product.Status == "ACTIVE" &&
                variant.Product.Category.Status == "ACTIVE" &&
                variant.Product.Brand.Status == "ACTIVE");
        }

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var search = query.SearchTerm.Trim();
            variants = variants.Where(variant =>
                variant.Sku.Contains(search) || variant.VariantName.Contains(search));
        }
        variants = (query.SortBy?.ToLowerInvariant(), query.IsDescending) switch
        {
            ("sku", false) => variants.OrderBy(variant => variant.Sku),
            ("sku", true) => variants.OrderByDescending(variant => variant.Sku),
            ("price", false) => variants.OrderBy(variant => variant.Price),
            ("price", true) => variants.OrderByDescending(variant => variant.Price),
            ("createdat", false) => variants.OrderBy(variant => variant.CreatedAt),
            ("createdat", true) => variants.OrderByDescending(variant => variant.CreatedAt),
            (_, true) => variants.OrderByDescending(variant => variant.VariantName),
            _ => variants.OrderBy(variant => variant.VariantName)
        };
        var totalItems = await variants.CountAsync(cancellationToken);
        var items = await variants.Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize).ToListAsync(cancellationToken);
        return CreatePage(items, totalItems);
    }

    public Task<ProductVariant?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.ProductVariants.AsNoTracking().FirstOrDefaultAsync(variant =>
            variant.Id == id && variant.Status == "ACTIVE" &&
            variant.Product.Status == "ACTIVE" &&
            variant.Product.Category.Status == "ACTIVE" &&
            variant.Product.Brand.Status == "ACTIVE", cancellationToken);

    public Task<ProductVariant?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.ProductVariants.AsNoTracking().FirstOrDefaultAsync(variant =>
            variant.Id == id, cancellationToken);

    public Task<ProductVariant?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.ProductVariants.FirstOrDefaultAsync(variant => variant.Id == id, cancellationToken);

    public Task<bool> SkuExistsAsync(string sku, Guid? exceptId, CancellationToken cancellationToken) =>
        DbContext.ProductVariants.AnyAsync(variant =>
            variant.Sku == sku && (!exceptId.HasValue || variant.Id != exceptId.Value),
            cancellationToken);

    public Task<bool> ActiveProductExistsAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.Products.AnyAsync(product =>
            product.Id == id && product.Status == "ACTIVE" &&
            product.Category.Status == "ACTIVE" && product.Brand.Status == "ACTIVE", cancellationToken);

    public Task AddAsync(ProductVariant variant, CancellationToken cancellationToken) =>
        DbContext.ProductVariants.AddAsync(variant, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        SaveChangesCoreAsync(cancellationToken);
}
