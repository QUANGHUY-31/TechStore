using TechStoreWebApi.DTOs.Address;

namespace TechStoreWebApi.Services.Interfaces;

public interface IAddressService
{
    Task<IReadOnlyList<AddressResponse>> ListAsync(CancellationToken cancellationToken);
    Task<AddressResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<AddressResponse> CreateAsync(
        AddressRequest request, CancellationToken cancellationToken);
    Task<AddressResponse?> UpdateAsync(
        Guid id, AddressRequest request, CancellationToken cancellationToken);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
