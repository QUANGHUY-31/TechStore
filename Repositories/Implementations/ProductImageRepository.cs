using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Data;
using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Models.Entities.Catalog;
using TechStoreWebApi.Repositories.Interfaces;

namespace TechStoreWebApi.Repositories.Implementations;

public sealed class ProductImageRepository(AppDbContext dbContext)
    : CatalogRepositoryBase(dbContext), IProductImageRepository
{
    public async Task<CatalogPageResult<ProductImage>> ListAsync(
        PagedQuery query, Guid? productId, Guid? variantId, CancellationToken cancellationToken, bool admin = false)
    {
        var images = DbContext.ProductImages.AsNoTracking();
        if (!admin)
        {
            var publicProducts = await PublicProductsAsync(cancellationToken);
            images = images.Where(image => (image.VariantId == null || image.Variant!.Status == "ACTIVE") && publicProducts.Any(p => p.Id == image.ProductId));
        }
        if (productId.HasValue) images = images.Where(image => image.ProductId == productId.Value);
        if (variantId.HasValue) images = images.Where(image => image.VariantId == variantId.Value);
        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var search = query.SearchTerm.Trim();
            images = images.Where(image => image.ImageUrl.Contains(search));
        }
        images = (query.SortBy?.ToLowerInvariant(), query.IsDescending) switch
        {
            ("sortorder", false) => images.OrderBy(image => image.SortOrder),
            ("sortorder", true) => images.OrderByDescending(image => image.SortOrder),
            ("createdat", false) => images.OrderBy(image => image.CreatedAt),
            ("createdat", true) => images.OrderByDescending(image => image.CreatedAt),
            (_, true) => images.OrderByDescending(image => image.Id),
            _ => images.OrderBy(image => image.Id)
        };
        var totalItems = await images.CountAsync(cancellationToken);
        var items = await images.Skip((int)Math.Min((long)(query.PageNumber - 1) * query.PageSize, int.MaxValue))
            .Take(query.PageSize).ToListAsync(cancellationToken);
        return CreatePage(items, totalItems);
    }

    public async Task<ProductImage?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var publicProducts = await PublicProductsAsync(cancellationToken);
        return await DbContext.ProductImages.AsNoTracking().FirstOrDefaultAsync(image =>
            image.Id == id && (image.VariantId == null || image.Variant!.Status == "ACTIVE") && publicProducts.Any(p => p.Id == image.ProductId), cancellationToken);
    }

    public Task<ProductImage?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.ProductImages.AsNoTracking().FirstOrDefaultAsync(image => image.Id == id, cancellationToken);

    public Task<ProductImage?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.ProductImages.FirstOrDefaultAsync(image => image.Id == id, cancellationToken);

    public Task<bool> ProductExistsAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.Products.AnyAsync(product => product.Id == id, cancellationToken);

    public Task<bool> VariantBelongsToProductAsync(
        Guid variantId, Guid productId, CancellationToken cancellationToken) =>
        DbContext.ProductVariants.AnyAsync(variant => variant.Id == variantId &&
            variant.ProductId == productId, cancellationToken);

    public Task AddAsync(ProductImage image, CancellationToken cancellationToken) =>
        DbContext.ProductImages.AddAsync(image, cancellationToken).AsTask();

    public void Remove(ProductImage image) => DbContext.ProductImages.Remove(image);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        SaveChangesCoreAsync(cancellationToken);
}
