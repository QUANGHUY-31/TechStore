using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Models.Entities.Catalog;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Services.Implementations;

public sealed class CategoryService(ICategoryRepository repository)
    : CatalogServiceBase, ICategoryService
{
    public async Task<PagedResult<CategoryResponse>> ListAsync(
        PagedQuery query, Guid? parentId, CancellationToken cancellationToken)
    {
        var result = await repository.ListAsync(query, parentId, cancellationToken);
        return Page(new CatalogPageResult<CategoryResponse>(
            result.Items.Select(ToResponse).ToArray(), result.TotalItems), query);
    }

    public async Task<CategoryResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var category = await repository.GetActiveByIdAsync(id, cancellationToken);
        return category is null ? null : ToResponse(category);
    }

    public async Task<CategoryResponse> CreateAsync(
        CreateCategoryRequest request, CancellationToken cancellationToken)
    {
        var name = RequiredTrimmed(request.Name, nameof(request.Name));
        var slug = await CreateUniqueSlugAsync(
            name, 180,
            async (candidate, ct) => await repository.SlugExistsAsync(candidate, null, ct),
            cancellationToken);
        await ValidateParentAsync(request.ParentId, null, cancellationToken);
        var now = DateTime.UtcNow;
        var category = new Category
        {
            Id = Guid.NewGuid(),
            Name = name,
            Slug = slug,
            ParentId = request.ParentId,
            Status = Active,
            CreatedAt = now,
            UpdatedAt = now
        };
        await repository.AddAsync(category, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return ToResponse(category);
    }

    public async Task<CategoryResponse?> UpdateAsync(
        Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken)
    {
        var category = await repository.GetTrackedByIdAsync(id, cancellationToken);
        if (category is null)
        {
            return null;
        }

        var name = RequiredTrimmed(request.Name, nameof(request.Name));
        var slug = await CreateUniqueSlugAsync(
            name, 180,
            async (candidate, ct) => await repository.SlugExistsAsync(candidate, id, ct),
            cancellationToken);
        await ValidateParentAsync(request.ParentId, id, cancellationToken);
        category.Name = name;
        category.Slug = slug;
        category.ParentId = request.ParentId;
        category.Status = NormalizeStatus(request.Status);
        category.UpdatedAt = DateTime.UtcNow;
        await repository.SaveChangesAsync(cancellationToken);
        return ToResponse(category);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var category = await repository.GetTrackedByIdAsync(id, cancellationToken);
        if (category is null)
        {
            return false;
        }

        category.Status = Inactive;
        category.UpdatedAt = DateTime.UtcNow;
        await repository.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task ValidateParentAsync(
        Guid? parentId, Guid? categoryId, CancellationToken cancellationToken)
    {
        if (!parentId.HasValue)
        {
            return;
        }
        if (parentId == categoryId)
        {
            throw new ArgumentException("Danh mục không thể là cha của chính nó.", nameof(parentId));
        }
        if (!await repository.IsActiveParentAsync(parentId.Value, cancellationToken))
        {
            throw new ArgumentException("Không tìm thấy danh mục cha đang hoạt động.", nameof(parentId));
        }

        var visited = new HashSet<Guid>();
        Guid? currentId = parentId;
        while (currentId.HasValue)
        {
            if (currentId == categoryId)
            {
                throw new ArgumentException("Không thể tạo vòng lặp trong cây danh mục.", nameof(parentId));
            }
            if (!visited.Add(currentId.Value))
            {
                throw new CatalogConflictException("Cây danh mục hiện có vòng lặp.");
            }
            currentId = await repository.GetParentIdAsync(currentId.Value, cancellationToken);
        }
    }
}
