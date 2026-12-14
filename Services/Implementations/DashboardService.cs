using System.Globalization;
using TechStoreWebApi.DTOs.Dashboard;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Repositories.Interfaces;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Services.Implementations;

public sealed class DashboardService(IDashboardRepository repository)
    : IDashboardService
{
    public async Task<DashboardOverviewResponse> GetOverviewAsync(
        DashboardDateRangeQuery query,
        CancellationToken cancellationToken)
    {
        var (fromUtc, toUtc) = ResolveDateRange(query.FromDate, query.ToDate);
        var data = await repository.GetOverviewAsync(
            fromUtc, toUtc, cancellationToken);
        var averageOrderValue = data.TotalPaidOrders == 0
            ? 0
            : data.TotalRevenue / data.TotalPaidOrders;
        return new DashboardOverviewResponse(
            data.TotalRevenue,
            data.TotalPaidOrders,
            averageOrderValue,
            data.PendingProcessingOrders,
            data.ShippingOrders,
            data.NewCustomersCount,
            data.LowStockVariantsCount,
            data.PendingReturnsCount,
            data.DraftGoodsReceiptsCount);
    }

    public async Task<IReadOnlyList<RevenuePointResponse>> GetRevenueAsync(
        RevenueQuery query,
        CancellationToken cancellationToken)
    {
        var groupBy = query.GroupBy.Trim().ToLowerInvariant();
        if (groupBy is not ("day" or "month" or "year"))
        {
            throw new DashboardBadRequestException(
                "GroupBy chỉ chấp nhận day, month hoặc year.");
        }

        var (fromUtc, toUtc) = ResolveDateRange(query.FromDate, query.ToDate);
        var data = await repository.GetRevenueAsync(
            fromUtc, toUtc, groupBy, cancellationToken);
        return data.Select(point => new RevenuePointResponse(
                FormatPeriod(point.Year, point.Month, point.Day, groupBy),
                point.Revenue,
                point.OrderCount,
                point.ItemsSold))
            .ToArray();
    }

    public async Task<IReadOnlyList<VariantSalesPerformanceResponse>> GetTopSellingVariantsAsync(
        ProductSalesQuery query,
        CancellationToken cancellationToken)
    {
        ValidateLimit(query.Limit);
        var (fromUtc, toUtc) = ResolveDateRange(query.FromDate, query.ToDate);
        var data = await repository.GetTopSellingVariantsAsync(
            fromUtc, toUtc, query.Limit, cancellationToken);
        return data.Select(ToVariantResponse).ToArray();
    }

    public async Task<IReadOnlyList<VariantSalesPerformanceResponse>> GetLeastSellingVariantsAsync(
        ProductSalesQuery query,
        CancellationToken cancellationToken)
    {
        ValidateLimit(query.Limit);
        var (fromUtc, toUtc) = ResolveDateRange(query.FromDate, query.ToDate);
        var data = await repository.GetLeastSellingVariantsAsync(
            fromUtc, toUtc, query.Limit, cancellationToken);
        return data.Select(ToVariantResponse).ToArray();
    }

    public async Task<IReadOnlyList<OrderStatusSummaryResponse>> GetOrderStatusSummaryAsync(
        DashboardDateRangeQuery query,
        CancellationToken cancellationToken)
    {
        var (fromUtc, toUtc) = ResolveDateRange(query.FromDate, query.ToDate);
        var data = await repository.GetOrderStatusSummaryAsync(
            fromUtc, toUtc, cancellationToken);
        var totalOrders = data.Sum(summary => summary.OrderCount);
        return data.Select(summary => new OrderStatusSummaryResponse(
                summary.Status.ToString(),
                summary.OrderCount,
                summary.TotalAmount,
                totalOrders == 0
                    ? 0
                    : Math.Round(summary.OrderCount * 100m / totalOrders, 2)))
            .ToArray();
    }

    public async Task<IReadOnlyList<CategoryRevenueResponse>> GetCategoryRevenueAsync(
        DashboardDateRangeQuery query,
        CancellationToken cancellationToken)
    {
        var (fromUtc, toUtc) = ResolveDateRange(query.FromDate, query.ToDate);
        var data = await repository.GetCategoryRevenueAsync(
            fromUtc, toUtc, cancellationToken);
        var totalRevenue = data.Sum(category => category.Revenue);
        return data.Select(category => new CategoryRevenueResponse(
                category.Id,
                category.Name,
                category.QuantitySold,
                category.Revenue,
                CalculatePercentage(category.Revenue, totalRevenue)))
            .ToArray();
    }

    public async Task<IReadOnlyList<BrandRevenueResponse>> GetBrandRevenueAsync(
        DashboardDateRangeQuery query,
        CancellationToken cancellationToken)
    {
        var (fromUtc, toUtc) = ResolveDateRange(query.FromDate, query.ToDate);
        var data = await repository.GetBrandRevenueAsync(
            fromUtc, toUtc, cancellationToken);
        var totalRevenue = data.Sum(brand => brand.Revenue);
        return data.Select(brand => new BrandRevenueResponse(
                brand.Id,
                brand.Name,
                brand.QuantitySold,
                brand.Revenue,
                CalculatePercentage(brand.Revenue, totalRevenue)))
            .ToArray();
    }

    private static (DateTime FromUtc, DateTime ToUtc) ResolveDateRange(
        DateTimeOffset? fromDate,
        DateTimeOffset? toDate)
    {
        if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
        {
            throw new DashboardBadRequestException(
                "FromDate không được lớn hơn ToDate.");
        }

        if (!fromDate.HasValue && !toDate.HasValue)
        {
            var now = DateTime.UtcNow;
            return (now.AddDays(-30), now);
        }

        return (
            fromDate?.UtcDateTime ?? DateTime.MinValue,
            toDate?.UtcDateTime ?? DateTime.MaxValue);
    }

    private static void ValidateLimit(int limit)
    {
        if (limit is < 1 or > 50)
        {
            throw new DashboardBadRequestException(
                "Limit phải nằm trong khoảng từ 1 đến 50.");
        }
    }

    private static decimal CalculatePercentage(decimal amount, decimal total) =>
        total == 0 ? 0 : Math.Round(amount * 100m / total, 2);

    private static string FormatPeriod(int year, int month, int day, string groupBy) =>
        groupBy switch
        {
            "day" => new DateOnly(year, month, day)
                .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            "month" => new DateOnly(year, month, 1)
                .ToString("yyyy-MM", CultureInfo.InvariantCulture),
            _ => year.ToString("0000", CultureInfo.InvariantCulture)
        };

    private static VariantSalesPerformanceResponse ToVariantResponse(
        VariantSalesData variant) =>
        new(
            variant.VariantId,
            variant.ProductId,
            variant.Sku,
            variant.ProductName,
            variant.VariantName,
            variant.SellingPrice,
            variant.QuantitySold,
            variant.Revenue,
            variant.AvailableStock);
}
