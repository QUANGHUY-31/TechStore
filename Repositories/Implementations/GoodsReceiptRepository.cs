using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Data;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Supplier;
using TechStoreWebApi.Models.Entities.Catalog;
using TechStoreWebApi.Models.Entities.Inventory;
using TechStoreWebApi.Models.Entities.Supplier;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;

namespace TechStoreWebApi.Repositories.Implementations;

public sealed class GoodsReceiptRepository(AppDbContext dbContext) : IGoodsReceiptRepository
{
    public async Task<TResult> ExecuteInSerializableTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation, CancellationToken cancellationToken)
    {
        try
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);
            var result = await operation(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch (Exception exception) when (exception.GetBaseException() is SqlException { Number: 1205 })
        {
            throw new GoodsReceiptConflictException(
                "Phiếu nhập hoặc tồn kho đang được xử lý đồng thời. Vui lòng tải lại và thử lại.");
        }
    }

    public async Task<(IReadOnlyList<GoodsReceipt> Items, int TotalCount)> ListAsync(
        PagedQuery query, GoodsReceiptQueryFilter filter, CancellationToken cancellationToken)
    {
        var receipts = dbContext.GoodsReceipts.AsNoTracking().Include(receipt => receipt.Supplier).AsQueryable();
        if (filter.SupplierId.HasValue)
        {
            receipts = receipts.Where(receipt => receipt.SupplierId == filter.SupplierId.Value);
        }
        if (filter.Status.HasValue)
        {
            receipts = receipts.Where(receipt => receipt.Status == filter.Status.Value);
        }
        if (filter.FromDate.HasValue)
        {
            var from = filter.FromDate.Value.UtcDateTime;
            receipts = receipts.Where(receipt => receipt.CreatedAt >= from);
        }
        if (filter.ToDate.HasValue)
        {
            var to = filter.ToDate.Value.UtcDateTime;
            receipts = receipts.Where(receipt => receipt.CreatedAt <= to);
        }
        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var search = query.SearchTerm.Trim();
            receipts = receipts.Where(receipt => receipt.ReceiptCode.Contains(search) || receipt.Supplier.Name.Contains(search));
        }

        var count = await receipts.CountAsync(cancellationToken);
        var sorted = query.IsDescending
            ? receipts.OrderByDescending(receipt => receipt.CreatedAt).ThenByDescending(receipt => receipt.Id)
            : receipts.OrderBy(receipt => receipt.CreatedAt).ThenBy(receipt => receipt.Id);
        var items = await sorted
            .Skip((int)Math.Min((long)(query.PageNumber - 1) * query.PageSize, int.MaxValue))
            .Take(query.PageSize).ToListAsync(cancellationToken);
        return (items, count);
    }

    public Task<GoodsReceipt?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.GoodsReceipts.AsNoTracking()
            .Include(receipt => receipt.Supplier)
            .Include(receipt => receipt.CreatedByUser)
            .Include(receipt => receipt.Items).ThenInclude(item => item.Variant).ThenInclude(variant => variant.Product)
            .FirstOrDefaultAsync(receipt => receipt.Id == id, cancellationToken);

    public Task<GoodsReceipt?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken) =>
        // Khóa cập nhật cùng một phiếu trước khi đọc Items: sửa/hủy/hoàn thành không thể chạy chồng nhau.
        dbContext.GoodsReceipts
            .FromSqlInterpolated($"SELECT * FROM goods_receipts WITH (UPDLOCK, HOLDLOCK) WHERE id = {id}")
            .Include(receipt => receipt.Items)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<Supplier?> GetSupplierAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Suppliers.AsNoTracking().FirstOrDefaultAsync(supplier => supplier.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ProductVariant>> GetVariantsAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        await dbContext.ProductVariants.AsNoTracking().Where(variant => ids.Contains(variant.Id))
            .ToListAsync(cancellationToken);

    public Task<Inventory?> GetTrackedInventoryAsync(Guid variantId, CancellationToken cancellationToken) =>
        dbContext.Inventories
            .FromSqlInterpolated($"SELECT * FROM inventory WITH (UPDLOCK, HOLDLOCK) WHERE variant_id = {variantId}")
            .FirstOrDefaultAsync(cancellationToken);

    public Task AddInventoryAsync(Inventory inventory, CancellationToken cancellationToken) =>
        dbContext.Inventories.AddAsync(inventory, cancellationToken).AsTask();

    public Task AddInventoryTransactionsAsync(
        IEnumerable<InventoryTransaction> transactions, CancellationToken cancellationToken) =>
        dbContext.InventoryTransactions.AddRangeAsync(transactions, cancellationToken);

    public Task AddAsync(GoodsReceipt receipt, CancellationToken cancellationToken) =>
        dbContext.GoodsReceipts.AddAsync(receipt, cancellationToken).AsTask();

    public async Task ReplaceItemsAsync(
        GoodsReceipt receipt, IReadOnlyList<GoodsReceiptItem> items, CancellationToken cancellationToken)
    {
        // Giữ dòng có cùng VariantId để không vi phạm unique index khi thay thế danh sách.
        var desired = items.ToDictionary(item => item.VariantId);
        foreach (var existing in receipt.Items.ToArray())
        {
            if (desired.Remove(existing.VariantId, out var replacement))
            {
                existing.Quantity = replacement.Quantity;
                existing.UnitCost = replacement.UnitCost;
            }
            else
            {
                dbContext.GoodsReceiptItems.Remove(existing);
                receipt.Items.Remove(existing);
            }
        }

        foreach (var item in desired.Values)
        {
            item.GoodsReceiptId = receipt.Id;
            receipt.Items.Add(item);
            await dbContext.GoodsReceiptItems.AddAsync(item, cancellationToken);
        }
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new GoodsReceiptConflictException(
                "Tồn kho vừa thay đổi bởi yêu cầu khác. Vui lòng tải lại và thử lại.");
        }
        catch (DbUpdateException exception) when (
            exception.GetBaseException() is SqlException { Number: 2601 or 2627 })
        {
            throw new GoodsReceiptConflictException(
                "Mã phiếu hoặc dữ liệu nhập kho bị trùng. Vui lòng tải lại và thử lại.");
        }
    }
}
