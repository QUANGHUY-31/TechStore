namespace TechStoreWebApi.Services.Models;

public sealed record PaymentWebhookResult(
    string PaymentReference,
    string ProviderEventId,
    string EventType,
    string? ProviderTransactionId,
    string Status,
    decimal Amount,
    bool SignatureValid);
