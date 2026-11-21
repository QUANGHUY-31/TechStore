using TechStoreWebApi.DTOs.Inventory;
using TechStoreWebApi.Models.Entities.Inventory;

namespace TechStoreWebApi.Repositories.Interfaces;

public interface IInventoryRepository
{
    Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken);

    Task<(IReadOnlyList<Inventory> Items, int TotalCount)> ListAsync(
        InventoryQueryFilter filter,
        bool lowStockOnly,
        CancellationToken cancellationToken);

    Task<Inventory?> GetByVariantIdAsync(
        Guid variantId,
        CancellationToken cancellationToken);

    Task<Inventory?> GetTrackedByVariantIdAsync(
        Guid variantId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Inventory>> GetByVariantIdsAsync(
        IReadOnlyCollection<Guid> variantIds,
        CancellationToken cancellationToken);

    Task<(IReadOnlyList<InventoryTransaction> Items, int TotalCount)> ListTransactionsAsync(
        InventoryTransactionQueryFilter filter,
        CancellationToken cancellationToken);

    Task<(IReadOnlyList<InventoryReservation> Items, int TotalCount)> ListReservationsAsync(
        InventoryReservationQueryFilter filter,
        CancellationToken cancellationToken);

    Task AddTransactionAsync(
        InventoryTransaction transaction,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
