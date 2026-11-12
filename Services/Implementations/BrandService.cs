using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Models.Entities.Catalog;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Services.Implementations;

public sealed class BrandService(IBrandRepository repository)
    : CatalogServiceBase, IBrandService
{
    public async Task<PagedResult<BrandResponse>> ListAsync(
        PagedQuery query, CancellationToken cancellationToken)
    {
        var result = await repository.ListAsync(query, cancellationToken);
        return Page(new CatalogPageResult<BrandResponse>(
            result.Items.Select(ToResponse).ToArray(), result.TotalItems), query);
    }

    public async Task<BrandResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var brand = await repository.GetActiveByIdAsync(id, cancellationToken);
        return brand is null ? null : ToResponse(brand);
    }

    public async Task<BrandResponse> CreateAsync(
        CreateBrandRequest request, CancellationToken cancellationToken)
    {
        var name = RequiredTrimmed(request.Name, nameof(request.Name));
        var slug = await CreateUniqueSlugAsync(
            name, 180, repository.SlugExistsAsync, cancellationToken);
        if (await repository.NameOrSlugExistsAsync(name, slug, null, cancellationToken))
        {
            throw new CatalogConflictException("Tên thương hiệu đã được sử dụng.");
        }

        var now = DateTime.UtcNow;
        var brand = new Brand
        {
            Id = Guid.NewGuid(),
            Name = name,
            Slug = slug,
            LogoUrl = ValidateImageUrl(request.LogoUrl, nameof(request.LogoUrl), allowNull: true),
            Status = Active,
            CreatedAt = now,
            UpdatedAt = now
        };
        await repository.AddAsync(brand, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return ToResponse(brand);
    }

    public async Task<BrandResponse?> UpdateAsync(
        Guid id, UpdateBrandRequest request, CancellationToken cancellationToken)
    {
        var brand = await repository.GetTrackedByIdAsync(id, cancellationToken);
        if (brand is null)
        {
            return null;
        }

        var name = RequiredTrimmed(request.Name, nameof(request.Name));
        var slug = await CreateUniqueSlugAsync(
            name, 180,
            async (candidate, ct) => await repository.SlugExistsAsync(candidate, ct) &&
                candidate != brand.Slug,
            cancellationToken);
        if (await repository.NameOrSlugExistsAsync(name, slug, id, cancellationToken))
        {
            throw new CatalogConflictException("Tên thương hiệu đã được sử dụng.");
        }

        brand.Name = name;
        brand.Slug = slug;
        brand.LogoUrl = ValidateImageUrl(request.LogoUrl, nameof(request.LogoUrl), allowNull: true);
        brand.Status = NormalizeStatus(request.Status);
        brand.UpdatedAt = DateTime.UtcNow;
        await repository.SaveChangesAsync(cancellationToken);
        return ToResponse(brand);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var brand = await repository.GetTrackedByIdAsync(id, cancellationToken);
        if (brand is null)
        {
            return false;
        }
        brand.Status = Inactive;
        brand.UpdatedAt = DateTime.UtcNow;
        await repository.SaveChangesAsync(cancellationToken);
        return true;
    }
}
