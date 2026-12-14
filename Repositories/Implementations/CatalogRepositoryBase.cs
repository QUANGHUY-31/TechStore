using TechStoreWebApi.Helpers;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Data;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;

namespace TechStoreWebApi.Repositories.Implementations;

public abstract class CatalogRepositoryBase(AppDbContext dbContext)
{
    protected AppDbContext DbContext { get; } = dbContext;

    private protected async Task<CategoryHierarchy> LoadHierarchyAsync(CancellationToken ct) =>
        new(await DbContext.Categories.AsNoTracking().ToListAsync(ct));

    protected async Task<IQueryable<TechStoreWebApi.Models.Entities.Catalog.Product>> PublicProductsAsync(CancellationToken ct)
    {
        var visible = (await LoadHierarchyAsync(ct)).VisibleIds().ToArray();
        return DbContext.Products.Where(p => p.Status == "ACTIVE" && p.Brand.Status == "ACTIVE" && visible.Contains(p.CategoryId));
    }

    protected async Task SaveChangesCoreAsync(CancellationToken cancellationToken)
    {
        try
        {
            await DbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.GetBaseException() is SqlException { Number: 2601 or 2627 })
        {
            throw new CatalogConflictException(
                "GiÃ¡ trá»‹ cáº§n duy nháº¥t Ä‘Ã£ Ä‘Æ°á»£c má»™t yÃªu cáº§u khÃ¡c sá»­ dá»¥ng.");
        }
    }

    protected static CatalogPageResult<TEntity> CreatePage<TEntity>(
        IReadOnlyList<TEntity> items, int totalItems) => new(items, totalItems);
}
