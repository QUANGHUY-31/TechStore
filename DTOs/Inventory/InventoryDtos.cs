using System.ComponentModel.DataAnnotations;
using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.DTOs.Inventory;

/// <summary>Tham số phân trang và lọc danh sách tồn kho.</summary>
public sealed record InventoryQueryFilter
{
    /// <summary>Số trang bắt đầu từ 1.</summary>
    [Range(1, int.MaxValue)]
    public int PageNumber { get; init; } = 1;

    /// <summary>Số bản ghi tối đa trên một trang.</summary>
    [Range(1, 100)]
    public int PageSize { get; init; } = 20;

    /// <summary>Từ khóa tìm theo tên sản phẩm hoặc SKU biến thể.</summary>
    [MaxLength(200)]
    public string? SearchTerm { get; init; }

    /// <summary>Chỉ lấy biến thể có tồn kho khả dụng chạm hoặc dưới ngưỡng.</summary>
    public bool IsLowStockOnly { get; init; }

    /// <summary>Trường sắp xếp được hỗ trợ: sku, productName, onHand, available, updatedAt.</summary>
    [MaxLength(40)]
    public string? SortBy { get; init; }

    /// <summary>Sắp xếp giảm dần nếu giá trị là true.</summary>
    public bool IsDescending { get; init; }
}

/// <summary>Thông tin điều chỉnh tồn kho sau khi kiểm kê.</summary>
public sealed record AdjustStockRequest
{
    /// <summary>Mã định danh biến thể cần điều chỉnh.</summary>
    [Required]
    public Guid VariantId { get; init; }

    /// <summary>Số lượng tồn thực tế sau kiểm kê, không được âm.</summary>
    [Range(0, int.MaxValue)]
    public int NewOnHand { get; init; }

    /// <summary>Lý do điều chỉnh để phục vụ kiểm tra và truy vết.</summary>
    [Required]
    [StringLength(1000, MinimumLength = 1)]
    public string Reason { get; init; } = string.Empty;
}

/// <summary>Ngưỡng cảnh báo tồn kho thấp cần cập nhật.</summary>
public sealed record UpdateLowStockThresholdRequest
{
    /// <summary>Ngưỡng cảnh báo tồn kho, không được âm.</summary>
    [Range(0, int.MaxValue)]
    public int LowStockThreshold { get; init; }
}

/// <summary>Thông tin tổng quan tồn kho của một biến thể.</summary>
public sealed record InventoryResponse(
    Guid VariantId,
    string Sku,
    string ProductName,
    int OnHand,
    int Reserved,
    int Available,
    int LowStockThreshold,
    bool IsLowStock,
    long Version,
    DateTimeOffset UpdatedAt);

/// <summary>Thông tin chi tiết tồn kho của một biến thể sản phẩm.</summary>
public sealed record InventoryDetailResponse(
    Guid VariantId,
    string Sku,
    string ProductName,
    string VariantName,
    int OnHand,
    int Reserved,
    int Available,
    int LowStockThreshold,
    bool IsLowStock,
    long Version,
    DateTimeOffset UpdatedAt);

/// <summary>Một biến động đã ghi nhận trong sổ giao dịch kho.</summary>
public sealed record InventoryTransactionResponse(
    Guid Id,
    Guid VariantId,
    string Sku,
    string ProductName,
    string Type,
    int OnHandDelta,
    int ReservedDelta,
    Guid? OrderId,
    Guid? GoodsReceiptId,
    Guid? CreatedByUserId,
    string? Note,
    DateTimeOffset CreatedAt);

/// <summary>Một lượt giữ chỗ hàng cho đơn hàng.</summary>
public sealed record InventoryReservationResponse(
    Guid Id,
    Guid OrderId,
    Guid OrderItemId,
    Guid VariantId,
    string Sku,
    string ProductName,
    int Quantity,
    string Status,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>Bộ lọc phân trang lịch sử biến động tồn kho.</summary>
public sealed record InventoryTransactionQueryFilter
{
    /// <summary>Số trang bắt đầu từ 1.</summary>
    [Range(1, int.MaxValue)]
    public int PageNumber { get; init; } = 1;

    /// <summary>Số bản ghi tối đa trên một trang.</summary>
    [Range(1, 100)]
    public int PageSize { get; init; } = 20;

    /// <summary>Lọc theo biến thể sản phẩm.</summary>
    public Guid? VariantId { get; init; }

    /// <summary>Lọc theo loại biến động kho.</summary>
    public InventoryTransactionType? Type { get; init; }

    /// <summary>Thời điểm bắt đầu lọc, bao gồm cả thời điểm này.</summary>
    public DateTimeOffset? FromDate { get; init; }

    /// <summary>Thời điểm kết thúc lọc, bao gồm cả thời điểm này.</summary>
    public DateTimeOffset? ToDate { get; init; }

    /// <summary>Lọc theo đơn hàng liên quan.</summary>
    public Guid? OrderId { get; init; }
}

/// <summary>Bộ lọc phân trang các lượt giữ chỗ tồn kho.</summary>
public sealed record InventoryReservationQueryFilter
{
    /// <summary>Số trang bắt đầu từ 1.</summary>
    [Range(1, int.MaxValue)]
    public int PageNumber { get; init; } = 1;

    /// <summary>Số bản ghi tối đa trên một trang.</summary>
    [Range(1, 100)]
    public int PageSize { get; init; } = 20;

    /// <summary>Lọc theo đơn hàng.</summary>
    public Guid? OrderId { get; init; }

    /// <summary>Lọc theo biến thể sản phẩm.</summary>
    public Guid? VariantId { get; init; }

    /// <summary>Lọc theo trạng thái giữ chỗ.</summary>
    public ReservationStatus? Status { get; init; }
}
