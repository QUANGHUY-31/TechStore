using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Data;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;

namespace TechStoreWebApi.Repositories.Implementations;

public abstract class CatalogRepositoryBase(AppDbContext dbContext)
{
    protected AppDbContext DbContext { get; } = dbContext;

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
                "Giá trị cần duy nhất đã được một yêu cầu khác sử dụng.");
        }
    }

    protected static CatalogPageResult<TEntity> CreatePage<TEntity>(
        IReadOnlyList<TEntity> items, int totalItems) => new(items, totalItems);
}
