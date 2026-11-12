namespace TechStoreWebApi.DTOs.Payment;

/// <summary>Kết quả tiếp nhận callback từ cổng thanh toán.</summary>
public sealed record PaymentWebhookResponse(
    bool Accepted,
    string ProcessingStatus,
    string Message);
