using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechStoreWebApi.DTOs.Dashboard;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Controllers;

[ApiController]
[Authorize(Roles = "OWNER,ADMIN")]
[Route("api/v1/dashboard")]
public sealed class DashboardController(IDashboardService dashboardService) : ControllerBase
{
    [HttpGet("overview")]
    [ProducesResponseType(typeof(DashboardOverviewResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DashboardOverviewResponse>> GetOverview(
        [FromQuery] DashboardDateRangeQuery query,
        CancellationToken cancellationToken) =>
        Ok(await dashboardService.GetOverviewAsync(query, cancellationToken));

    [HttpGet("revenue")]
    [ProducesResponseType(typeof(IReadOnlyList<RevenuePointResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<RevenuePointResponse>>> GetRevenue(
        [FromQuery] RevenueQuery query,
        CancellationToken cancellationToken) =>
        Ok(await dashboardService.GetRevenueAsync(query, cancellationToken));

    [HttpGet("products/top-selling")]
    [ProducesResponseType(typeof(IReadOnlyList<VariantSalesPerformanceResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<VariantSalesPerformanceResponse>>> GetTopSellingVariants(
        [FromQuery] ProductSalesQuery query,
        CancellationToken cancellationToken) =>
        Ok(await dashboardService.GetTopSellingVariantsAsync(query, cancellationToken));

    [HttpGet("products/least-selling")]
    [ProducesResponseType(typeof(IReadOnlyList<VariantSalesPerformanceResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<VariantSalesPerformanceResponse>>> GetLeastSellingVariants(
        [FromQuery] ProductSalesQuery query,
        CancellationToken cancellationToken) =>
        Ok(await dashboardService.GetLeastSellingVariantsAsync(query, cancellationToken));

    [HttpGet("orders/status-summary")]
    [ProducesResponseType(typeof(IReadOnlyList<OrderStatusSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<OrderStatusSummaryResponse>>> GetOrderStatusSummary(
        [FromQuery] DashboardDateRangeQuery query,
        CancellationToken cancellationToken) =>
        Ok(await dashboardService.GetOrderStatusSummaryAsync(query, cancellationToken));

    [HttpGet("categories/revenue")]
    [ProducesResponseType(typeof(IReadOnlyList<CategoryRevenueResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<CategoryRevenueResponse>>> GetCategoryRevenue(
        [FromQuery] DashboardDateRangeQuery query,
        CancellationToken cancellationToken) =>
        Ok(await dashboardService.GetCategoryRevenueAsync(query, cancellationToken));

    [HttpGet("brands/revenue")]
    [ProducesResponseType(typeof(IReadOnlyList<BrandRevenueResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<BrandRevenueResponse>>> GetBrandRevenue(
        [FromQuery] DashboardDateRangeQuery query,
        CancellationToken cancellationToken) =>
        Ok(await dashboardService.GetBrandRevenueAsync(query, cancellationToken));
}
