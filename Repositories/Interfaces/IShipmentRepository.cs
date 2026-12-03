using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Entities.Shipping;
using TechStoreWebApi.Models.Entities.Inventory;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Repositories.Interfaces;

public interface IShipmentRepository
{
    Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken);

    Task<Order?> GetOrderTrackedForShipmentAsync(
        Guid orderId,
        CancellationToken cancellationToken);

    Task<Shipment?> GetPendingGhnShipmentForOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken);

    Task<Guid?> GetOrderCustomerIdAsync(
        Guid orderId,
        CancellationToken cancellationToken);

    Task<bool> HasNonCancelledShipmentForOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Shipment>> GetForOrderAsync(
        Guid orderId,
        CancellationToken cancellationToken);

    Task<(IReadOnlyList<Shipment> Items, int TotalCount)> ListAllAsync(
        TechStoreWebApi.DTOs.Common.PagedQuery query,
        ShipmentStatus? status,
        CancellationToken cancellationToken);

    Task<Shipment?> GetByIdForReadAsync(
        Guid shipmentId,
        CancellationToken cancellationToken);

    Task<Shipment?> GetTrackedByIdAsync(
        Guid shipmentId,
        CancellationToken cancellationToken);

    Task<Shipment?> GetTrackedByProviderOrderCodeAsync(
        string provider,
        string providerOrderCode,
        CancellationToken cancellationToken);

    Task<Shipment?> GetTrackedByProviderClientOrderCodeAsync(
        string provider,
        string clientOrderCode,
        CancellationToken cancellationToken);

    Task<Shipment?> GetByTrackingCodeAsync(
        string trackingCode,
        CancellationToken cancellationToken);

    Task<bool> WebhookEventExistsAsync(
        Guid shipmentId,
        string providerStatusPrefix,
        DateTime occurredAt,
        CancellationToken cancellationToken);

    Task AddAsync(Shipment shipment, CancellationToken cancellationToken);

    Task AddInventoryTransactionsAsync(
        IEnumerable<InventoryTransaction> transactions,
        CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
