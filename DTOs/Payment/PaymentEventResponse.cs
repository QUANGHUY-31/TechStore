namespace TechStoreWebApi.DTOs.Payment;

/// <summary>Một sự kiện bất biến nhận được từ cổng thanh toán.</summary>
public sealed record PaymentEventResponse(
    string ProviderEventId,
    string EventType,
    bool SignatureValid,
    string ProcessingStatus,
    string? PayloadJson,
    DateTimeOffset ReceivedAt,
    DateTimeOffset? ProcessedAt);
