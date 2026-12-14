using TechStoreWebApi.Models.Entities.Catalog;
using TechStoreWebApi.Models.Exceptions;

namespace TechStoreWebApi.Helpers;

// Snapshot of the category graph, shared by reads and mutation validation.
internal sealed class CategoryHierarchy(IReadOnlyList<Category> categories)
{
    public IReadOnlyList<Category> Categories { get; } = categories;

    public HashSet<Guid> VisibleIds() => Traverse(null, true);

    public HashSet<Guid> DescendantIds(Guid id) => Traverse(id, false);

    private HashSet<Guid> Traverse(Guid? root, bool visibleOnly)
    {
        var children = Categories.Where(c => c.ParentId.HasValue).ToLookup(c => c.ParentId!.Value);
        var pending = new Stack<Category>(root.HasValue
            ? Categories.Where(c => c.Id == root.Value)
            : Categories.Where(c => c.ParentId == null));
        var result = new HashSet<Guid>();
        while (pending.TryPop(out var category))
        {
            if (visibleOnly && category.Status != "ACTIVE") continue;
            if (!result.Add(category.Id)) continue;
            foreach (var child in children[category.Id]) pending.Push(child);
        }
        return result;
    }

    // Sixteen levels fit the default JSON serializer depth; storefront menus normally use 2-3.
    public void Validate()
    {
        var children = Categories.Where(c => c.ParentId.HasValue).ToLookup(c => c.ParentId!.Value);
        var pending = new Queue<(Category Category, int Depth)>(Categories.Where(c => c.ParentId == null).Select(c => (c, 1)));
        var visited = new HashSet<Guid>();
        while (pending.TryDequeue(out var item))
        {
            if (!visited.Add(item.Category.Id)) throw new CatalogConflictException("Cây danh mục có vòng lặp.");
            if (item.Depth > 16) throw new CatalogConflictException("Cây danh mục chỉ hỗ trợ tối đa 16 cấp.");
            foreach (var child in children[item.Category.Id]) pending.Enqueue((child, item.Depth + 1));
        }
        if (visited.Count != Categories.Count)
            throw new CatalogConflictException("Cây danh mục có vòng lặp hoặc thiếu danh mục cha.");
    }

    public IReadOnlyList<Category>? Breadcrumb(Guid id)
    {
        var byId = Categories.ToDictionary(c => c.Id);
        if (!byId.ContainsKey(id)) return null;
        var result = new List<Category>();
        var visited = new HashSet<Guid>();
        Guid? current = id;
        while (current.HasValue)
        {
            if (!visited.Add(current.Value) || !byId.TryGetValue(current.Value, out var category))
                throw new CatalogConflictException("Cây danh mục có vòng lặp hoặc thiếu danh mục cha.");
            result.Add(category);
            current = category.ParentId;
        }
        result.Reverse();
        return result;
    }
}
