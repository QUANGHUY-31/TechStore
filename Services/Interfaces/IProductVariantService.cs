using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;

namespace TechStoreWebApi.Services.Interfaces;

public interface IProductVariantService
{
    Task<PagedResult<ProductVariantResponse>> ListAsync(PagedQuery query, Guid? productId, string? status, CancellationToken cancellationToken, bool admin = false);
    Task<ProductVariantResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken, bool admin = false);
    Task<ProductVariantResponse> CreateAsync(CreateProductVariantRequest request, CancellationToken cancellationToken);
    Task<ProductVariantResponse?> UpdateAsync(Guid id, UpdateProductVariantRequest request, CancellationToken cancellationToken);
    Task<ProductVariantResponse?> UpdateStatusAsync(Guid id, string status, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
