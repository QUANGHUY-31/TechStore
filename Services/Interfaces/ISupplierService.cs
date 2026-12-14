using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Supplier;

namespace TechStoreWebApi.Services.Interfaces;

public interface ISupplierService
{
    Task<PagedResult<SupplierResponse>> ListAsync(
        PagedQuery query, SupplierQueryFilter filter, CancellationToken cancellationToken);
    Task<SupplierResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<SupplierResponse> CreateAsync(CreateSupplierRequest request, CancellationToken cancellationToken);
    Task<SupplierResponse> UpdateAsync(Guid id, UpdateSupplierRequest request, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
