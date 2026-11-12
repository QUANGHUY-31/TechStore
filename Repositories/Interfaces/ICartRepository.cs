using TechStoreWebApi.Models.Entities.Cart;
using TechStoreWebApi.Models.Entities.Catalog;

namespace TechStoreWebApi.Repositories.Interfaces;

public interface ICartRepository
{
    Task<TResult> ExecuteInSerializableTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken);

    Task<Cart?> GetActiveCartForReadAsync(Guid userId, CancellationToken cancellationToken);
    Task<Cart?> GetActiveCartTrackedAsync(Guid userId, CancellationToken cancellationToken);
    Task<ProductVariant?> GetVariantForCartAsync(Guid variantId, CancellationToken cancellationToken);
    Task<CartItem?> GetTrackedItemAsync(
        Guid cartId, Guid variantId, CancellationToken cancellationToken);
    Task AddCartAsync(Cart cart, CancellationToken cancellationToken);
    Task AddItemAsync(CartItem item, CancellationToken cancellationToken);
    void RemoveItem(CartItem item);
    void RemoveItems(IEnumerable<CartItem> items);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
