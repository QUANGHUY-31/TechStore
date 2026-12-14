using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Data;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Models.Entities.Cart;
using TechStoreWebApi.Models.Entities.Identity;
using TechStoreWebApi.Models.Entities.Inventory;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Enums;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;

namespace TechStoreWebApi.Repositories.Implementations;

public sealed class OrderRepository(AppDbContext dbContext) : IOrderRepository
{
    public async Task<TResult> ExecuteInSerializableTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var result = await operation(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public Task<Cart?> GetActiveCartForCheckoutAsync(
        Guid userId, CancellationToken cancellationToken) =>
        dbContext.Carts
            .Where(cart => cart.UserId == userId && cart.Status == "ACTIVE")
            .Include(cart => cart.Items)
                .ThenInclude(item => item.Variant)
                    .ThenInclude(variant => variant.Product)
            .Include(cart => cart.Items)
                .ThenInclude(item => item.Variant)
                    .ThenInclude(variant => variant.Inventory)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<Address?> GetAddressForUserAsync(
        Guid addressId, Guid userId, CancellationToken cancellationToken) =>
        dbContext.Addresses.AsNoTracking()
            .FirstOrDefaultAsync(address =>
                address.Id == addressId && address.UserId == userId,
                cancellationToken);

    public async Task<OrderPageResult> ListForCustomerAsync(
        Guid customerId,
        PagedQuery query,
        OrderStatus? status,
        CancellationToken cancellationToken)
    {
        var orders = dbContext.Orders.AsNoTracking()
            .Where(order => order.CustomerId == customerId);
        orders = Filter(orders, query, status);
        var totalCount = await orders.CountAsync(cancellationToken);
        var items = await Sort(orders, query)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        return new OrderPageResult(items, totalCount);
    }

    public async Task<OrderPageResult> ListAllAsync(
        PagedQuery query, OrderStatus? status, CancellationToken cancellationToken)
    {
        var orders = Filter(dbContext.Orders.AsNoTracking(), query, status);
        var totalCount = await orders.CountAsync(cancellationToken);
        var items = await Sort(orders, query)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        return new OrderPageResult(items, totalCount);
    }

    public Task<Order?> GetByIdForReadAsync(Guid id, CancellationToken cancellationToken) =>
        IncludeOrderDetails(dbContext.Orders.AsNoTracking())
            .FirstOrDefaultAsync(order => order.Id == id, cancellationToken);

    public Task<Order?> GetByIdForCustomerReadAsync(
        Guid id, Guid customerId, CancellationToken cancellationToken) =>
        IncludeOrderDetails(dbContext.Orders.AsNoTracking())
            .FirstOrDefaultAsync(
                order => order.Id == id && order.CustomerId == customerId,
                cancellationToken);

    public Task<Order?> GetTrackedByIdAsync(
        Guid id, CancellationToken cancellationToken) =>
        dbContext.Orders
            .Include(order => order.Payments
                .OrderByDescending(p => p.Status == PaymentStatus.Paid || p.Status == PaymentStatus.Refunded)
                .ThenByDescending(p => p.UpdatedAt).ThenByDescending(p => p.Id).Take(1))
            .Include(order => order.Items)
            .Include(order => order.ShippingAddress)
            .Include(order => order.StatusHistories)
            .Include(order => order.InventoryReservations)
                .ThenInclude(reservation => reservation.Variant)
                    .ThenInclude(variant => variant.Inventory)
            .FirstOrDefaultAsync(order => order.Id == id, cancellationToken);

    public Task<bool> HasOpenReturnForOrderAsync(
        Guid orderId, CancellationToken cancellationToken) =>
        dbContext.Returns.AsNoTracking().AnyAsync(returnRequest =>
            returnRequest.OrderId == orderId &&
            returnRequest.Status != ReturnStatus.Rejected &&
            returnRequest.Status != ReturnStatus.Completed,
            cancellationToken);

    public Task<List<Order>> GetExpiredPendingOrdersTrackedAsync(
        DateTime utcNow, CancellationToken cancellationToken) =>
        dbContext.Orders
            .Where(order => order.Status == OrderStatus.PendingPayment &&
                order.PaymentExpiresAt.HasValue && order.PaymentExpiresAt.Value <= utcNow)
            .Include(order => order.Items)
            .Include(order => order.InventoryReservations)
                .ThenInclude(reservation => reservation.Variant)
                    .ThenInclude(variant => variant.Inventory)
            .ToListAsync(cancellationToken);

    public Task AddAsync(Order order, CancellationToken cancellationToken) =>
        dbContext.Orders.AddAsync(order, cancellationToken).AsTask();

    public Task AddReservationsAsync(
        IEnumerable<InventoryReservation> reservations,
        CancellationToken cancellationToken) =>
        dbContext.InventoryReservations.AddRangeAsync(reservations, cancellationToken);

    public Task AddInventoryTransactionsAsync(
        IEnumerable<InventoryTransaction> transactions,
        CancellationToken cancellationToken) =>
        dbContext.InventoryTransactions.AddRangeAsync(transactions, cancellationToken);

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new OrderConflictException(
                "Tồn kho hoặc đơn hàng vừa được cập nhật bởi một yêu cầu khác. Vui lòng tải lại và thử lại.");
        }
        catch (DbUpdateException exception) when (
            exception.GetBaseException() is SqlException { Number: 2601 or 2627 })
        {
            throw new OrderConflictException(
                "Mã đơn hàng vừa được sử dụng. Vui lòng thử lại.");
        }
    }

    private static IQueryable<Order> IncludeOrderDetails(IQueryable<Order> orders) =>
        orders
            .Include(order => order.Payments
                .OrderByDescending(p => p.Status == PaymentStatus.Paid || p.Status == PaymentStatus.Refunded)
                .ThenByDescending(p => p.UpdatedAt).ThenByDescending(p => p.Id).Take(1))
            .Include(order => order.Items)
            .Include(order => order.ShippingAddress)
            .Include(order => order.StatusHistories);

    private static IQueryable<Order> Filter(
        IQueryable<Order> orders, PagedQuery query, OrderStatus? status)
    {
        if (status.HasValue)
        {
            orders = orders.Where(order => order.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var search = query.SearchTerm.Trim();
            orders = orders.Where(order =>
                order.OrderCode.Contains(search) ||
                order.ShippingAddress.ReceiverPhone.Contains(search));
        }

        return orders;
    }

    private static IOrderedQueryable<Order> Sort(
        IQueryable<Order> orders, PagedQuery query) =>
        (query.SortBy?.ToLowerInvariant(), query.IsDescending) switch
        {
            ("ordercode", false) => orders.OrderBy(order => order.OrderCode),
            ("ordercode", true) => orders.OrderByDescending(order => order.OrderCode),
            ("grandtotal", false) => orders.OrderBy(order => order.GrandTotal),
            ("grandtotal", true) => orders.OrderByDescending(order => order.GrandTotal),
            ("status", false) => orders.OrderBy(order => order.Status),
            ("status", true) => orders.OrderByDescending(order => order.Status),
            (_, true) => orders.OrderByDescending(order => order.CreatedAt)
                .ThenByDescending(order => order.Id),
            _ => orders.OrderBy(order => order.CreatedAt).ThenBy(order => order.Id)
        };
}
