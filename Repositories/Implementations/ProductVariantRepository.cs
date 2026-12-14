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
        PagedQuery query, Guid? productId, string? status, CancellationToken cancellationToken, bool admin = false)
    {
        var variants = DbContext.ProductVariants.AsNoTracking();
        if (!admin)
        {
            var publicProducts = await PublicProductsAsync(cancellationToken);
            variants = variants.Where(variant => variant.Status == "ACTIVE" && publicProducts.Any(p => p.Id == variant.ProductId));
        }
        if (productId.HasValue) variants = variants.Where(variant => variant.ProductId == productId.Value);
        if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status.Trim(), "ALL", StringComparison.OrdinalIgnoreCase))
        {
            var normalized = status.Trim().ToUpperInvariant();
            if (normalized is not ("ACTIVE" or "INACTIVE")) throw new ArgumentException("Status phải là ACTIVE, INACTIVE hoặc ALL.", nameof(status));
            variants = variants.Where(v => v.Status == normalized);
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
        var items = await variants.Skip((int)Math.Min((long)(query.PageNumber - 1) * query.PageSize, int.MaxValue))
            .Take(query.PageSize).ToListAsync(cancellationToken);
        return CreatePage(items, totalItems);
    }

    public async Task<ProductVariant?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var publicProducts = await PublicProductsAsync(cancellationToken);
        return await DbContext.ProductVariants.AsNoTracking().FirstOrDefaultAsync(variant =>
            variant.Id == id && variant.Status == "ACTIVE" && publicProducts.Any(p => p.Id == variant.ProductId), cancellationToken);
    }

    public Task<ProductVariant?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.ProductVariants.AsNoTracking().FirstOrDefaultAsync(variant =>
            variant.Id == id, cancellationToken);

    public Task<ProductVariant?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.ProductVariants.FirstOrDefaultAsync(variant => variant.Id == id, cancellationToken);

    public Task<bool> SkuExistsAsync(string sku, Guid? exceptId, CancellationToken cancellationToken) =>
        DbContext.ProductVariants.AnyAsync(variant =>
            variant.Sku == sku && (!exceptId.HasValue || variant.Id != exceptId.Value),
            cancellationToken);

    public Task<bool> ProductExistsAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.Products.AnyAsync(product =>
            product.Id == id, cancellationToken);

    public Task AddAsync(ProductVariant variant, CancellationToken cancellationToken) =>
        DbContext.ProductVariants.AddAsync(variant, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        SaveChangesCoreAsync(cancellationToken);
}
