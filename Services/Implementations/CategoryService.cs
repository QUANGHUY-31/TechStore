using TechStoreWebApi.Helpers;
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
        PagedQuery query, Guid? parentId, CancellationToken cancellationToken, bool admin = false)
    {
        var result = await repository.ListAsync(query, parentId, cancellationToken, admin);
        return Page(new CatalogPageResult<CategoryResponse>(
            result.Items.Select(ToResponse).ToArray(), result.TotalItems), query);
    }

    public async Task<CategoryResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken, bool admin = false)
    {
        var category = admin
            ? (await repository.GetAllAsync(cancellationToken)).FirstOrDefault(c => c.Id == id)
            : await repository.GetActiveByIdAsync(id, cancellationToken);
        return category is null ? null : ToResponse(category);
    }

    public async Task<IReadOnlyList<CategoryTreeNode>> GetTreeAsync(CancellationToken cancellationToken, bool admin = false)
    {
        var hierarchy = new CategoryHierarchy(
            await repository.GetAllAsync(cancellationToken));
        var visible = hierarchy.VisibleIds();
        var categories = hierarchy.Categories;
        // Validate stored structure before building a nested response. Corruption must not
        // silently hide nodes from administrators or recurse forever.
        hierarchy.Validate();
        var selected = categories.Where(c => admin || visible.Contains(c.Id))
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ThenBy(c => c.Id).ToArray();
        var children = selected.Where(c => c.ParentId.HasValue).ToLookup(c => c.ParentId!.Value);
        CategoryTreeNode Build(Category c) => new(c.Id, c.Name, c.Slug, c.ParentId, c.Status,
            c.SortOrder, visible.Contains(c.Id), children[c.Id].Select(Build).ToArray());
        return selected.Where(c => c.ParentId == null).Select(Build).ToArray();
    }

    public async Task<IReadOnlyList<CategoryBreadcrumbItem>?> GetBreadcrumbAsync(
        Guid id, CancellationToken cancellationToken, bool admin = false)
    {
        var hierarchy = new CategoryHierarchy(
            await repository.GetAllAsync(cancellationToken));
        if (!admin && !hierarchy.VisibleIds().Contains(id)) return null;
        return hierarchy.Breadcrumb(id)?.Select(c => new CategoryBreadcrumbItem(c.Id, c.Name, c.Slug)).ToArray();
    }

    public Task<CategoryResponse> CreateAsync(
        CreateCategoryRequest request, CancellationToken cancellationToken) =>
        repository.ExecuteHierarchyMutationAsync<CategoryResponse>(async ct =>
        {
            if (request.SortOrder < 0) throw new ArgumentException("SortOrder phải lớn hơn hoặc bằng 0.", nameof(request.SortOrder));
            var name = RequiredTrimmed(request.Name, nameof(request.Name));
            var slug = await CreateUniqueSlugAsync(
                name, 180,
                async (candidate, ct) => await repository.SlugExistsAsync(candidate, null, ct),
                ct);
            await ValidateParentAsync(request.ParentId, null, ct);
            var now = DateTime.UtcNow;
            var category = new Category
            {
                Id = Guid.NewGuid(),
                Name = name,
                Slug = slug,
                ParentId = request.ParentId,
                SortOrder = request.SortOrder,
                Status = Active,
                CreatedAt = now,
                UpdatedAt = now
            };
            await repository.AddAsync(category, ct);
            await repository.SaveChangesAsync(ct);
            return ToResponse(category);
        }, cancellationToken);

    public Task<CategoryResponse?> UpdateAsync(
        Guid id, UpdateCategoryRequest request, CancellationToken cancellationToken) =>
        repository.ExecuteHierarchyMutationAsync<CategoryResponse?>(async ct =>
        {
            var category = await repository.GetTrackedByIdAsync(id, ct);
            if (category is null)
            {
                return null;
            }

            if (request.SortOrder < 0) throw new ArgumentException("SortOrder phải lớn hơn hoặc bằng 0.", nameof(request.SortOrder));
            var name = RequiredTrimmed(request.Name, nameof(request.Name));
            var slug = await CreateUniqueSlugAsync(
                name, 180,
                async (candidate, ct) => await repository.SlugExistsAsync(candidate, id, ct),
                ct);
            await ValidateParentAsync(request.ParentId, id, ct);
            category.Name = name;
            category.Slug = slug;
            category.ParentId = request.ParentId;
            category.SortOrder = request.SortOrder;
            category.Status = NormalizeStatus(request.Status);
            category.UpdatedAt = DateTime.UtcNow;
            await repository.SaveChangesAsync(ct);
            return ToResponse(category);
        }, cancellationToken);

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken) =>
        repository.ExecuteHierarchyMutationAsync<bool>(async ct =>
        {
            var category = await repository.GetTrackedByIdAsync(id, ct);
            if (category is null)
            {
                return false;
            }

            category.Status = Inactive;
            category.UpdatedAt = DateTime.UtcNow;
            await repository.SaveChangesAsync(ct);
            return true;
        }, cancellationToken);

    private async Task ValidateParentAsync(
        Guid? parentId, Guid? categoryId, CancellationToken cancellationToken)
    {
        var categories = (await repository.GetAllAsync(cancellationToken)).ToList();
        if (parentId.HasValue && !categories.Any(c => c.Id == parentId.Value))
            throw new ArgumentException("Không tìm thấy danh mục cha.", nameof(parentId));
        if (parentId.HasValue && parentId == categoryId)
            throw new ArgumentException("Danh mục không thể là cha của chính nó.", nameof(parentId));

        var category = categoryId.HasValue ? categories.Single(c => c.Id == categoryId.Value) : new Category();
        category.ParentId = parentId;
        if (!categoryId.HasValue) categories.Add(category);
        new CategoryHierarchy(categories).Validate();
    }
}
