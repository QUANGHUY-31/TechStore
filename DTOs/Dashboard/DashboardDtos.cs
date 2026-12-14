using System.ComponentModel.DataAnnotations;

namespace TechStoreWebApi.DTOs.Dashboard;

/// <summary>Bộ lọc ngày dùng chung cho các báo cáo quản trị.</summary>
public sealed record DashboardDateRangeQuery : IValidatableObject
{
    /// <summary>Thời điểm bắt đầu, bao gồm cả thời điểm này.</summary>
    public DateTimeOffset? FromDate { get; init; }

    /// <summary>Thời điểm kết thúc, bao gồm cả thời điểm này.</summary>
    public DateTimeOffset? ToDate { get; init; }

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (FromDate.HasValue && ToDate.HasValue && FromDate.Value > ToDate.Value)
        {
            yield return new ValidationResult(
                "FromDate không được lớn hơn ToDate.",
                [nameof(FromDate), nameof(ToDate)]);
        }
    }
}

/// <summary>Bộ lọc biểu đồ doanh thu theo ngày, tháng hoặc năm.</summary>
public sealed record RevenueQuery : IValidatableObject
{
    /// <summary>Thời điểm bắt đầu, bao gồm cả thời điểm này.</summary>
    public DateTimeOffset? FromDate { get; init; }

    /// <summary>Thời điểm kết thúc, bao gồm cả thời điểm này.</summary>
    public DateTimeOffset? ToDate { get; init; }

    /// <summary>Đơn vị gom nhóm: day, month hoặc year; mặc định là day.</summary>
    public string GroupBy { get; init; } = "day";

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (FromDate.HasValue && ToDate.HasValue && FromDate.Value > ToDate.Value)
        {
            yield return new ValidationResult(
                "FromDate không được lớn hơn ToDate.",
                [nameof(FromDate), nameof(ToDate)]);
        }

        if (!string.Equals(GroupBy, "day", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(GroupBy, "month", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(GroupBy, "year", StringComparison.OrdinalIgnoreCase))
        {
            yield return new ValidationResult(
                "GroupBy chỉ chấp nhận day, month hoặc year.",
                [nameof(GroupBy)]);
        }
    }
}

/// <summary>Bộ lọc khoảng thời gian và số lượng biến thể trong bảng xếp hạng.</summary>
public sealed record ProductSalesQuery : IValidatableObject
{
    /// <summary>Thời điểm bắt đầu, bao gồm cả thời điểm này.</summary>
    public DateTimeOffset? FromDate { get; init; }

    /// <summary>Thời điểm kết thúc, bao gồm cả thời điểm này.</summary>
    public DateTimeOffset? ToDate { get; init; }

    /// <summary>Số biến thể tối đa cần trả về, từ 1 đến 50.</summary>
    [Range(1, 50)]
    public int Limit { get; init; } = 10;

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (FromDate.HasValue && ToDate.HasValue && FromDate.Value > ToDate.Value)
        {
            yield return new ValidationResult(
                "FromDate không được lớn hơn ToDate.",
                [nameof(FromDate), nameof(ToDate)]);
        }
    }
}

/// <summary>Tổng quan các chỉ số chính của cửa hàng.</summary>
public sealed record DashboardOverviewResponse(
    decimal TotalRevenue,
    int TotalPaidOrders,
    decimal AverageOrderValue,
    int PendingProcessingOrders,
    int ShippingOrders,
    int NewCustomersCount,
    int LowStockVariantsCount,
    int PendingReturnsCount,
    int DraftGoodsReceiptsCount);

/// <summary>Một điểm dữ liệu doanh thu theo kỳ.</summary>
public sealed record RevenuePointResponse(
    string Period,
    decimal Revenue,
    int OrderCount,
    int ItemsSold);

/// <summary>Hiệu suất bán hàng của một biến thể sản phẩm.</summary>
public sealed record VariantSalesPerformanceResponse(
    Guid VariantId,
    Guid ProductId,
    string Sku,
    string ProductName,
    string VariantName,
    decimal SellingPrice,
    int QuantitySold,
    decimal Revenue,
    int AvailableStock);

/// <summary>Tổng hợp đơn hàng theo trạng thái.</summary>
public sealed record OrderStatusSummaryResponse(
    string Status,
    int OrderCount,
    decimal TotalAmount,
    decimal Percentage);

/// <summary>Doanh thu và số lượng bán theo danh mục.</summary>
public sealed record CategoryRevenueResponse(
    Guid Id,
    string Name,
    int QuantitySold,
    decimal Revenue,
    decimal Percentage);

/// <summary>Doanh thu và số lượng bán theo thương hiệu.</summary>
public sealed record BrandRevenueResponse(
    Guid Id,
    string Name,
    int QuantitySold,
    decimal Revenue,
    decimal Percentage);
