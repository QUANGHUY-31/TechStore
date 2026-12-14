using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;

namespace TechStoreWebApi.Services.Interfaces;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryTreeNode>> GetTreeAsync(CancellationToken cancellationToken, bool admin = false);
    Task<IReadOnlyList<CategoryBreadcrumbItem>?> GetBreadcrumbAsync(Guid id, CancellationToken cancellationToken, bool admin = false);
    Task<PagedResult<CategoryResponse>> ListAsync(PagedQuery query, Guid? parentId, CancellationToken cancellationToken, bool admin = false);
    Task<CategoryResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken, bool admin = false);
    Task<CategoryResponse> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken);
    Task<CategoryResponse?> UpdateAsync(Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
