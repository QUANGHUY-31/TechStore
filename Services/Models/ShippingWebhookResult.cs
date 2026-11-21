using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Services.Models;

public sealed record ShippingWebhookResult(
    string ProviderOrderCode,
    string? ClientOrderCode,
    string EventType,
    string ProviderStatus,
    string? Description,
    DateTime OccurredAt,
    ShipmentStatus? InternalStatus,
    decimal? ShippingFee = null);
