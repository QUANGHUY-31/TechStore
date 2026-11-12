using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TechStoreWebApi.Data;
using TechStoreWebApi.Models.Entities.Cart;
using TechStoreWebApi.Models.Entities.Catalog;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;

namespace TechStoreWebApi.Repositories.Implementations;

public sealed class CartRepository(AppDbContext dbContext) : ICartRepository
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

    public Task<Cart?> GetActiveCartForReadAsync(
        Guid userId, CancellationToken cancellationToken) =>
        dbContext.Carts.AsNoTracking()
            .Where(cart => cart.UserId == userId && cart.Status == "ACTIVE")
            .Include(cart => cart.Items)
                .ThenInclude(item => item.Variant)
                    .ThenInclude(variant => variant.Product)
                        .ThenInclude(product => product.Images.Where(image => image.IsPrimary))
            .Include(cart => cart.Items)
                .ThenInclude(item => item.Variant)
                    .ThenInclude(variant => variant.Images.Where(image => image.IsPrimary))
            .Include(cart => cart.Items)
                .ThenInclude(item => item.Variant)
                    .ThenInclude(variant => variant.Inventory)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<Cart?> GetActiveCartTrackedAsync(
        Guid userId, CancellationToken cancellationToken) =>
        dbContext.Carts
            .Where(cart => cart.UserId == userId && cart.Status == "ACTIVE")
            .Include(cart => cart.Items)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<ProductVariant?> GetVariantForCartAsync(
        Guid variantId, CancellationToken cancellationToken) =>
        dbContext.ProductVariants.AsNoTracking()
            .Where(variant => variant.Id == variantId)
            .Include(variant => variant.Product)
            .Include(variant => variant.Inventory)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<CartItem?> GetTrackedItemAsync(
        Guid cartId, Guid variantId, CancellationToken cancellationToken) =>
        dbContext.CartItems.FirstOrDefaultAsync(
            item => item.CartId == cartId && item.VariantId == variantId,
            cancellationToken);

    public Task AddCartAsync(Cart cart, CancellationToken cancellationToken) =>
        dbContext.Carts.AddAsync(cart, cancellationToken).AsTask();

    public Task AddItemAsync(CartItem item, CancellationToken cancellationToken) =>
        dbContext.CartItems.AddAsync(item, cancellationToken).AsTask();

    public void RemoveItem(CartItem item) => dbContext.CartItems.Remove(item);

    public void RemoveItems(IEnumerable<CartItem> items) => dbContext.CartItems.RemoveRange(items);

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (
            exception.GetBaseException() is SqlException { Number: 2601 or 2627 })
        {
            throw new CartConflictException(
                "Giỏ hàng vừa được cập nhật bởi một yêu cầu khác. Vui lòng thử lại.");
        }
    }
}
