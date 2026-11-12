using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;

namespace TechStoreWebApi.Services.Interfaces;

public interface ICategoryService
{
    Task<PagedResult<CategoryResponse>> ListAsync(PagedQuery query, Guid? parentId, CancellationToken cancellationToken);
    Task<CategoryResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<CategoryResponse> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken);
    Task<CategoryResponse?> UpdateAsync(Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
