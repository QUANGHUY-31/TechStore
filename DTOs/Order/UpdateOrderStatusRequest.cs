using System.ComponentModel.DataAnnotations;

namespace TechStoreWebApi.DTOs.Order;

/// <summary>Trạng thái đích và ghi chú khi quản trị viên cập nhật đơn hàng.</summary>
public sealed record UpdateOrderStatusRequest
{
    /// <summary>Tên trạng thái đích trong luồng trạng thái đơn hàng.</summary>
    [Required, RegularExpression(
        "^(Confirmed|Packing|ReadyToShip|Shipped|Delivered|Completed|DeliveryFailed|Returning|Returned)$")]
    public required string Status { get; init; }

    /// <summary>Ghi chú cho lần chuyển trạng thái.</summary>
    [StringLength(2000)]
    public string? Note { get; init; }
}
