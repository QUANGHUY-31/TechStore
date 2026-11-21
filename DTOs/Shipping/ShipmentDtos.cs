using System.ComponentModel.DataAnnotations;

namespace TechStoreWebApi.DTOs.Shipping;

/// <summary>Thông tin cần thiết để tạo một vận đơn giao hàng.</summary>
public sealed record CreateShipmentRequest
{
    /// <summary>Mã đơn hàng cần giao.</summary>
    [Required]
    public Guid OrderId { get; init; }

    /// <summary>Đối tác vận chuyển, hiện hỗ trợ MANUAL.</summary>
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Provider { get; init; } = "MANUAL";

    /// <summary>GHN service_type_id tùy chọn; hệ thống tự chọn theo cân nặng nếu bỏ trống.</summary>
    [StringLength(100)]
    public string? ServiceCode { get; init; }

    /// <summary>Chiều dài kiện hàng (cm); GHN tự tính từ sản phẩm nếu bỏ trống cả ba kích thước.</summary>
    [Range(1, 200)]
    public int? ParcelLengthCm { get; init; }

    /// <summary>Chiều rộng kiện hàng (cm); GHN tự tính từ sản phẩm nếu bỏ trống cả ba kích thước.</summary>
    [Range(1, 200)]
    public int? ParcelWidthCm { get; init; }

    /// <summary>Chiều cao kiện hàng (cm); GHN tự tính từ sản phẩm nếu bỏ trống cả ba kích thước.</summary>
    [Range(1, 200)]
    public int? ParcelHeightCm { get; init; }

    /// <summary>Quy cách giao hàng theo các giá trị GHN hỗ trợ.</summary>
    [RegularExpression(
        "^(KHONGCHOXEMHANG|CHOXEMHANGKHONGTHU|CHOTHUHANG)$",
        ErrorMessage = "Quy cách giao hàng không hợp lệ.")]
    public string? RequiredNote { get; init; }
}

/// <summary>Thông tin cập nhật trạng thái và ghi chú vận đơn.</summary>
public sealed record UpdateShipmentStatusRequest
{
    /// <summary>Trạng thái vận đơn đích.</summary>
    [Required]
    [RegularExpression(
        "^(Created|ReadyForPickup|PickedUp|InTransit|Delivering|Delivered|DeliveryFailed|Returning|Returned|Cancelled)$",
        ErrorMessage = "Trạng thái vận đơn không hợp lệ.")]
    public string Status { get; init; } = string.Empty;

    /// <summary>Mã trạng thái do nhân viên hoặc đối tác cung cấp.</summary>
    [StringLength(100)]
    public string? ProviderStatus { get; init; }

    /// <summary>Mô tả sự kiện vận chuyển.</summary>
    [StringLength(2000)]
    public string? Description { get; init; }

    /// <summary>Thời điểm sự kiện xảy ra; mặc định là thời điểm tiếp nhận.</summary>
    public DateTimeOffset? OccurredAt { get; init; }
}

/// <summary>Thông tin một vận đơn giao hàng.</summary>
public sealed record ShipmentResponse(
    Guid Id,
    Guid OrderId,
    string Provider,
    string? ServiceCode,
    string? ProviderOrderCode,
    string? TrackingCode,
    decimal ShippingFee,
    string Status,
    DateTimeOffset? EstimatedDeliveryAt,
    DateTimeOffset? HandedOverAt,
    DateTimeOffset? DeliveredAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>Một sự kiện trên hành trình vận chuyển.</summary>
public sealed record ShipmentStatusHistoryResponse(
    string ProviderStatus,
    string InternalStatus,
    string? Description,
    DateTimeOffset OccurredAt,
    DateTimeOffset CreatedAt);

/// <summary>Chi tiết vận đơn gồm toàn bộ lịch sử hành trình.</summary>
public sealed record ShipmentDetailResponse(
    Guid Id,
    Guid OrderId,
    string OrderCode,
    string Provider,
    string? ServiceCode,
    string? ProviderOrderCode,
    string? TrackingCode,
    decimal ShippingFee,
    string Status,
    DateTimeOffset? EstimatedDeliveryAt,
    DateTimeOffset? HandedOverAt,
    DateTimeOffset? DeliveredAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<ShipmentStatusHistoryResponse> StatusHistories);

/// <summary>Thông tin tra cứu công khai bằng mã vận đơn.</summary>
public sealed record ShipmentTrackingResponse(
    string TrackingCode,
    string Provider,
    string Status,
    DateTimeOffset? EstimatedDeliveryAt,
    DateTimeOffset? HandedOverAt,
    DateTimeOffset? DeliveredAt,
    IReadOnlyList<ShipmentStatusHistoryResponse> StatusHistories);

/// <summary>Kết quả tiếp nhận callback trạng thái từ đối tác vận chuyển.</summary>
public sealed record ShipmentWebhookResponse(
    bool Accepted,
    bool Duplicate,
    bool Ignored,
    string Message);
