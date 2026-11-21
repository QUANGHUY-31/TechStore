using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Order;

namespace TechStoreWebApi.Services.Interfaces;

public interface IOrderService
{
    Task<ShippingFeeQuoteResponse> QuoteShippingFeeAsync(
        CheckoutRequest request, CancellationToken cancellationToken);
    Task<OrderDetailResponse> CheckoutAsync(
        CheckoutRequest request, CancellationToken cancellationToken);
    Task<PagedResult<OrderResponse>> ListMyOrdersAsync(
        PagedQuery query, string? status, CancellationToken cancellationToken);
    Task<PagedResult<OrderResponse>> ListAllAsync(
        PagedQuery query, string? status, CancellationToken cancellationToken);
    Task<OrderDetailResponse?> GetByIdAsync(
        Guid id, CancellationToken cancellationToken);
    Task CancelAsync(
        Guid id, CancelOrderRequest request, CancellationToken cancellationToken);
    Task<OrderDetailResponse> UpdateStatusAsync(
        Guid id, UpdateOrderStatusRequest request, CancellationToken cancellationToken);
    Task<int> ExpirePendingOrdersAsync(CancellationToken cancellationToken);
}
