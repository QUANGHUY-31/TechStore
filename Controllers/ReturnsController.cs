using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Return;
using TechStoreWebApi.Services.Interfaces;

using TechStoreWebApi.Helpers;

namespace TechStoreWebApi.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/returns")]
public sealed class ReturnsController(IReturnService returnService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ReturnDetailResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReturnDetailResponse>> Create(
        [FromBody] CreateReturnRequest request,
        CancellationToken cancellationToken)
    {
        var returnRequest = await returnService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(
            nameof(GetById), new { id = returnRequest.Id }, returnRequest);
    }

    [HttpGet("my-returns")]
    [ProducesResponseType(typeof(PagedResult<ReturnResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<ReturnResponse>>> ListMyReturns(
        [FromQuery] PagedQuery query,
        [FromQuery] string? status,
        CancellationToken cancellationToken) =>
        Ok(await returnService.ListMyReturnsAsync(query, status, cancellationToken));

    [Authorize(Roles = StaffAccess.WarehouseRoles)]
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ReturnResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<ReturnResponse>>> ListAll(
        [FromQuery] PagedQuery query,
        [FromQuery] ReturnQueryFilter filter,
        CancellationToken cancellationToken) =>
        Ok(await returnService.ListAllAsync(query, filter, cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ReturnDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReturnDetailResponse>> GetById(
        Guid id, CancellationToken cancellationToken) =>
        Ok(await returnService.GetByIdAsync(id, cancellationToken));

    [Authorize(Roles = "OWNER,ADMIN")]
    [HttpPost("{id:guid}/approve")]
    [ProducesResponseType(typeof(ReturnDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReturnDetailResponse>> Approve(
        Guid id, CancellationToken cancellationToken) =>
        Ok(await returnService.ApproveAsync(id, cancellationToken));

    [Authorize(Roles = "OWNER,ADMIN")]
    [HttpPost("{id:guid}/reject")]
    [ProducesResponseType(typeof(ReturnDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReturnDetailResponse>> Reject(
        Guid id,
        [FromBody] RejectReturnRequest request,
        CancellationToken cancellationToken) =>
        Ok(await returnService.RejectAsync(id, request, cancellationToken));

    [Authorize(Roles = StaffAccess.WarehouseRoles)]
    [HttpPost("{id:guid}/mark-returning")]
    [ProducesResponseType(typeof(ReturnDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReturnDetailResponse>> MarkReturning(
        Guid id, CancellationToken cancellationToken) =>
        Ok(await returnService.MarkReturningAsync(id, cancellationToken));

    [Authorize(Roles = StaffAccess.WarehouseRoles)]
    [HttpPost("{id:guid}/receive")]
    [ProducesResponseType(typeof(ReturnDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReturnDetailResponse>> Receive(
        Guid id,
        [FromBody] ReceiveReturnRequest request,
        CancellationToken cancellationToken) =>
        Ok(await returnService.ReceiveAsync(id, request, cancellationToken));

    [Authorize(Roles = "OWNER,ADMIN")]
    [HttpPost("{id:guid}/complete")]
    [ProducesResponseType(typeof(ReturnDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReturnDetailResponse>> Complete(
        Guid id, CancellationToken cancellationToken) =>
        Ok(await returnService.CompleteAsync(id, cancellationToken));
}
