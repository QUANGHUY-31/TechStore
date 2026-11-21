using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Inventory;
using TechStoreWebApi.Models.Entities.Inventory;
using TechStoreWebApi.Models.Enums;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Services.Implementations;

public sealed class InventoryService(
    IInventoryRepository repository,
    ICurrentUserService currentUserService) : IInventoryService
{
    public async Task<PagedResult<InventoryResponse>> ListAsync(
        InventoryQueryFilter filter,
        CancellationToken cancellationToken)
    {
        var (items, totalCount) = await repository.ListAsync(
            filter, lowStockOnly: false, cancellationToken);
        return ToPagedResult(items.Select(ToResponse).ToArray(), filter, totalCount);
    }

    public async Task<PagedResult<InventoryResponse>> ListLowStockAsync(
        InventoryQueryFilter filter,
        CancellationToken cancellationToken)
    {
        var (items, totalCount) = await repository.ListAsync(
            filter, lowStockOnly: true, cancellationToken);
        return ToPagedResult(items.Select(ToResponse).ToArray(), filter, totalCount);
    }

    public async Task<InventoryDetailResponse> GetByVariantIdAsync(
        Guid variantId,
        CancellationToken cancellationToken)
    {
        var inventory = await repository.GetByVariantIdAsync(variantId, cancellationToken)
            ?? throw new InventoryNotFoundException(
                $"Không tìm thấy tồn kho cho biến thể '{variantId}'.");
        return ToDetailResponse(inventory);
    }

    public Task<InventoryDetailResponse> AdjustStockAsync(
        AdjustStockRequest request,
        CancellationToken cancellationToken) =>
        repository.ExecuteInTransactionAsync(async ct =>
        {
            if (request.NewOnHand < 0)
            {
                throw new InventoryBadRequestException(
                    "Số lượng tồn kho sau kiểm kê không được âm.");
            }

            var reason = request.Reason.Trim();
            if (reason.Length == 0)
            {
                throw new InventoryBadRequestException(
                    "Lý do điều chỉnh tồn kho không được để trống.");
            }

            var createdByUserId = RequireUserId();
            var inventory = await repository.GetTrackedByVariantIdAsync(
                request.VariantId, ct)
                ?? throw new InventoryNotFoundException(
                    $"Không tìm thấy tồn kho cho biến thể '{request.VariantId}'.");
            if (request.NewOnHand < inventory.Reserved)
            {
                throw new InventoryConflictException(
                    $"Không thể đặt tồn kho thực tế thấp hơn số lượng đang giữ ({inventory.Reserved}).");
            }

            var now = DateTime.UtcNow;
            var onHandDelta = request.NewOnHand - inventory.OnHand;
            inventory.OnHand = request.NewOnHand;
            IncrementVersion(inventory);
            inventory.UpdatedAt = now;
            await repository.AddTransactionAsync(new InventoryTransaction
            {
                Id = Guid.NewGuid(),
                VariantId = inventory.VariantId,
                Type = InventoryTransactionType.Adjustment,
                OnHandDelta = onHandDelta,
                ReservedDelta = 0,
                CreatedByUserId = createdByUserId,
                Note = reason,
                CreatedAt = now
            }, ct);
            await repository.SaveChangesAsync(ct);
            return ToDetailResponse(inventory);
        }, cancellationToken);

    public Task<InventoryDetailResponse> UpdateLowStockThresholdAsync(
        Guid variantId,
        UpdateLowStockThresholdRequest request,
        CancellationToken cancellationToken) =>
        repository.ExecuteInTransactionAsync(async ct =>
        {
            if (request.LowStockThreshold < 0)
            {
                throw new InventoryBadRequestException(
                    "Ngưỡng tồn kho thấp không được âm.");
            }

            var inventory = await repository.GetTrackedByVariantIdAsync(variantId, ct)
                ?? throw new InventoryNotFoundException(
                    $"Không tìm thấy tồn kho cho biến thể '{variantId}'.");
            inventory.LowStockThreshold = request.LowStockThreshold;
            IncrementVersion(inventory);
            inventory.UpdatedAt = DateTime.UtcNow;
            await repository.SaveChangesAsync(ct);
            return ToDetailResponse(inventory);
        }, cancellationToken);

    public async Task<PagedResult<InventoryTransactionResponse>> ListTransactionsAsync(
        InventoryTransactionQueryFilter filter,
        CancellationToken cancellationToken)
    {
        ValidateDateRange(filter.FromDate, filter.ToDate);
        var (items, totalCount) = await repository.ListTransactionsAsync(
            filter, cancellationToken);
        return ToPagedResult(
            items.Select(ToTransactionResponse).ToArray(),
            filter.PageNumber,
            filter.PageSize,
            totalCount);
    }

    public async Task<PagedResult<InventoryReservationResponse>> ListReservationsAsync(
        InventoryReservationQueryFilter filter,
        CancellationToken cancellationToken)
    {
        var (items, totalCount) = await repository.ListReservationsAsync(
            filter, cancellationToken);
        return ToPagedResult(
            items.Select(ToReservationResponse).ToArray(),
            filter.PageNumber,
            filter.PageSize,
            totalCount);
    }

    public async Task<bool> CheckStockAvailabilityAsync(
        Guid variantId,
        int quantity,
        CancellationToken cancellationToken)
    {
        if (quantity <= 0)
        {
            throw new InventoryBadRequestException(
                "Số lượng cần kiểm tra phải lớn hơn 0.");
        }

        var inventory = await repository.GetByVariantIdAsync(
            variantId, cancellationToken);
        return inventory is not null && inventory.Available >= quantity;
    }

    public async Task<IReadOnlyList<InventoryResponse>> GetStockOverviewAsync(
        IReadOnlyCollection<Guid> variantIds,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(variantIds);
        var distinctIds = variantIds.Distinct().ToArray();
        var inventories = await repository.GetByVariantIdsAsync(
            distinctIds, cancellationToken);
        return inventories.Select(ToResponse).ToArray();
    }

    private Guid RequireUserId() =>
        currentUserService.UserId
        ?? throw new UnauthorizedAccessException(
            "Không thể xác định người dùng hiện tại để ghi nhận lịch sử tồn kho.");

    private static void IncrementVersion(Inventory inventory)
    {
        try
        {
            inventory.Version = checked(inventory.Version + 1);
        }
        catch (OverflowException)
        {
            throw new InventoryConflictException(
                "Phiên bản tồn kho đã vượt giới hạn và không thể cập nhật.");
        }
    }

    private static void ValidateDateRange(
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate)
    {
        if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
        {
            throw new InventoryBadRequestException(
                "Thời điểm bắt đầu không được lớn hơn thời điểm kết thúc.");
        }
    }

    private static InventoryResponse ToResponse(Inventory inventory) =>
        new(
            inventory.VariantId,
            inventory.Variant.Sku,
            inventory.Variant.Product.Name,
            inventory.OnHand,
            inventory.Reserved,
            inventory.Available,
            inventory.LowStockThreshold,
            inventory.Available <= inventory.LowStockThreshold,
            inventory.Version,
            ToUtcOffset(inventory.UpdatedAt));

    private static InventoryDetailResponse ToDetailResponse(Inventory inventory) =>
        new(
            inventory.VariantId,
            inventory.Variant.Sku,
            inventory.Variant.Product.Name,
            inventory.Variant.VariantName,
            inventory.OnHand,
            inventory.Reserved,
            inventory.Available,
            inventory.LowStockThreshold,
            inventory.Available <= inventory.LowStockThreshold,
            inventory.Version,
            ToUtcOffset(inventory.UpdatedAt));

    private static InventoryTransactionResponse ToTransactionResponse(
        InventoryTransaction transaction) =>
        new(
            transaction.Id,
            transaction.VariantId,
            transaction.Variant.Sku,
            transaction.Variant.Product.Name,
            transaction.Type.ToString(),
            transaction.OnHandDelta,
            transaction.ReservedDelta,
            transaction.OrderId,
            transaction.GoodsReceiptId,
            transaction.CreatedByUserId,
            transaction.Note,
            ToUtcOffset(transaction.CreatedAt));

    private static InventoryReservationResponse ToReservationResponse(
        InventoryReservation reservation) =>
        new(
            reservation.Id,
            reservation.OrderId,
            reservation.OrderItemId,
            reservation.VariantId,
            reservation.Variant.Sku,
            reservation.Variant.Product.Name,
            reservation.Quantity,
            reservation.Status.ToString(),
            reservation.ExpiresAt.HasValue
                ? ToUtcOffset(reservation.ExpiresAt.Value)
                : null,
            ToUtcOffset(reservation.CreatedAt),
            ToUtcOffset(reservation.UpdatedAt));

    private static DateTimeOffset ToUtcOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static PagedResult<T> ToPagedResult<T>(
        IReadOnlyList<T> items,
        InventoryQueryFilter filter,
        int totalCount) =>
        ToPagedResult(items, filter.PageNumber, filter.PageSize, totalCount);

    private static PagedResult<T> ToPagedResult<T>(
        IReadOnlyList<T> items,
        int pageNumber,
        int pageSize,
        int totalCount) =>
        new(items, pageNumber, pageSize, totalCount,
            totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize));
}
