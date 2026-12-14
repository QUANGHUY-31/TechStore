using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Models.Entities.Cart;
using TechStoreWebApi.Models.Entities.Identity;
using TechStoreWebApi.Models.Entities.Inventory;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Repositories.Interfaces;

public sealed record OrderPageResult(
    IReadOnlyList<Order> Items,
    int TotalCount);

public interface IOrderRepository
{
    Task<TResult> ExecuteInSerializableTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken);

    Task<Cart?> GetActiveCartForCheckoutAsync(
        Guid userId, CancellationToken cancellationToken);
    Task<Address?> GetAddressForUserAsync(
        Guid addressId, Guid userId, CancellationToken cancellationToken);
    Task<OrderPageResult> ListForCustomerAsync(
        Guid customerId, PagedQuery query, OrderStatus? status, CancellationToken cancellationToken);
    Task<OrderPageResult> ListAllAsync(
        PagedQuery query, OrderStatus? status, CancellationToken cancellationToken);
    Task<Order?> GetByIdForReadAsync(Guid id, CancellationToken cancellationToken);
    Task<Order?> GetByIdForCustomerReadAsync(
        Guid id, Guid customerId, CancellationToken cancellationToken);
    Task<Order?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> HasOpenReturnForOrderAsync(Guid orderId, CancellationToken cancellationToken);
    Task<List<Order>> GetExpiredPendingOrdersTrackedAsync(
        DateTime utcNow, CancellationToken cancellationToken);
    Task AddAsync(Order order, CancellationToken cancellationToken);
    Task AddReservationsAsync(
        IEnumerable<InventoryReservation> reservations, CancellationToken cancellationToken);
    Task AddInventoryTransactionsAsync(
        IEnumerable<InventoryTransaction> transactions, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
