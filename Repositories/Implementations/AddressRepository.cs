using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Data;
using TechStoreWebApi.Models.Entities.Identity;
using TechStoreWebApi.Repositories.Interfaces;

namespace TechStoreWebApi.Repositories.Implementations;

public sealed class AddressRepository(AppDbContext dbContext) : IAddressRepository
{
    public async Task<IReadOnlyList<Address>> ListByUserAsync(
        Guid userId, CancellationToken cancellationToken) =>
        await dbContext.Addresses.AsNoTracking()
            .Where(address => address.UserId == userId)
            .OrderByDescending(address => address.IsDefault)
            .ThenBy(address => address.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<Address?> GetByIdForUserAsync(
        Guid id, Guid userId, CancellationToken cancellationToken) =>
        dbContext.Addresses.AsNoTracking()
            .FirstOrDefaultAsync(address => address.Id == id && address.UserId == userId,
                cancellationToken);

    public Task<Address?> GetTrackedByIdForUserAsync(
        Guid id, Guid userId, CancellationToken cancellationToken) =>
        dbContext.Addresses.FirstOrDefaultAsync(
            address => address.Id == id && address.UserId == userId,
            cancellationToken);

    public async Task ClearDefaultForUserAsync(
        Guid userId, Guid? exceptAddressId, CancellationToken cancellationToken)
    {
        var defaults = await dbContext.Addresses
            .Where(address => address.UserId == userId && address.IsDefault &&
                (!exceptAddressId.HasValue || address.Id != exceptAddressId.Value))
            .ToListAsync(cancellationToken);
        foreach (var address in defaults)
        {
            address.IsDefault = false;
        }
    }

    public Task AddAsync(Address address, CancellationToken cancellationToken) =>
        dbContext.Addresses.AddAsync(address, cancellationToken).AsTask();

    public void Remove(Address address) => dbContext.Addresses.Remove(address);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
