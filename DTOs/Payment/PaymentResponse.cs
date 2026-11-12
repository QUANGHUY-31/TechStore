namespace TechStoreWebApi.DTOs.Payment;

/// <summary>Thông tin một giao dịch thanh toán.</summary>
public sealed record PaymentResponse(
    Guid Id,
    Guid OrderId,
    string Method,
    string Provider,
    string Status,
    decimal Amount,
    string PaymentReference,
    string? ProviderTransactionId,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset? PaidAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
