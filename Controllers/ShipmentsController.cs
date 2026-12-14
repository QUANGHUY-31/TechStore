using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Shipping;
using TechStoreWebApi.Services.Interfaces;

using TechStoreWebApi.Helpers;

namespace TechStoreWebApi.Controllers;

[ApiController]
[Route("api/v1/shipments")]
public sealed class ShipmentsController(IShipmentService shipmentService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = StaffAccess.WarehouseRoles + ",SHIPPER")]
    [ProducesResponseType(typeof(ShipmentDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ShipmentDetailResponse>> Create(
        [FromBody] CreateShipmentRequest request,
        CancellationToken cancellationToken)
    {
        var shipment = await shipmentService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(
            nameof(GetById),
            new { id = shipment.Id },
            shipment);
    }

    [HttpGet]
    [Authorize(Roles = StaffAccess.WarehouseRoles + ",SHIPPER")]
    [ProducesResponseType(typeof(PagedResult<ShipmentDetailResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<ShipmentDetailResponse>>> ListAll(
        [FromQuery] PagedQuery query,
        [FromQuery] string? status,
        CancellationToken cancellationToken) =>
        Ok(await shipmentService.ListAllAsync(query, status, cancellationToken));

    [HttpGet("order/{orderId:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyList<ShipmentDetailResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ShipmentDetailResponse>>> GetForOrder(
        Guid orderId,
        CancellationToken cancellationToken) =>
        Ok(await shipmentService.GetForOrderAsync(orderId, cancellationToken));

    [HttpGet("{id:guid}")]
    [Authorize]
    [ProducesResponseType(typeof(ShipmentDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ShipmentDetailResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken) =>
        Ok(await shipmentService.GetByIdAsync(id, cancellationToken));

    [HttpGet("tracking/{trackingCode}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ShipmentTrackingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ShipmentTrackingResponse>> GetTracking(
        string trackingCode,
        CancellationToken cancellationToken) =>
        Ok(await shipmentService.GetTrackingAsync(trackingCode, cancellationToken));

    [HttpPut("{id:guid}/status")]
    [Authorize(Roles = "OWNER,ADMIN,SHIPPER")]
    [ProducesResponseType(typeof(ShipmentDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ShipmentDetailResponse>> UpdateStatus(
        Guid id,
        [FromBody] UpdateShipmentStatusRequest request,
        CancellationToken cancellationToken) =>
        Ok(await shipmentService.UpdateStatusAsync(id, request, cancellationToken));

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = "OWNER,ADMIN")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Cancel(
        Guid id,
        CancellationToken cancellationToken)
    {
        await shipmentService.CancelAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("webhook/{provider}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ShipmentWebhookResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ShipmentWebhookResponse>> Webhook(
        string provider,
        [FromBody] JsonElement payload,
        CancellationToken cancellationToken) =>
        Ok(await shipmentService.ProcessWebhookAsync(
            provider, payload, cancellationToken));
}
