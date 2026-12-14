using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;

namespace TechStoreWebApi.Services.Interfaces;

public interface IVariantSpecificationService
{
    Task<PagedResult<VariantSpecificationResponse>> ListAsync(PagedQuery query, Guid? variantId, CancellationToken cancellationToken, bool admin = false);
    Task<VariantSpecificationResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken, bool admin = false);
    Task<VariantSpecificationResponse> CreateAsync(CreateVariantSpecificationRequest request, CancellationToken cancellationToken);
    Task<VariantSpecificationResponse?> UpdateAsync(Guid id, UpdateVariantSpecificationRequest request, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
