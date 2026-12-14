using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Data;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Supplier;
using TechStoreWebApi.Models.Entities.Supplier;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;

namespace TechStoreWebApi.Repositories.Implementations;

public sealed class SupplierRepository(AppDbContext dbContext) : ISupplierRepository
{
    public async Task<(IReadOnlyList<Supplier> Items, int TotalCount)> ListAsync(
        PagedQuery query, SupplierQueryFilter filter, CancellationToken cancellationToken)
    {
        var suppliers = dbContext.Suppliers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            suppliers = suppliers.Where(supplier => supplier.Status == filter.Status);
        }

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var search = query.SearchTerm.Trim();
            suppliers = suppliers.Where(supplier => supplier.Name.Contains(search) ||
                (supplier.Phone != null && supplier.Phone.Contains(search)) ||
                (supplier.Email != null && supplier.Email.Contains(search)));
        }

        var totalCount = await suppliers.CountAsync(cancellationToken);
        var sorted = (query.SortBy?.ToLowerInvariant(), query.IsDescending) switch
        {
            ("createdat", false) => suppliers.OrderBy(supplier => supplier.CreatedAt),
            ("createdat", true) => suppliers.OrderByDescending(supplier => supplier.CreatedAt),
            ("updatedat", false) => suppliers.OrderBy(supplier => supplier.UpdatedAt),
            ("updatedat", true) => suppliers.OrderByDescending(supplier => supplier.UpdatedAt),
            (_, true) => suppliers.OrderByDescending(supplier => supplier.Name),
            _ => suppliers.OrderBy(supplier => supplier.Name)
        };
        var items = await sorted.ThenBy(supplier => supplier.Id)
            .Skip((int)Math.Min((long)(query.PageNumber - 1) * query.PageSize, int.MaxValue))
            .Take(query.PageSize).ToListAsync(cancellationToken);
        return (items, totalCount);
    }

    public Task<Supplier?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Suppliers.AsNoTracking().FirstOrDefaultAsync(supplier => supplier.Id == id, cancellationToken);

    public Task<Supplier?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Suppliers.FirstOrDefaultAsync(supplier => supplier.Id == id, cancellationToken);

    public Task AddAsync(Supplier supplier, CancellationToken cancellationToken) =>
        dbContext.Suppliers.AddAsync(supplier, cancellationToken).AsTask();

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new SupplierConflictException("Nhà cung cấp vừa thay đổi. Vui lòng tải lại và thử lại.");
        }
    }
}
