using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Supplier;
using TechStoreWebApi.Models.Entities.Catalog;
using TechStoreWebApi.Models.Entities.Inventory;
using TechStoreWebApi.Models.Entities.Supplier;

namespace TechStoreWebApi.Repositories.Interfaces;

public interface IGoodsReceiptRepository
{
    Task<TResult> ExecuteInSerializableTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation, CancellationToken cancellationToken);
    Task<(IReadOnlyList<GoodsReceipt> Items, int TotalCount)> ListAsync(
        PagedQuery query, GoodsReceiptQueryFilter filter, CancellationToken cancellationToken);
    Task<GoodsReceipt?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<GoodsReceipt?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<Supplier?> GetSupplierAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<ProductVariant>> GetVariantsAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);
    Task<Inventory?> GetTrackedInventoryAsync(Guid variantId, CancellationToken cancellationToken);
    Task AddInventoryAsync(Inventory inventory, CancellationToken cancellationToken);
    Task AddInventoryTransactionsAsync(IEnumerable<InventoryTransaction> transactions, CancellationToken cancellationToken);
    Task AddAsync(GoodsReceipt receipt, CancellationToken cancellationToken);
    Task ReplaceItemsAsync(GoodsReceipt receipt, IReadOnlyList<GoodsReceiptItem> items, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
