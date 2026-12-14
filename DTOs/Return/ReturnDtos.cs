using System.ComponentModel.DataAnnotations;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.DTOs.Return;

/// <summary>Yêu cầu tạo phiếu trả hàng cho một đơn hàng.</summary>
public sealed record CreateReturnRequest
{
    /// <summary>Mã đơn hàng cần yêu cầu trả.</summary>
    [Required]
    public Guid OrderId { get; init; }

    /// <summary>Lý do khách hàng yêu cầu trả hàng.</summary>
    [Required, MinLength(1)]
    public required string Reason { get; init; }

    /// <summary>Các sản phẩm và số lượng cần trả; phải có ít nhất một dòng.</summary>
    [Required, MinLength(1)]
    public required IReadOnlyList<CreateReturnItemRequest> Items { get; init; }
}

/// <summary>Một dòng sản phẩm trong yêu cầu trả hàng.</summary>
public sealed record CreateReturnItemRequest
{
    /// <summary>Mã dòng sản phẩm thuộc đơn hàng.</summary>
    [Required]
    public Guid OrderItemId { get; init; }

    /// <summary>Số lượng khách hàng muốn trả.</summary>
    [Range(1, int.MaxValue)]
    public int Quantity { get; init; }

    /// <summary>Tình trạng sản phẩm do khách hàng khai báo.</summary>
    [Required, StringLength(50, MinimumLength = 1)]
    public required string Condition { get; init; }

    /// <summary>Ghi chú thêm của khách hàng cho dòng sản phẩm.</summary>
    public string? Note { get; init; }
}

/// <summary>Bộ lọc danh sách phiếu trả hàng dành cho quản trị viên.</summary>
public sealed record ReturnQueryFilter
{
    /// <summary>Lọc theo trạng thái phiếu trả hàng.</summary>
    public ReturnStatus? Status { get; init; }

    /// <summary>Lọc theo mã đơn hàng.</summary>
    public Guid? OrderId { get; init; }

    /// <summary>Lọc từ thời điểm yêu cầu, tính theo UTC offset được gửi lên.</summary>
    public DateTimeOffset? FromDate { get; init; }

    /// <summary>Lọc đến thời điểm yêu cầu, tính theo UTC offset được gửi lên.</summary>
    public DateTimeOffset? ToDate { get; init; }
}

/// <summary>Lý do quản trị viên từ chối yêu cầu trả hàng.</summary>
public sealed record RejectReturnRequest
{
    /// <summary>Lý do từ chối; có thể bỏ trống.</summary>
    public string? RejectionReason { get; init; }
}

/// <summary>Thông tin kiểm tra thực tế của một dòng hàng được nhận trả.</summary>
public sealed record ReceiveReturnItemRequest
{
    /// <summary>Mã dòng hàng trong phiếu trả.</summary>
    [Required]
    public Guid ReturnItemId { get; init; }

    /// <summary>Tình trạng thực tế của sản phẩm khi kho nhận hàng.</summary>
    [Required, StringLength(50, MinimumLength = 1)]
    public required string Condition { get; init; }

    /// <summary>Số lượng thực tế được nhập lại kho.</summary>
    [Range(0, int.MaxValue)]
    public int RestockQuantity { get; init; }

    /// <summary>Ghi chú kiểm tra của nhân viên kho.</summary>
    public string? Note { get; init; }
}

/// <summary>Danh sách kiểm tra các dòng hàng khi nhận phiếu trả.</summary>
public sealed record ReceiveReturnRequest
{
    /// <summary>Thông tin kiểm tra cho từng dòng hàng trong phiếu.</summary>
    [Required, MinLength(1)]
    public required IReadOnlyList<ReceiveReturnItemRequest> Items { get; init; }
}

/// <summary>Thông tin tóm tắt một phiếu trả hàng.</summary>
public sealed record ReturnResponse(
    Guid Id,
    Guid OrderId,
    string OrderCode,
    Guid RequestedByUserId,
    string CustomerName,
    string CustomerEmail,
    string Status,
    string Reason,
    string? RejectionReason,
    DateTimeOffset RequestedAt,
    DateTimeOffset? ApprovedAt,
    DateTimeOffset? ReceivedAt,
    DateTimeOffset? CompletedAt,
    int ItemCount);

/// <summary>Thông tin một dòng sản phẩm trong phiếu trả hàng.</summary>
public sealed record ReturnItemResponse(
    Guid Id,
    Guid OrderItemId,
    string Sku,
    string ProductName,
    string VariantName,
    decimal UnitPrice,
    int Quantity,
    string Condition,
    int RestockQuantity,
    string? Note);

/// <summary>Chi tiết phiếu trả hàng kèm các dòng sản phẩm.</summary>
public sealed record ReturnDetailResponse(
    Guid Id,
    Guid OrderId,
    string OrderCode,
    Guid RequestedByUserId,
    string CustomerName,
    string CustomerEmail,
    string Status,
    string Reason,
    string? RejectionReason,
    Guid? ApprovedByUserId,
    DateTimeOffset RequestedAt,
    DateTimeOffset? ApprovedAt,
    DateTimeOffset? ReceivedAt,
    DateTimeOffset? CompletedAt,
    IReadOnlyList<ReturnItemResponse> Items);
