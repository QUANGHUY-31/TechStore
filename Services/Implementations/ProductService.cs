using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Models.Entities.Catalog;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Services.Implementations;

public sealed class ProductService(IProductRepository repository)
    : CatalogServiceBase, IProductService
{
    public async Task<PagedResult<ProductResponse>> ListAsync(
        PagedQuery query, Guid? categoryId, Guid? brandId, string? status, CancellationToken cancellationToken, bool includeDescendants = false, bool admin = false)
    {
        var result = await repository.ListAsync(query, categoryId, brandId, status, cancellationToken, includeDescendants, admin);
        return Page(new CatalogPageResult<ProductResponse>(
            result.Items.Select(ToResponse).ToArray(), result.TotalItems), query);
    }

    public async Task<ProductResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken, bool admin = false)
    {
        var product = admin ? await repository.GetByIdAsync(id, cancellationToken)
            : await repository.GetActiveByIdAsync(id, cancellationToken);
        return product is null ? null : ToResponse(product);
    }

    public async Task<ProductResponse> CreateAsync(
        CreateProductRequest request, CancellationToken cancellationToken)
    {
        await ValidateReferencesAsync(request.CategoryId, request.BrandId, cancellationToken);
        var name = RequiredTrimmed(request.Name, nameof(request.Name));
        var slug = await CreateUniqueSlugAsync(
            name, 280,
            async (candidate, ct) => await repository.SlugExistsAsync(candidate, null, ct),
            cancellationToken);
        var now = DateTime.UtcNow;
        var product = new Product
        {
            Id = Guid.NewGuid(),
            CategoryId = request.CategoryId,
            BrandId = request.BrandId,
            Name = name,
            Slug = slug,
            Description = OptionalTrimmed(request.Description),
            WarrantyMonths = request.WarrantyMonths,
            Status = Active,
            CreatedAt = now,
            UpdatedAt = now
        };
        await repository.AddAsync(product, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return ToResponse(product);
    }

    public async Task<ProductResponse?> UpdateAsync(
        Guid id, UpdateProductRequest request, CancellationToken cancellationToken)
    {
        var product = await repository.GetTrackedByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return null;
        }
        await ValidateReferencesAsync(request.CategoryId, request.BrandId, cancellationToken);
        var name = RequiredTrimmed(request.Name, nameof(request.Name));
        var slug = await CreateUniqueSlugAsync(
            name, 280,
            async (candidate, ct) => await repository.SlugExistsAsync(candidate, id, ct),
            cancellationToken);
        product.CategoryId = request.CategoryId;
        product.BrandId = request.BrandId;
        product.Name = name;
        product.Slug = slug;
        product.Description = OptionalTrimmed(request.Description);
        product.WarrantyMonths = request.WarrantyMonths;
        product.Status = NormalizeStatus(request.Status);
        product.UpdatedAt = DateTime.UtcNow;
        await repository.SaveChangesAsync(cancellationToken);
        return ToResponse(product);
    }

    public async Task<ProductResponse?> UpdateStatusAsync(
        Guid id, string status, CancellationToken cancellationToken)
    {
        var product = await repository.GetTrackedByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return null;
        }
        product.Status = NormalizeStatus(status);
        product.UpdatedAt = DateTime.UtcNow;
        await repository.SaveChangesAsync(cancellationToken);
        return ToResponse(product);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var product = await repository.GetTrackedByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return false;
        }
        product.Status = Inactive;
        product.UpdatedAt = DateTime.UtcNow;
        await repository.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task ValidateReferencesAsync(
        Guid categoryId, Guid brandId, CancellationToken cancellationToken)
    {
        if (!await repository.CategoryExistsAsync(categoryId, cancellationToken))
        {
            throw new ArgumentException("Không tìm thấy danh mục.", nameof(categoryId));
        }
        if (!await repository.BrandExistsAsync(brandId, cancellationToken))
        {
            throw new ArgumentException("Không tìm thấy thương hiệu.", nameof(brandId));
        }
    }
}
