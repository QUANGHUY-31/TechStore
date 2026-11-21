using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Inventory;

namespace TechStoreWebApi.Services.Interfaces;

public interface IInventoryService
{
    Task<PagedResult<InventoryResponse>> ListAsync(
        InventoryQueryFilter filter,
        CancellationToken cancellationToken);

    Task<PagedResult<InventoryResponse>> ListLowStockAsync(
        InventoryQueryFilter filter,
        CancellationToken cancellationToken);

    Task<InventoryDetailResponse> GetByVariantIdAsync(
        Guid variantId,
        CancellationToken cancellationToken);

    Task<InventoryDetailResponse> AdjustStockAsync(
        AdjustStockRequest request,
        CancellationToken cancellationToken);

    Task<InventoryDetailResponse> UpdateLowStockThresholdAsync(
        Guid variantId,
        UpdateLowStockThresholdRequest request,
        CancellationToken cancellationToken);

    Task<PagedResult<InventoryTransactionResponse>> ListTransactionsAsync(
        InventoryTransactionQueryFilter filter,
        CancellationToken cancellationToken);

    Task<PagedResult<InventoryReservationResponse>> ListReservationsAsync(
        InventoryReservationQueryFilter filter,
        CancellationToken cancellationToken);

    Task<bool> CheckStockAvailabilityAsync(
        Guid variantId,
        int quantity,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<InventoryResponse>> GetStockOverviewAsync(
        IReadOnlyCollection<Guid> variantIds,
        CancellationToken cancellationToken);
}
