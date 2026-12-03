using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;

namespace TechStoreWebApi.Services.Interfaces;

public interface IBrandService
{
    Task<PagedResult<BrandResponse>> ListAsync(PagedQuery query, CancellationToken cancellationToken);
    Task<BrandResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<BrandResponse> CreateAsync(CreateBrandRequest request, CancellationToken cancellationToken);
    Task<BrandResponse?> UpdateAsync(Guid id, UpdateBrandRequest request, CancellationToken cancellationToken);
    Task<BrandLogoUploadResponse> UploadLogoAsync(UploadBrandLogoRequest request, CancellationToken cancellationToken);
    Task<BrandResponse?> UploadLogoAsync(Guid id, UploadBrandLogoRequest request, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
