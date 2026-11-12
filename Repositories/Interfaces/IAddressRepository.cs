using TechStoreWebApi.Models.Entities.Identity;

namespace TechStoreWebApi.Repositories.Interfaces;

public interface IAddressRepository
{
    Task<IReadOnlyList<Address>> ListByUserAsync(Guid userId, CancellationToken cancellationToken);
    Task<Address?> GetByIdForUserAsync(
        Guid id, Guid userId, CancellationToken cancellationToken);
    Task<Address?> GetTrackedByIdForUserAsync(
        Guid id, Guid userId, CancellationToken cancellationToken);
    Task ClearDefaultForUserAsync(
        Guid userId, Guid? exceptAddressId, CancellationToken cancellationToken);
    Task AddAsync(Address address, CancellationToken cancellationToken);
    void Remove(Address address);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
