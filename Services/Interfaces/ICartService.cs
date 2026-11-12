using TechStoreWebApi.DTOs.Cart;

namespace TechStoreWebApi.Services.Interfaces;

public interface ICartService
{
    Task<CartResponse> GetCurrentAsync(CancellationToken cancellationToken);
    Task<CartResponse> AddItemAsync(
        AddToCartRequest request, CancellationToken cancellationToken);
    Task<CartResponse?> UpdateItemQuantityAsync(
        Guid variantId, int quantity, CancellationToken cancellationToken);
    Task RemoveItemAsync(Guid variantId, CancellationToken cancellationToken);
    Task ClearAsync(CancellationToken cancellationToken);
}
