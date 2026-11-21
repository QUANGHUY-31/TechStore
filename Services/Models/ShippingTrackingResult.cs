using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Services.Models;

public sealed record ShippingTrackingResult(
    string TrackingCode,
    string ProviderOrderCode,
    string ProviderStatus,
    string? Description,
    DateTime OccurredAt,
    ShipmentStatus? InternalStatus);
