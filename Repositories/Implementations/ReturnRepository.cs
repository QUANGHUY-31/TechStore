using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Data;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Return;
using TechStoreWebApi.Models.Entities.Inventory;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Entities.Return;
using TechStoreWebApi.Models.Enums;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;

namespace TechStoreWebApi.Repositories.Implementations;

public sealed class ReturnRepository(AppDbContext dbContext) : IReturnRepository
{
    public async Task<TResult> ExecuteInSerializableTransactionAsync<TResult>(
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
            throw new ReturnConflictException(
                "Phiếu trả hoặc tồn kho vừa được xử lý bởi yêu cầu khác. Vui lòng tải lại và thử lại.");
        }
    }

    public Task<Order?> GetOrderForRequestAsync(
        Guid orderId, Guid customerId, CancellationToken cancellationToken) =>
        dbContext.Orders.AsNoTracking()
            .Include(order => order.Items)
            .FirstOrDefaultAsync(
                order => order.Id == orderId && order.CustomerId == customerId,
                cancellationToken);

    public Task<bool> HasOpenReturnForOrderAsync(
        Guid orderId, CancellationToken cancellationToken) =>
        dbContext.Returns.AsNoTracking().AnyAsync(returnRequest =>
            returnRequest.OrderId == orderId &&
            returnRequest.Status != ReturnStatus.Rejected &&
            returnRequest.Status != ReturnStatus.Completed,
            cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, int>> GetCompletedReturnQuantitiesAsync(
        Guid orderId, CancellationToken cancellationToken)
    {
        var quantities = await dbContext.ReturnItems.AsNoTracking()
            .Where(item => item.Return.OrderId == orderId &&
                item.Return.Status == ReturnStatus.Completed)
            .GroupBy(item => item.OrderItemId)
            .Select(group => new
            {
                OrderItemId = group.Key,
                Quantity = group.Sum(item => item.Quantity)
            })
            .ToDictionaryAsync(
                item => item.OrderItemId,
                item => item.Quantity,
                cancellationToken);
        return quantities;
    }

    public async Task<ReturnPageResult> ListForCustomerAsync(
        Guid customerId,
        PagedQuery query,
        ReturnStatus? status,
        CancellationToken cancellationToken)
    {
        var returns = ReadListQuery()
            .Where(returnRequest => returnRequest.RequestedByUserId == customerId);
        if (status.HasValue)
        {
            returns = returns.Where(returnRequest => returnRequest.Status == status.Value);
        }

        var totalCount = await returns.CountAsync(cancellationToken);
        var items = await Sort(returns, query)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        return new ReturnPageResult(items, totalCount);
    }

    public async Task<ReturnPageResult> ListAllAsync(
        PagedQuery query,
        ReturnQueryFilter filter,
        CancellationToken cancellationToken)
    {
        var returns = ReadListQuery();
        if (filter.Status.HasValue)
        {
            returns = returns.Where(returnRequest =>
                returnRequest.Status == filter.Status.Value);
        }

        if (filter.OrderId.HasValue)
        {
            returns = returns.Where(returnRequest =>
                returnRequest.OrderId == filter.OrderId.Value);
        }

        if (filter.FromDate.HasValue)
        {
            var fromDate = filter.FromDate.Value.UtcDateTime;
            returns = returns.Where(returnRequest => returnRequest.RequestedAt >= fromDate);
        }

        if (filter.ToDate.HasValue)
        {
            var toDate = filter.ToDate.Value.UtcDateTime;
            returns = returns.Where(returnRequest => returnRequest.RequestedAt <= toDate);
        }

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var searchTerm = query.SearchTerm.Trim();
            returns = returns.Where(returnRequest =>
                returnRequest.Order.OrderCode.Contains(searchTerm) ||
                returnRequest.RequestedByUser.FullName.Contains(searchTerm) ||
                returnRequest.RequestedByUser.Email.Contains(searchTerm) ||
                returnRequest.Reason.Contains(searchTerm));
        }

        var totalCount = await returns.CountAsync(cancellationToken);
        var items = await Sort(returns, query)
            .Skip((query.PageNumber - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        return new ReturnPageResult(items, totalCount);
    }

    public Task<Return?> GetByIdForReadAsync(Guid id, CancellationToken cancellationToken) =>
        ReadDetailQuery().FirstOrDefaultAsync(
            returnRequest => returnRequest.Id == id, cancellationToken);

    public Task<Return?> GetByIdForCustomerReadAsync(
        Guid id, Guid customerId, CancellationToken cancellationToken) =>
        ReadDetailQuery().FirstOrDefaultAsync(
            returnRequest => returnRequest.Id == id &&
                returnRequest.RequestedByUserId == customerId,
            cancellationToken);

    public Task<Return?> GetTrackedByIdAsync(
        Guid id, CancellationToken cancellationToken) =>
        dbContext.Returns
            .Include(returnRequest => returnRequest.Order)
                .ThenInclude(order => order.StatusHistories)
            .Include(returnRequest => returnRequest.RequestedByUser)
            .Include(returnRequest => returnRequest.Items)
                .ThenInclude(item => item.OrderItem)
            .FirstOrDefaultAsync(
                returnRequest => returnRequest.Id == id,
                cancellationToken);

    public Task<Return?> GetByIdForResponseAsync(
        Guid id, CancellationToken cancellationToken) =>
        ReadDetailQuery().FirstOrDefaultAsync(
            returnRequest => returnRequest.Id == id, cancellationToken);

    public Task AddAsync(Return returnRequest, CancellationToken cancellationToken) =>
        dbContext.Returns.AddAsync(returnRequest, cancellationToken).AsTask();

    public async Task<IReadOnlyList<Inventory>> GetTrackedInventoriesAsync(
        IReadOnlyCollection<Guid> variantIds,
        CancellationToken cancellationToken)
    {
        if (variantIds.Count == 0)
        {
            return Array.Empty<Inventory>();
        }

        return await dbContext.Inventories
            .Where(inventory => variantIds.Contains(inventory.VariantId))
            .ToListAsync(cancellationToken);
    }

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
            throw new ReturnConflictException(
                "Tồn kho hoặc phiếu trả vừa được cập nhật bởi một yêu cầu khác. Vui lòng tải lại và thử lại.");
        }
        catch (DbUpdateException exception) when (
            exception.GetBaseException() is SqlException { Number: 1205 or 2601 or 2627 })
        {
            throw new ReturnConflictException(
                "Dữ liệu phiếu trả hàng bị trùng. Vui lòng tải lại và thử lại.");
        }
    }

    private IQueryable<Return> ReadListQuery() =>
        dbContext.Returns.AsNoTracking()
            .Include(returnRequest => returnRequest.Order)
            .Include(returnRequest => returnRequest.RequestedByUser)
            .Include(returnRequest => returnRequest.Items);

    private IQueryable<Return> ReadDetailQuery() =>
        dbContext.Returns.AsNoTracking()
            .Include(returnRequest => returnRequest.Order)
            .Include(returnRequest => returnRequest.RequestedByUser)
            .Include(returnRequest => returnRequest.Items)
                .ThenInclude(item => item.OrderItem);

    private static IOrderedQueryable<Return> Sort(
        IQueryable<Return> returns, PagedQuery query) =>
        (query.SortBy?.ToLowerInvariant(), query.IsDescending) switch
        {
            ("requestedat", false) => returns.OrderBy(returnRequest => returnRequest.RequestedAt)
                .ThenBy(returnRequest => returnRequest.Id),
            ("requestedat", true) => returns.OrderByDescending(returnRequest => returnRequest.RequestedAt)
                .ThenByDescending(returnRequest => returnRequest.Id),
            ("status", false) => returns.OrderBy(returnRequest => returnRequest.Status)
                .ThenBy(returnRequest => returnRequest.Id),
            ("status", true) => returns.OrderByDescending(returnRequest => returnRequest.Status)
                .ThenByDescending(returnRequest => returnRequest.Id),
            ("ordercode", false) => returns.OrderBy(returnRequest => returnRequest.Order.OrderCode)
                .ThenBy(returnRequest => returnRequest.Id),
            ("ordercode", true) => returns.OrderByDescending(returnRequest => returnRequest.Order.OrderCode)
                .ThenByDescending(returnRequest => returnRequest.Id),
            (_, true) => returns.OrderByDescending(returnRequest => returnRequest.RequestedAt)
                .ThenByDescending(returnRequest => returnRequest.Id),
            _ => returns.OrderBy(returnRequest => returnRequest.RequestedAt)
                .ThenBy(returnRequest => returnRequest.Id)
        };
}
