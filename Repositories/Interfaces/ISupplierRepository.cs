using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Supplier;
using TechStoreWebApi.Models.Entities.Supplier;

namespace TechStoreWebApi.Repositories.Interfaces;

public interface ISupplierRepository
{
    Task<(IReadOnlyList<Supplier> Items, int TotalCount)> ListAsync(
        PagedQuery query, SupplierQueryFilter filter, CancellationToken cancellationToken);
    Task<Supplier?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Supplier?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken);
    Task AddAsync(Supplier supplier, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
