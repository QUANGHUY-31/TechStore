using System.Text.Json;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Entities.Shipping;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Services.Interfaces;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Services.Implementations.Providers;

public sealed class ManualShippingProvider : IShippingProvider
{
    public string ProviderName => "MANUAL";

    public void ValidateCreateShipment(
        Shipment shipment,
        Order order,
        ShippingCreationOptions? options)
    {
    }

    public Task<ShippingCreationResult> CreateShipmentAsync(
        Shipment shipment,
        Order order,
        ShippingCreationOptions? options,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var trackingCode =
            $"TRACK-MANUAL-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}".ToUpperInvariant();
        return Task.FromResult(new ShippingCreationResult(
            trackingCode,
            trackingCode,
            null,
            shipment.ServiceCode,
            shipment.ShippingFee));
    }

    public Task<ShippingTrackingResult?> GetTrackingAsync(
        string trackingCode,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<ShippingTrackingResult?>(null);
    }

    public Task<ShippingCancelResult> CancelShipmentAsync(
        Shipment shipment,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(new ShippingCancelResult(Cancelled: true));
    }

    public Task<ShippingWebhookResult> ProcessWebhookAsync(
        JsonElement payload,
        CancellationToken cancellationToken) =>
        throw new ShippingBadRequestException(
            "Nhà vận chuyển MANUAL không tiếp nhận webhook.");
}
