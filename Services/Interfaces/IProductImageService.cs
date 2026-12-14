using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;

namespace TechStoreWebApi.Services.Interfaces;

public interface IProductImageService
{
    Task<PagedResult<ProductImageResponse>> ListAsync(PagedQuery query, Guid? productId, Guid? variantId, CancellationToken cancellationToken, bool admin = false);
    Task<ProductImageResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken, bool admin = false);
    Task<ProductImageResponse> CreateAsync(CreateProductImageRequest request, CancellationToken cancellationToken);
    Task<ProductImageResponse> UploadAndCreateAsync(
        UploadProductImageRequest request, CancellationToken cancellationToken);
    Task<ProductImageResponse?> UpdateAsync(Guid id, UpdateProductImageRequest request, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
