using System.ComponentModel.DataAnnotations;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.DTOs.Supplier;

/// <summary>Thông tin tạo phiếu nhập kho ở trạng thái Draft.</summary>
public sealed record CreateGoodsReceiptRequest
{
    /// <summary>Mã nhà cung cấp đang hoạt động.</summary>
    [Required]
    public required Guid SupplierId { get; init; }

    /// <summary>Ghi chú của phiếu nhập kho.</summary>
    public string? Note { get; init; }

    /// <summary>Danh sách hàng nhập, không được trùng biến thể.</summary>
    [Required, MinLength(1)]
    public required IReadOnlyList<GoodsReceiptItemRequest> Items { get; init; }
}

/// <summary>Thông tin thay thế phiếu nhập kho khi còn Draft.</summary>
public sealed record UpdateGoodsReceiptRequest
{
    /// <summary>Mã nhà cung cấp đang hoạt động.</summary>
    [Required]
    public required Guid SupplierId { get; init; }

    /// <summary>Ghi chú thay thế; bỏ trống để xóa ghi chú.</summary>
    public string? Note { get; init; }

    /// <summary>Toàn bộ danh sách hàng nhập thay thế.</summary>
    [Required, MinLength(1)]
    public required IReadOnlyList<GoodsReceiptItemRequest> Items { get; init; }
}

/// <summary>Một dòng hàng nhập kho.</summary>
public sealed record GoodsReceiptItemRequest
{
    /// <summary>Mã biến thể đang hoạt động.</summary>
    [Required]
    public required Guid VariantId { get; init; }

    /// <summary>Số lượng nhập, phải lớn hơn không.</summary>
    [Range(1, int.MaxValue)]
    public required int Quantity { get; init; }

    /// <summary>Đơn giá không âm; làm tròn 2 chữ số thập phân, điểm giữa làm tròn lên.</summary>
    public required decimal UnitCost { get; init; }
}

/// <summary>Bộ lọc phiếu nhập kho, sử dụng cùng PagedQuery.</summary>
public sealed record GoodsReceiptQueryFilter : IValidatableObject
{
    /// <summary>Lọc theo nhà cung cấp.</summary>
    public Guid? SupplierId { get; init; }

    /// <summary>Trạng thái Draft, Completed hoặc Cancelled.</summary>
    [EnumDataType(typeof(GoodsReceiptStatus))]
    public GoodsReceiptStatus? Status { get; init; }

    /// <summary>Thời điểm tạo từ mốc này, bao gồm mốc; quy đổi về UTC.</summary>
    public DateTimeOffset? FromDate { get; init; }

    /// <summary>Thời điểm tạo đến mốc này, bao gồm mốc; quy đổi về UTC.</summary>
    public DateTimeOffset? ToDate { get; init; }

    /// <summary>Kiểm tra thứ tự hai mốc thời gian.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (FromDate.HasValue && ToDate.HasValue && FromDate > ToDate)
        {
            yield return new ValidationResult("Thời điểm bắt đầu không được lớn hơn thời điểm kết thúc.",
                [nameof(FromDate), nameof(ToDate)]);
        }
    }
}

/// <summary>Thông tin tóm tắt phiếu nhập kho.</summary>
public sealed record GoodsReceiptResponse(
    Guid Id, string ReceiptCode, Guid SupplierId, string SupplierName,
    Guid CreatedByUserId, string Status, string? Note,
    DateTimeOffset? ReceivedAt, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

/// <summary>Chi tiết phiếu nhập kho, nhà cung cấp, người tạo và hàng nhập.</summary>
public sealed record GoodsReceiptDetailResponse(
    Guid Id, string ReceiptCode, SupplierResponse Supplier,
    Guid CreatedByUserId, string CreatedByUserName, string Status, string? Note,
    DateTimeOffset? ReceivedAt, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt,
    IReadOnlyList<GoodsReceiptItemResponse> Items);

/// <summary>Chi tiết hàng nhập với thành tiền từ đơn giá đã làm tròn.</summary>
public sealed record GoodsReceiptItemResponse(
    Guid Id, Guid VariantId, string Sku, string VariantName, string ProductName,
    int Quantity, decimal UnitCost, decimal LineTotal);
