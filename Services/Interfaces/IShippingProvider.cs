using System.Text.Json;
using TechStoreWebApi.Models.Entities.Order;
using TechStoreWebApi.Models.Entities.Shipping;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Services.Interfaces;

public interface IShippingProvider
{
    string ProviderName { get; }

    void ValidateCreateShipment(
        Shipment shipment,
        Order order,
        ShippingCreationOptions? options);

    Task<ShippingCreationResult> CreateShipmentAsync(
        Shipment shipment,
        Order order,
        ShippingCreationOptions? options,
        CancellationToken cancellationToken);

    Task<ShippingTrackingResult?> GetTrackingAsync(
        string trackingCode,
        CancellationToken cancellationToken);

    Task<ShippingCancelResult> CancelShipmentAsync(
        Shipment shipment,
        CancellationToken cancellationToken);

    Task<ShippingWebhookResult> ProcessWebhookAsync(
        JsonElement payload,
        CancellationToken cancellationToken);
}
