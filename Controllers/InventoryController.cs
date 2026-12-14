using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Inventory;
using TechStoreWebApi.Services.Interfaces;

using TechStoreWebApi.Helpers;

namespace TechStoreWebApi.Controllers;

[ApiController]
[Route("api/v1/inventory")]
[Authorize(Roles = StaffAccess.WarehouseRoles)]
public sealed class InventoryController(IInventoryService inventoryService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<InventoryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<InventoryResponse>>> List(
        [FromQuery] InventoryQueryFilter filter,
        CancellationToken cancellationToken) =>
        Ok(await inventoryService.ListAsync(filter, cancellationToken));

    [HttpGet("low-stock")]
    [ProducesResponseType(typeof(PagedResult<InventoryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<InventoryResponse>>> ListLowStock(
        [FromQuery] InventoryQueryFilter filter,
        CancellationToken cancellationToken) =>
        Ok(await inventoryService.ListLowStockAsync(filter, cancellationToken));

    [HttpGet("{variantId:guid}")]
    [ProducesResponseType(typeof(InventoryDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InventoryDetailResponse>> GetByVariantId(
        Guid variantId,
        CancellationToken cancellationToken) =>
        Ok(await inventoryService.GetByVariantIdAsync(variantId, cancellationToken));

    [Authorize(Roles = "OWNER,ADMIN")]
    [HttpPost("adjust")]
    [ProducesResponseType(typeof(InventoryDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InventoryDetailResponse>> AdjustStock(
        [FromBody] AdjustStockRequest request,
        CancellationToken cancellationToken) =>
        Ok(await inventoryService.AdjustStockAsync(request, cancellationToken));

    [HttpPut("{variantId:guid}/low-stock-threshold")]
    [ProducesResponseType(typeof(InventoryDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InventoryDetailResponse>> UpdateLowStockThreshold(
        Guid variantId,
        [FromBody] UpdateLowStockThresholdRequest request,
        CancellationToken cancellationToken) =>
        Ok(await inventoryService.UpdateLowStockThresholdAsync(
            variantId, request, cancellationToken));

    [HttpGet("transactions")]
    [ProducesResponseType(typeof(PagedResult<InventoryTransactionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<InventoryTransactionResponse>>> ListTransactions(
        [FromQuery] InventoryTransactionQueryFilter filter,
        CancellationToken cancellationToken) =>
        Ok(await inventoryService.ListTransactionsAsync(filter, cancellationToken));

    [HttpGet("reservations")]
    [ProducesResponseType(typeof(PagedResult<InventoryReservationResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<InventoryReservationResponse>>> ListReservations(
        [FromQuery] InventoryReservationQueryFilter filter,
        CancellationToken cancellationToken) =>
        Ok(await inventoryService.ListReservationsAsync(filter, cancellationToken));
}
