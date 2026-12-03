using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Models.Entities.Catalog;

namespace TechStoreWebApi.Repositories.Interfaces;

public sealed record CatalogPageResult<TEntity>(
    IReadOnlyList<TEntity> Items,
    int TotalItems);

public interface ICategoryRepository
{
    Task<CatalogPageResult<Category>> ListAsync(PagedQuery query, Guid? parentId, CancellationToken cancellationToken);
    Task<Category?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Category?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> SlugExistsAsync(string slug, Guid? exceptId, CancellationToken cancellationToken);
    Task<bool> IsActiveParentAsync(Guid id, CancellationToken cancellationToken);
    Task<Guid?> GetParentIdAsync(Guid id, CancellationToken cancellationToken);
    Task AddAsync(Category category, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public interface IBrandRepository
{
    Task<CatalogPageResult<Brand>> ListAsync(PagedQuery query, CancellationToken cancellationToken);
    Task<Brand?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Brand?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Brand?> GetTrackedByNameAsync(string name, CancellationToken cancellationToken);
    Task<bool> NameOrSlugExistsAsync(string name, string slug, Guid? exceptId, CancellationToken cancellationToken);
    Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken);
    Task AddAsync(Brand brand, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public interface IProductRepository
{
    Task<CatalogPageResult<Product>> ListAsync(PagedQuery query, Guid? categoryId, Guid? brandId, string? status, CancellationToken cancellationToken);
    Task<Product?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Product?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> SlugExistsAsync(string slug, Guid? exceptId, CancellationToken cancellationToken);
    Task<bool> ActiveCategoryExistsAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> ActiveBrandExistsAsync(Guid id, CancellationToken cancellationToken);
    Task AddAsync(Product product, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public interface IProductVariantRepository
{
    Task<CatalogPageResult<ProductVariant>> ListAsync(PagedQuery query, Guid? productId, string? status, CancellationToken cancellationToken);
    Task<ProductVariant?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<ProductVariant?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<ProductVariant?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> SkuExistsAsync(string sku, Guid? exceptId, CancellationToken cancellationToken);
    Task<bool> ActiveProductExistsAsync(Guid id, CancellationToken cancellationToken);
    Task AddAsync(ProductVariant variant, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public interface IProductImageRepository
{
    Task<CatalogPageResult<ProductImage>> ListAsync(PagedQuery query, Guid? productId, Guid? variantId, CancellationToken cancellationToken);
    Task<ProductImage?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<ProductImage?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> ActiveProductExistsAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> ActiveVariantBelongsToProductAsync(Guid variantId, Guid productId, CancellationToken cancellationToken);
    Task AddAsync(ProductImage image, CancellationToken cancellationToken);
    void Remove(ProductImage image);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public interface IVariantSpecificationRepository
{
    Task<CatalogPageResult<VariantSpecification>> ListAsync(PagedQuery query, Guid? variantId, CancellationToken cancellationToken);
    Task<VariantSpecification?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<VariantSpecification?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> ActiveVariantExistsAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> NameExistsAsync(Guid variantId, string name, Guid? exceptId, CancellationToken cancellationToken);
    Task AddAsync(VariantSpecification specification, CancellationToken cancellationToken);
    void Remove(VariantSpecification specification);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
