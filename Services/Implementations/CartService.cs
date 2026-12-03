using TechStoreWebApi.DTOs.Cart;
using TechStoreWebApi.Models.Entities.Cart;
using TechStoreWebApi.Models.Entities.Catalog;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Services.Implementations;

public sealed class CartService(
    ICartRepository repository,
    ICurrentUserService currentUserService) : ICartService
{
    public Task<CartResponse> GetCurrentAsync(CancellationToken cancellationToken) =>
        InTransactionAsync(async ct =>
        {
            var userId = RequireUserId();
            await GetOrCreateActiveCartAsync(userId, ct);
            var cart = await repository.GetActiveCartForReadAsync(userId, ct)
                ?? throw new InvalidOperationException("Không thể tải giỏ hàng vừa tạo.");
            return ToResponse(cart);
        }, cancellationToken);

    public Task<CartResponse> AddItemAsync(
        AddToCartRequest request, CancellationToken cancellationToken) =>
        InTransactionAsync(async ct =>
        {
            if (request.Quantity <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(request.Quantity), "Số lượng phải lớn hơn không.");
            }

            var userId = RequireUserId();
            var cart = await GetOrCreateActiveCartAsync(userId, ct);
            var variant = await GetActiveVariantAsync(request.VariantId, ct);
            var item = await repository.GetTrackedItemAsync(cart.Id, variant.Id, ct);
            var newQuantity = item is null
                ? request.Quantity
                : GetCombinedQuantity(item.Quantity, request.Quantity);

            ValidateAvailableStock(variant, newQuantity);
            var now = DateTime.UtcNow;
            if (item is null)
            {
                await repository.AddItemAsync(new CartItem
                {
                    Id = Guid.NewGuid(),
                    CartId = cart.Id,
                    VariantId = variant.Id,
                    Quantity = newQuantity,
                    CreatedAt = now,
                    UpdatedAt = now
                }, ct);
            }
            else
            {
                item.Quantity = newQuantity;
                item.UpdatedAt = now;
            }

            cart.UpdatedAt = now;
            await repository.SaveChangesAsync(ct);
            return await LoadResponseAsync(userId, ct);
        }, cancellationToken);

    public Task<CartResponse?> UpdateItemQuantityAsync(
        Guid variantId, int quantity, CancellationToken cancellationToken) =>
        InTransactionAsync(async ct =>
        {
            if (quantity < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(quantity), "Số lượng không được nhỏ hơn không.");
            }

            var userId = RequireUserId();
            var cart = await GetOrCreateActiveCartAsync(userId, ct);
            var item = await repository.GetTrackedItemAsync(cart.Id, variantId, ct)
                ?? throw new KeyNotFoundException("Không tìm thấy sản phẩm trong giỏ hàng.");

            var now = DateTime.UtcNow;
            if (quantity == 0)
            {
                repository.RemoveItem(item);
                cart.UpdatedAt = now;
                await repository.SaveChangesAsync(ct);
                return null;
            }

            var variant = await GetActiveVariantAsync(variantId, ct);
            ValidateAvailableStock(variant, quantity);
            item.Quantity = quantity;
            item.UpdatedAt = now;
            cart.UpdatedAt = now;
            await repository.SaveChangesAsync(ct);
            return await LoadResponseAsync(userId, ct);
        }, cancellationToken);

    public Task RemoveItemAsync(Guid variantId, CancellationToken cancellationToken) =>
        InTransactionAsync(async ct =>
        {
            var userId = RequireUserId();
            var cart = await GetOrCreateActiveCartAsync(userId, ct);
            var item = await repository.GetTrackedItemAsync(cart.Id, variantId, ct);
            if (item is null)
            {
                throw new KeyNotFoundException("Không tìm thấy sản phẩm trong giỏ hàng.");
            }

            repository.RemoveItem(item);
            cart.UpdatedAt = DateTime.UtcNow;
            await repository.SaveChangesAsync(ct);
            return true;
        }, cancellationToken);

    public Task ClearAsync(CancellationToken cancellationToken) =>
        InTransactionAsync(async ct =>
        {
            var userId = RequireUserId();
            var cart = await GetOrCreateActiveCartAsync(userId, ct);
            if (cart.Items.Count > 0)
            {
                repository.RemoveItems(cart.Items);
            }

            cart.UpdatedAt = DateTime.UtcNow;
            await repository.SaveChangesAsync(ct);
            return true;
        }, cancellationToken);

    private async Task<Cart> GetOrCreateActiveCartAsync(
        Guid userId, CancellationToken cancellationToken)
    {
        var cart = await repository.GetActiveCartTrackedAsync(userId, cancellationToken);
        if (cart is not null)
        {
            return cart;
        }

        var now = DateTime.UtcNow;
        cart = new Cart
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Status = "ACTIVE",
            CreatedAt = now,
            UpdatedAt = now
        };
        await repository.AddCartAsync(cart, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
        return cart;
    }

    private async Task<ProductVariant> GetActiveVariantAsync(
        Guid variantId, CancellationToken cancellationToken)
    {
        var variant = await repository.GetVariantForCartAsync(variantId, cancellationToken);
        if (variant is null || variant.Status != "ACTIVE")
        {
            throw new KeyNotFoundException(
                "Không tìm thấy biến thể sản phẩm đang hoạt động.");
        }

        if (variant.Product.Status != "ACTIVE")
        {
            throw new KeyNotFoundException(
                "Sản phẩm đã ngừng kinh doanh.");
        }

        return variant;
    }

    private async Task<CartResponse> LoadResponseAsync(
        Guid userId, CancellationToken cancellationToken)
    {
        var cart = await repository.GetActiveCartForReadAsync(userId, cancellationToken)
            ?? throw new InvalidOperationException("Không thể tải giỏ hàng hiện tại.");
        return ToResponse(cart);
    }

    private async Task<TResult> InTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken)
    {
        _ = RequireUserId();
        return await repository.ExecuteInSerializableTransactionAsync(
            operation, cancellationToken);
    }

    private Guid RequireUserId() =>
        currentUserService.UserId
        ?? throw new UnauthorizedAccessException("Không xác định được người dùng hiện tại.");

    private static int GetCombinedQuantity(int existingQuantity, int addedQuantity)
    {
        try
        {
            return checked(existingQuantity + addedQuantity);
        }
        catch (OverflowException)
        {
            throw new CartConflictException("Tổng số lượng sản phẩm vượt quá giới hạn cho phép.");
        }
    }

    private static void ValidateAvailableStock(ProductVariant variant, int quantity)
    {
        var available = variant.Inventory?.Available ?? 0;
        if (quantity > available)
        {
            throw new CartConflictException(
                $"Số lượng yêu cầu vượt quá tồn kho khả dụng ({available}).");
        }
    }

    private static CartResponse ToResponse(Cart cart)
    {
        var items = cart.Items.Select(item =>
        {
            var variant = item.Variant;
            var imageUrl = variant.Images
                .OrderBy(image => image.SortOrder)
                .Select(image => image.ImageUrl)
                .FirstOrDefault()
                ?? variant.Product.Images
                    .OrderBy(image => image.SortOrder)
                    .Select(image => image.ImageUrl)
                    .FirstOrDefault();

            return new CartItemResponse(
                item.Id,
                variant.Id,
                variant.Sku,
                variant.Product.Name,
                variant.VariantName,
                imageUrl,
                variant.Price,
                item.Quantity,
                variant.Price * item.Quantity,
                AsUtcOffset(item.CreatedAt),
                AsUtcOffset(item.UpdatedAt));
        }).ToArray();

        return new CartResponse(
            cart.Id,
            items,
            items.Sum(item => item.Quantity),
            items.Sum(item => item.LineTotal),
            AsUtcOffset(cart.CreatedAt),
            AsUtcOffset(cart.UpdatedAt));
    }

    private static DateTimeOffset AsUtcOffset(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
