using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Data;
using TechStoreWebApi.DTOs.Inventory;
using TechStoreWebApi.Models.Entities.Inventory;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;

namespace TechStoreWebApi.Repositories.Implementations;

public sealed class InventoryRepository(AppDbContext dbContext) : IInventoryRepository
{
    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            cancellationToken);
        var result = await operation(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<(IReadOnlyList<Inventory> Items, int TotalCount)> ListAsync(
        InventoryQueryFilter filter,
        bool lowStockOnly,
        CancellationToken cancellationToken)
    {
        var inventories = InventoryReadQuery();
        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var searchTerm = filter.SearchTerm.Trim();
            inventories = inventories.Where(inventory =>
                inventory.Variant.Sku.Contains(searchTerm) ||
                inventory.Variant.Product.Name.Contains(searchTerm));
        }

        if (lowStockOnly || filter.IsLowStockOnly)
        {
            inventories = inventories.Where(inventory =>
                inventory.OnHand - inventory.Reserved <= inventory.LowStockThreshold);
        }

        var totalCount = await inventories.CountAsync(cancellationToken);
        var items = await Sort(inventories, filter)
            .Skip(GetOffset(filter.PageNumber, filter.PageSize))
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);
        return (items, totalCount);
    }

    public Task<Inventory?> GetByVariantIdAsync(
        Guid variantId,
        CancellationToken cancellationToken) =>
        InventoryReadQuery().FirstOrDefaultAsync(
            inventory => inventory.VariantId == variantId,
            cancellationToken);

    public Task<Inventory?> GetTrackedByVariantIdAsync(
        Guid variantId,
        CancellationToken cancellationToken) =>
        dbContext.Inventories
            .Include(inventory => inventory.Variant)
                .ThenInclude(variant => variant.Product)
            .FirstOrDefaultAsync(
                inventory => inventory.VariantId == variantId,
                cancellationToken);

    public async Task<IReadOnlyList<Inventory>> GetByVariantIdsAsync(
        IReadOnlyCollection<Guid> variantIds,
        CancellationToken cancellationToken)
    {
        if (variantIds.Count == 0)
        {
            return Array.Empty<Inventory>();
        }

        return await InventoryReadQuery()
            .Where(inventory => variantIds.Contains(inventory.VariantId))
            .ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<InventoryTransaction> Items, int TotalCount)> ListTransactionsAsync(
        InventoryTransactionQueryFilter filter,
        CancellationToken cancellationToken)
    {
        var transactions = dbContext.InventoryTransactions.AsNoTracking()
            .Include(transaction => transaction.Variant)
                .ThenInclude(variant => variant.Product)
            .AsQueryable();

        if (filter.VariantId.HasValue)
        {
            transactions = transactions.Where(transaction =>
                transaction.VariantId == filter.VariantId.Value);
        }

        if (filter.Type.HasValue)
        {
            transactions = transactions.Where(transaction =>
                transaction.Type == filter.Type.Value);
        }

        if (filter.FromDate.HasValue)
        {
            var fromDate = filter.FromDate.Value.UtcDateTime;
            transactions = transactions.Where(transaction =>
                transaction.CreatedAt >= fromDate);
        }

        if (filter.ToDate.HasValue)
        {
            var toDate = filter.ToDate.Value.UtcDateTime;
            transactions = transactions.Where(transaction =>
                transaction.CreatedAt <= toDate);
        }

        if (filter.OrderId.HasValue)
        {
            transactions = transactions.Where(transaction =>
                transaction.OrderId == filter.OrderId.Value);
        }

        var totalCount = await transactions.CountAsync(cancellationToken);
        var items = await transactions
            .OrderByDescending(transaction => transaction.CreatedAt)
            .ThenByDescending(transaction => transaction.Id)
            .Skip(GetOffset(filter.PageNumber, filter.PageSize))
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);
        return (items, totalCount);
    }

    public async Task<(IReadOnlyList<InventoryReservation> Items, int TotalCount)> ListReservationsAsync(
        InventoryReservationQueryFilter filter,
        CancellationToken cancellationToken)
    {
        var reservations = dbContext.InventoryReservations.AsNoTracking()
            .Include(reservation => reservation.Variant)
                .ThenInclude(variant => variant.Product)
            .AsQueryable();

        if (filter.OrderId.HasValue)
        {
            reservations = reservations.Where(reservation =>
                reservation.OrderId == filter.OrderId.Value);
        }

        if (filter.VariantId.HasValue)
        {
            reservations = reservations.Where(reservation =>
                reservation.VariantId == filter.VariantId.Value);
        }

        if (filter.Status.HasValue)
        {
            reservations = reservations.Where(reservation =>
                reservation.Status == filter.Status.Value);
        }

        var totalCount = await reservations.CountAsync(cancellationToken);
        var items = await reservations
            .OrderByDescending(reservation => reservation.CreatedAt)
            .ThenByDescending(reservation => reservation.Id)
            .Skip(GetOffset(filter.PageNumber, filter.PageSize))
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);
        return (items, totalCount);
    }

    public Task AddTransactionAsync(
        InventoryTransaction transaction,
        CancellationToken cancellationToken) =>
        dbContext.InventoryTransactions.AddAsync(transaction, cancellationToken).AsTask();

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new InventoryConflictException(
                "Tồn kho vừa được cập nhật bởi một yêu cầu khác. Vui lòng tải lại và thử lại.");
        }
    }

    private IQueryable<Inventory> InventoryReadQuery() =>
        dbContext.Inventories.AsNoTracking()
            .Include(inventory => inventory.Variant)
                .ThenInclude(variant => variant.Product);

    private static IOrderedQueryable<Inventory> Sort(
        IQueryable<Inventory> inventories,
        InventoryQueryFilter filter) =>
        (filter.SortBy?.ToLowerInvariant(), filter.IsDescending) switch
        {
            ("sku", false) => inventories.OrderBy(inventory => inventory.Variant.Sku)
                .ThenBy(inventory => inventory.VariantId),
            ("sku", true) => inventories.OrderByDescending(inventory => inventory.Variant.Sku)
                .ThenByDescending(inventory => inventory.VariantId),
            ("productname", false) => inventories.OrderBy(inventory => inventory.Variant.Product.Name)
                .ThenBy(inventory => inventory.VariantId),
            ("productname", true) => inventories.OrderByDescending(inventory => inventory.Variant.Product.Name)
                .ThenByDescending(inventory => inventory.VariantId),
            ("onhand", false) => inventories.OrderBy(inventory => inventory.OnHand)
                .ThenBy(inventory => inventory.VariantId),
            ("onhand", true) => inventories.OrderByDescending(inventory => inventory.OnHand)
                .ThenByDescending(inventory => inventory.VariantId),
            ("available", false) => inventories.OrderBy(inventory =>
                    inventory.OnHand - inventory.Reserved)
                .ThenBy(inventory => inventory.VariantId),
            ("available", true) => inventories.OrderByDescending(inventory =>
                    inventory.OnHand - inventory.Reserved)
                .ThenByDescending(inventory => inventory.VariantId),
            ("updatedat", false) => inventories.OrderBy(inventory => inventory.UpdatedAt)
                .ThenBy(inventory => inventory.VariantId),
            ("updatedat", true) => inventories.OrderByDescending(inventory => inventory.UpdatedAt)
                .ThenByDescending(inventory => inventory.VariantId),
            (_, true) => inventories.OrderByDescending(inventory => inventory.UpdatedAt)
                .ThenByDescending(inventory => inventory.VariantId),
            _ => inventories.OrderBy(inventory => inventory.UpdatedAt)
                .ThenBy(inventory => inventory.VariantId)
        };

    private static int GetOffset(int pageNumber, int pageSize) =>
        (int)Math.Min((long)(pageNumber - 1) * pageSize, int.MaxValue);
}
