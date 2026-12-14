using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Return;
using TechStoreWebApi.Models.Entities.Inventory;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Entities.Return;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Repositories.Interfaces;

public sealed record ReturnPageResult(
    IReadOnlyList<Return> Items,
    int TotalCount);

public interface IReturnRepository
{
    Task<TResult> ExecuteInSerializableTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken);

    Task<Order?> GetOrderForRequestAsync(
        Guid orderId, Guid customerId, CancellationToken cancellationToken);

    Task<bool> HasOpenReturnForOrderAsync(
        Guid orderId, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, int>> GetCompletedReturnQuantitiesAsync(
        Guid orderId, CancellationToken cancellationToken);

    Task<ReturnPageResult> ListForCustomerAsync(
        Guid customerId, PagedQuery query, ReturnStatus? status,
        CancellationToken cancellationToken);

    Task<ReturnPageResult> ListAllAsync(
        PagedQuery query, ReturnQueryFilter filter,
        CancellationToken cancellationToken);

    Task<Return?> GetByIdForReadAsync(Guid id, CancellationToken cancellationToken);

    Task<Return?> GetByIdForCustomerReadAsync(
        Guid id, Guid customerId, CancellationToken cancellationToken);

    Task<Return?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<Return?> GetByIdForResponseAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(Return returnRequest, CancellationToken cancellationToken);

    Task<IReadOnlyList<Inventory>> GetTrackedInventoriesAsync(
        IReadOnlyCollection<Guid> variantIds, CancellationToken cancellationToken);

    Task AddInventoryTransactionsAsync(
        IEnumerable<InventoryTransaction> transactions,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
