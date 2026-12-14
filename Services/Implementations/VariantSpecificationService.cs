using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Models.Entities.Catalog;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Services.Implementations;

public sealed class VariantSpecificationService(IVariantSpecificationRepository repository)
    : CatalogServiceBase, IVariantSpecificationService
{
    public async Task<PagedResult<VariantSpecificationResponse>> ListAsync(
        PagedQuery query, Guid? variantId, CancellationToken cancellationToken, bool admin = false)
    {
        var result = await repository.ListAsync(query, variantId, cancellationToken, admin);
        return Page(new CatalogPageResult<VariantSpecificationResponse>(
            result.Items.Select(ToResponse).ToArray(), result.TotalItems), query);
    }

    public async Task<VariantSpecificationResponse?> GetByIdAsync(
        Guid id, CancellationToken cancellationToken, bool admin = false)
    {
        var specification = admin ? await repository.GetByIdAsync(id, cancellationToken)
            : await repository.GetActiveByIdAsync(id, cancellationToken);
        return specification is null ? null : ToResponse(specification);
    }

    public async Task<VariantSpecificationResponse> CreateAsync(
        CreateVariantSpecificationRequest request, CancellationToken cancellationToken)
    {
        if (!await repository.VariantExistsAsync(request.VariantId, cancellationToken))
        {
            throw new ArgumentException("Không tìm thấy biến thể.", nameof(request.VariantId));
        }
        var name = RequiredTrimmed(request.SpecName, nameof(request.SpecName));
        if (await repository.NameExistsAsync(request.VariantId, name, null, cancellationToken))
        {
            throw new CatalogConflictException("Tên thông số đã tồn tại trên biến thể này.");
        }
        var specification = new VariantSpecification
        {
            Id = Guid.NewGuid(),
            VariantId = request.VariantId,
            SpecName = name,
            SpecValue = RequiredTrimmed(request.SpecValue, nameof(request.SpecValue)),
            Unit = OptionalTrimmed(request.Unit)
        };
        await repository.AddAsync(specification, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return ToResponse(specification);
    }

    public async Task<VariantSpecificationResponse?> UpdateAsync(
        Guid id, UpdateVariantSpecificationRequest request, CancellationToken cancellationToken)
    {
        var specification = await repository.GetTrackedByIdAsync(id, cancellationToken);
        if (specification is null)
        {
            return null;
        }
        var name = RequiredTrimmed(request.SpecName, nameof(request.SpecName));
        if (await repository.NameExistsAsync(specification.VariantId, name, id, cancellationToken))
        {
            throw new CatalogConflictException("Tên thông số đã tồn tại trên biến thể này.");
        }
        specification.SpecName = name;
        specification.SpecValue = RequiredTrimmed(request.SpecValue, nameof(request.SpecValue));
        specification.Unit = OptionalTrimmed(request.Unit);
        await repository.SaveChangesAsync(cancellationToken);
        return ToResponse(specification);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var specification = await repository.GetTrackedByIdAsync(id, cancellationToken);
        if (specification is null)
        {
            return false;
        }
        repository.Remove(specification);
        await repository.SaveChangesAsync(cancellationToken);
        return true;
    }
}
