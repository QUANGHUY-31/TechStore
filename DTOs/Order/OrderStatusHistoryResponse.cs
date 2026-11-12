namespace TechStoreWebApi.DTOs.Order;

/// <summary>Lịch sử thay đổi trạng thái của đơn hàng.</summary>
public sealed record OrderStatusHistoryResponse(
    string? FromStatus,
    string ToStatus,
    Guid? ChangedByUserId,
    string Source,
    string? Note,
    DateTimeOffset CreatedAt);
