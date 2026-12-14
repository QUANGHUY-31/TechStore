using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;

namespace TechStoreWebApi.Services.Interfaces;

public interface IProductService
{
    Task<PagedResult<ProductResponse>> ListAsync(PagedQuery query, Guid? categoryId, Guid? brandId, string? status, CancellationToken cancellationToken, bool includeDescendants = false, bool admin = false);
    Task<ProductResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken, bool admin = false);
    Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken);
    Task<ProductResponse?> UpdateAsync(Guid id, UpdateProductRequest request, CancellationToken cancellationToken);
    Task<ProductResponse?> UpdateStatusAsync(Guid id, string status, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
