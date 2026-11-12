namespace TechStoreWebApi.DTOs.Payment;

/// <summary>Chi tiết giao dịch thanh toán kèm lịch sử sự kiện.</summary>
public sealed record PaymentDetailResponse(
    PaymentResponse Payment,
    IReadOnlyList<PaymentEventResponse> Events);
