using System.ComponentModel.DataAnnotations;

namespace TechStoreWebApi.DTOs.Order;

/// <summary>Lý do khách hàng hoặc quản trị viên yêu cầu hủy đơn hàng.</summary>
public sealed record CancelOrderRequest
{
    /// <summary>Lý do hủy đơn hàng.</summary>
    [Required, StringLength(1000, MinimumLength = 1)]
    public required string CancelReason { get; init; }
}
