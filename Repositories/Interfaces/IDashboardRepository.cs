using TechStoreWebApi.Models.Enums;

namespace TechStoreWebApi.Repositories.Interfaces;

public sealed record DashboardOverviewData(
    decimal TotalRevenue,
    int TotalPaidOrders,
    int PendingProcessingOrders,
    int ShippingOrders,
    int NewCustomersCount,
    int LowStockVariantsCount,
    int PendingReturnsCount,
    int DraftGoodsReceiptsCount);

public sealed record RevenuePeriodData(
    int Year,
    int Month,
    int Day,
    decimal Revenue,
    int OrderCount,
    int ItemsSold);

public sealed record VariantSalesData(
    Guid VariantId,
    Guid ProductId,
    string Sku,
    string ProductName,
    string VariantName,
    decimal SellingPrice,
    int QuantitySold,
    decimal Revenue,
    int AvailableStock);

public sealed record OrderStatusSummaryData(
    OrderStatus Status,
    int OrderCount,
    decimal TotalAmount);

public sealed record CatalogRevenueData(
    Guid Id,
    string Name,
    int QuantitySold,
    decimal Revenue);

public interface IDashboardRepository
{
    Task<DashboardOverviewData> GetOverviewAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken);

    Task<IReadOnlyList<RevenuePeriodData>> GetRevenueAsync(
        DateTime fromUtc, DateTime toUtc, string groupBy,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<VariantSalesData>> GetTopSellingVariantsAsync(
        DateTime fromUtc, DateTime toUtc, int limit,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<VariantSalesData>> GetLeastSellingVariantsAsync(
        DateTime fromUtc, DateTime toUtc, int limit,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<OrderStatusSummaryData>> GetOrderStatusSummaryAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken);

    Task<IReadOnlyList<CatalogRevenueData>> GetCategoryRevenueAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken);

    Task<IReadOnlyList<CatalogRevenueData>> GetBrandRevenueAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken);
}
