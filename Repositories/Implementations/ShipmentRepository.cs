using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Data;
using TechStoreWebApi.Models.Entities.Inventory;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Entities.Shipping;
using TechStoreWebApi.Models.Enums;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;

namespace TechStoreWebApi.Repositories.Implementations;

public sealed class ShipmentRepository(AppDbContext dbContext) : IShipmentRepository
{
    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken)
    {
        try
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);
            var result = await operation(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch (SqlException exception) when (exception.Number == 1205)
        {
            throw new ShippingConflictException(
                "Vận đơn hoặc đơn hàng đang được xử lý đồng thời. Vui lòng tải lại và thử lại.");
        }
    }

    public Task<Order?> GetOrderTrackedForShipmentAsync(
        Guid orderId,
        CancellationToken cancellationToken) =>
        dbContext.Orders
            .Include(order => order.ShippingAddress)
            .Include(order => order.StatusHistories)
            .Include(order => order.Items)
                .ThenInclude(item => item.Variant)
            .Include(order => order.Payments)
            .Include(order => order.InventoryReservations)
                .ThenInclude(reservation => reservation.Variant)
                    .ThenInclude(variant => variant.Inventory)
            .FirstOrDefaultAsync(order => order.Id == orderId, cancellationToken);

    public Task<Shipment?> GetPendingGhnShipmentForOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken) =>
        dbContext.Shipments
            .Include(shipment => shipment.Order)
                .ThenInclude(order => order.ShippingAddress)
            .Include(shipment => shipment.Order)
                .ThenInclude(order => order.StatusHistories)
            .Include(shipment => shipment.Order)
                .ThenInclude(order => order.Items)
                    .ThenInclude(item => item.Variant)
            .Include(shipment => shipment.Order)
                .ThenInclude(order => order.Payments)
            .Include(shipment => shipment.Order)
                .ThenInclude(order => order.InventoryReservations)
                    .ThenInclude(reservation => reservation.Variant)
                        .ThenInclude(variant => variant.Inventory)
            .Include(shipment => shipment.StatusHistories)
            .FirstOrDefaultAsync(shipment =>
                shipment.OrderId == orderId &&
                shipment.Provider == "GHN" &&
                (shipment.ProviderOrderCode == null ||
                 shipment.Order.Status == OrderStatus.Confirmed ||
                 shipment.Order.Status == OrderStatus.Packing) &&
                (shipment.Status == ShipmentStatus.Created ||
                 shipment.Status == ShipmentStatus.ReadyForPickup),
                cancellationToken);

    public async Task<Guid?> GetOrderCustomerIdAsync(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        var order = await dbContext.Orders.AsNoTracking()
            .Where(candidate => candidate.Id == orderId)
            .Select(candidate => (Guid?)candidate.CustomerId)
            .FirstOrDefaultAsync(cancellationToken);
        return order;
    }

    public Task<bool> HasNonCancelledShipmentForOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken) =>
        dbContext.Shipments.AsNoTracking()
            .AnyAsync(shipment =>
                shipment.OrderId == orderId &&
                shipment.Status != ShipmentStatus.Cancelled,
                cancellationToken);

    public async Task<IReadOnlyList<Shipment>> GetForOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken) =>
        await dbContext.Shipments.AsNoTracking()
            .Where(shipment => shipment.OrderId == orderId)
            .Include(shipment => shipment.Order)
            .Include(shipment => shipment.StatusHistories)
            .OrderByDescending(shipment => shipment.CreatedAt)
            .ThenByDescending(shipment => shipment.Id)
            .ToListAsync(cancellationToken);

    public async Task<(IReadOnlyList<Shipment> Items, int TotalCount)> ListAllAsync(
        TechStoreWebApi.DTOs.Common.PagedQuery query,
        ShipmentStatus? status,
        CancellationToken cancellationToken)
    {
        var shipments = dbContext.Shipments.AsNoTracking();

        if (status.HasValue)
        {
            shipments = shipments.Where(s => s.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var search = query.SearchTerm.Trim();
            shipments = shipments.Where(s =>
                (s.TrackingCode != null && s.TrackingCode.Contains(search)) ||
                (s.ProviderOrderCode != null && s.ProviderOrderCode.Contains(search)) ||
                s.Order.OrderCode.Contains(search));
        }

        var totalCount = await shipments.CountAsync(cancellationToken);

        var queryable = query.SortBy?.ToLowerInvariant() switch
        {
            "status" => query.IsDescending
                ? shipments.OrderByDescending(s => s.Status).ThenByDescending(s => s.CreatedAt)
                : shipments.OrderBy(s => s.Status).ThenByDescending(s => s.CreatedAt),
            "shippingfee" => query.IsDescending
                ? shipments.OrderByDescending(s => s.ShippingFee).ThenByDescending(s => s.CreatedAt)
                : shipments.OrderBy(s => s.ShippingFee).ThenByDescending(s => s.CreatedAt),
            _ => query.IsDescending
                ? shipments.OrderBy(s => s.CreatedAt).ThenBy(s => s.Id)
                : shipments.OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.Id)
        };

        var items = await queryable
            .Include(s => s.Order)
            .Include(s => s.StatusHistories)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<Shipment?> GetByIdForReadAsync(
        Guid shipmentId,
        CancellationToken cancellationToken) =>
        dbContext.Shipments.AsNoTracking()
            .Include(shipment => shipment.Order)
            .Include(shipment => shipment.StatusHistories)
            .FirstOrDefaultAsync(
                shipment => shipment.Id == shipmentId,
                cancellationToken);

    public Task<Shipment?> GetTrackedByIdAsync(
        Guid shipmentId,
        CancellationToken cancellationToken) =>
        dbContext.Shipments
            .Include(shipment => shipment.Order)
                .ThenInclude(order => order.StatusHistories)
            .Include(shipment => shipment.Order)
                .ThenInclude(order => order.Items)
            .Include(shipment => shipment.Order)
                .ThenInclude(order => order.InventoryReservations)
                    .ThenInclude(reservation => reservation.Variant)
                        .ThenInclude(variant => variant.Inventory)
            .Include(shipment => shipment.StatusHistories)
            .FirstOrDefaultAsync(
                shipment => shipment.Id == shipmentId,
                cancellationToken);

    public Task<Shipment?> GetTrackedByProviderOrderCodeAsync(
        string provider,
        string providerOrderCode,
        CancellationToken cancellationToken) =>
        dbContext.Shipments
            .Include(shipment => shipment.Order)
                .ThenInclude(order => order.StatusHistories)
            .Include(shipment => shipment.Order)
                .ThenInclude(order => order.Items)
            .Include(shipment => shipment.Order)
                .ThenInclude(order => order.InventoryReservations)
                    .ThenInclude(reservation => reservation.Variant)
                        .ThenInclude(variant => variant.Inventory)
            .Include(shipment => shipment.StatusHistories)
            .FirstOrDefaultAsync(shipment =>
                shipment.Provider == provider &&
                shipment.ProviderOrderCode == providerOrderCode,
                cancellationToken);

    public Task<Shipment?> GetTrackedByProviderClientOrderCodeAsync(
        string provider,
        string clientOrderCode,
        CancellationToken cancellationToken) =>
        dbContext.Shipments
            .Include(shipment => shipment.Order)
                .ThenInclude(order => order.StatusHistories)
            .Include(shipment => shipment.Order)
                .ThenInclude(order => order.Items)
            .Include(shipment => shipment.Order)
                .ThenInclude(order => order.InventoryReservations)
                    .ThenInclude(reservation => reservation.Variant)
                        .ThenInclude(variant => variant.Inventory)
            .Include(shipment => shipment.StatusHistories)
            .FirstOrDefaultAsync(shipment =>
                shipment.Provider == provider &&
                shipment.Order.OrderCode == clientOrderCode,
                cancellationToken);

    public Task<Shipment?> GetByTrackingCodeAsync(
        string trackingCode,
        CancellationToken cancellationToken) =>
        dbContext.Shipments.AsNoTracking()
            .Include(shipment => shipment.StatusHistories)
            .FirstOrDefaultAsync(shipment =>
                shipment.TrackingCode == trackingCode,
                cancellationToken);

    public Task<bool> WebhookEventExistsAsync(
        Guid shipmentId,
        string providerStatusPrefix,
        DateTime occurredAt,
        CancellationToken cancellationToken) =>
        dbContext.ShipmentStatusHistories.AsNoTracking()
            .AnyAsync(history =>
                history.ShipmentId == shipmentId &&
                history.ProviderStatus.StartsWith(providerStatusPrefix) &&
                history.OccurredAt == occurredAt,
                cancellationToken);

    public async Task AddAsync(Shipment shipment, CancellationToken cancellationToken) =>
        await dbContext.Shipments.AddAsync(shipment, cancellationToken);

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
            throw new ShippingConflictException(
                "Vận đơn hoặc đơn hàng vừa được cập nhật bởi một yêu cầu khác. Vui lòng tải lại.");
        }
        catch (DbUpdateException exception) when (
            exception.GetBaseException() is SqlException { Number: 1205 })
        {
            throw new ShippingConflictException(
                "Vận đơn hoặc đơn hàng đang được xử lý đồng thời. Vui lòng tải lại và thử lại.");
        }
        catch (DbUpdateException exception) when (
            exception.GetBaseException() is SqlException { Number: 2601 or 2627 })
        {
            throw new ShippingConflictException(
                "Mã vận đơn đã được sử dụng. Vui lòng tạo lại yêu cầu.");
        }
    }
}
