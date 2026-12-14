using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Models.Entities.Catalog;

namespace TechStoreWebApi.Repositories.Interfaces;

public sealed record CatalogPageResult<TEntity>(
    IReadOnlyList<TEntity> Items,
    int TotalItems);

public interface ICategoryRepository
{
    Task<T> ExecuteHierarchyMutationAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken cancellationToken);
    Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken);
    Task<CatalogPageResult<Category>> ListAsync(PagedQuery query, Guid? parentId, CancellationToken cancellationToken, bool admin = false);
    Task<Category?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Category?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> SlugExistsAsync(string slug, Guid? exceptId, CancellationToken cancellationToken);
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
    Task<CatalogPageResult<Product>> ListAsync(PagedQuery query, Guid? categoryId, Guid? brandId, string? status, CancellationToken cancellationToken, bool includeDescendants = false, bool admin = false);
    Task<Product?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Product?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> SlugExistsAsync(string slug, Guid? exceptId, CancellationToken cancellationToken);
    Task<bool> CategoryExistsAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> BrandExistsAsync(Guid id, CancellationToken cancellationToken);
    Task AddAsync(Product product, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public interface IProductVariantRepository
{
    Task<CatalogPageResult<ProductVariant>> ListAsync(PagedQuery query, Guid? productId, string? status, CancellationToken cancellationToken, bool admin = false);
    Task<ProductVariant?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<ProductVariant?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<ProductVariant?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> SkuExistsAsync(string sku, Guid? exceptId, CancellationToken cancellationToken);
    Task<bool> ProductExistsAsync(Guid id, CancellationToken cancellationToken);
    Task AddAsync(ProductVariant variant, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public interface IProductImageRepository
{
    Task<CatalogPageResult<ProductImage>> ListAsync(PagedQuery query, Guid? productId, Guid? variantId, CancellationToken cancellationToken, bool admin = false);
    Task<ProductImage?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<ProductImage?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<ProductImage?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> ProductExistsAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> VariantBelongsToProductAsync(Guid variantId, Guid productId, CancellationToken cancellationToken);
    Task AddAsync(ProductImage image, CancellationToken cancellationToken);
    void Remove(ProductImage image);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public interface IVariantSpecificationRepository
{
    Task<CatalogPageResult<VariantSpecification>> ListAsync(PagedQuery query, Guid? variantId, CancellationToken cancellationToken, bool admin = false);
    Task<VariantSpecification?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<VariantSpecification?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<VariantSpecification?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> VariantExistsAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> NameExistsAsync(Guid variantId, string name, Guid? exceptId, CancellationToken cancellationToken);
    Task AddAsync(VariantSpecification specification, CancellationToken cancellationToken);
    void Remove(VariantSpecification specification);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
