namespace TechStoreWebApi.Services.Models;

public sealed record ShippingCreationResult(
    string? ProviderOrderCode,
    string? TrackingCode,
    DateTime? EstimatedDeliveryAt,
    string? ServiceCode = null,
    decimal? ShippingFee = null);
