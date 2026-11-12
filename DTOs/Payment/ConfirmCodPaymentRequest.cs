using System.ComponentModel.DataAnnotations;

namespace TechStoreWebApi.DTOs.Payment;

/// <summary>Thông tin ghi nhận việc thu tiền mặt khi giao hàng.</summary>
public sealed record ConfirmCodPaymentRequest
{
    /// <summary>Ghi chú tùy chọn về lần xác nhận thu tiền.</summary>
    [StringLength(1000)]
    public string? Note { get; init; }
}
