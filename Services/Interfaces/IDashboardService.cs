using TechStoreWebApi.DTOs.Dashboard;

namespace TechStoreWebApi.Services.Interfaces;

public interface IDashboardService
{
    Task<DashboardOverviewResponse> GetOverviewAsync(
        DashboardDateRangeQuery query, CancellationToken cancellationToken);

    Task<IReadOnlyList<RevenuePointResponse>> GetRevenueAsync(
        RevenueQuery query, CancellationToken cancellationToken);

    Task<IReadOnlyList<VariantSalesPerformanceResponse>> GetTopSellingVariantsAsync(
        ProductSalesQuery query, CancellationToken cancellationToken);

    Task<IReadOnlyList<VariantSalesPerformanceResponse>> GetLeastSellingVariantsAsync(
        ProductSalesQuery query, CancellationToken cancellationToken);

    Task<IReadOnlyList<OrderStatusSummaryResponse>> GetOrderStatusSummaryAsync(
        DashboardDateRangeQuery query, CancellationToken cancellationToken);

    Task<IReadOnlyList<CategoryRevenueResponse>> GetCategoryRevenueAsync(
        DashboardDateRangeQuery query, CancellationToken cancellationToken);

    Task<IReadOnlyList<BrandRevenueResponse>> GetBrandRevenueAsync(
        DashboardDateRangeQuery query, CancellationToken cancellationToken);
}
