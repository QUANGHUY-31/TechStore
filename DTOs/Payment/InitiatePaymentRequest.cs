using System.ComponentModel.DataAnnotations;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.DTOs.Payment;

/// <summary>Thông tin phương thức cần dùng để thanh toán một đơn hàng.</summary>
public sealed record InitiatePaymentRequest
{
    /// <summary>Mã đơn hàng cần thanh toán.</summary>
    [Required]
    public Guid OrderId { get; init; }

    /// <summary>Phương thức thanh toán COD hoặc Online.</summary>
    [Required, EnumDataType(typeof(PaymentMethod))]
    public required PaymentMethod Method { get; init; }
}
