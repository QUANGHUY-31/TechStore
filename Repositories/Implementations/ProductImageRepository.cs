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
        PagedQuery query, Guid? productId, Guid? variantId, CancellationToken cancellationToken)
    {
        var images = DbContext.ProductImages.AsNoTracking();
        if (productId.HasValue)
        {
            images = images.Where(image => image.ProductId == productId.Value);
        }
        else
        {
            images = images.Where(image => image.Product.Status == "ACTIVE" &&
                image.Product.Category.Status == "ACTIVE" &&
                image.Product.Brand.Status == "ACTIVE" &&
                (image.VariantId == null || image.Variant!.Status == "ACTIVE"));
        }
        if (variantId.HasValue)
        {
            images = images.Where(image => image.VariantId == variantId.Value);
        }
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
        var items = await images.Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize).ToListAsync(cancellationToken);
        return CreatePage(items, totalItems);
    }

    public Task<ProductImage?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.ProductImages.AsNoTracking().FirstOrDefaultAsync(image =>
            image.Id == id && image.Product.Status == "ACTIVE" &&
            image.Product.Category.Status == "ACTIVE" &&
            image.Product.Brand.Status == "ACTIVE" &&
            (image.VariantId == null || image.Variant!.Status == "ACTIVE"), cancellationToken);

    public Task<ProductImage?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.ProductImages.FirstOrDefaultAsync(image => image.Id == id, cancellationToken);

    public Task<bool> ActiveProductExistsAsync(Guid id, CancellationToken cancellationToken) =>
        DbContext.Products.AnyAsync(product => product.Id == id &&
            product.Status == "ACTIVE" && product.Category.Status == "ACTIVE" &&
            product.Brand.Status == "ACTIVE", cancellationToken);

    public Task<bool> ActiveVariantBelongsToProductAsync(
        Guid variantId, Guid productId, CancellationToken cancellationToken) =>
        DbContext.ProductVariants.AnyAsync(variant => variant.Id == variantId &&
            variant.ProductId == productId && variant.Status == "ACTIVE" &&
            variant.Product.Status == "ACTIVE", cancellationToken);

    public Task AddAsync(ProductImage image, CancellationToken cancellationToken) =>
        DbContext.ProductImages.AddAsync(image, cancellationToken).AsTask();

    public void Remove(ProductImage image) => DbContext.ProductImages.Remove(image);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        SaveChangesCoreAsync(cancellationToken);
}
