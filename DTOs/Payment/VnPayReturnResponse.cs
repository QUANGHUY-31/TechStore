namespace TechStoreWebApi.DTOs.Payment;

/// <summary>Kết quả hiển thị sau khi trình duyệt quay về từ VNPAY.</summary>
public sealed record VnPayReturnResponse(
    bool SignatureValid,
    string? PaymentStatus,
    string Message);
