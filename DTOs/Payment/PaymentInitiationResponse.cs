namespace TechStoreWebApi.DTOs.Payment;

/// <summary>Kết quả khởi tạo giao dịch và thông tin chuyển tới cổng thanh toán.</summary>
public sealed record PaymentInitiationResponse(
    PaymentResponse Payment,
    string? PaymentUrl,
    string Message);
