using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;

namespace TechStoreWebApi.Services.Interfaces;

public interface IProductVariantService
{
    Task<PagedResult<ProductVariantResponse>> ListAsync(PagedQuery query, Guid? productId, CancellationToken cancellationToken);
    Task<ProductVariantResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<ProductVariantResponse> CreateAsync(CreateProductVariantRequest request, CancellationToken cancellationToken);
    Task<ProductVariantResponse?> UpdateAsync(Guid id, UpdateProductVariantRequest request, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
