using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.Supplier;
using TechStoreWebApi.Services.Interfaces;

using TechStoreWebApi.Helpers;

namespace TechStoreWebApi.Controllers;

[ApiController]
[Route("api/v1/goods-receipts")]
[Authorize(Roles = StaffAccess.WarehouseRoles)]
public sealed class GoodsReceiptsController(IGoodsReceiptService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<GoodsReceiptResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<GoodsReceiptResponse>>> GetAll(
        [FromQuery] PagedQuery query, [FromQuery] GoodsReceiptQueryFilter filter,
        CancellationToken cancellationToken) =>
        Ok(await service.ListAsync(query, filter, cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(GoodsReceiptDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GoodsReceiptDetailResponse>> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(await service.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [ProducesResponseType(typeof(GoodsReceiptDetailResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<GoodsReceiptDetailResponse>> Create(
        [FromBody] CreateGoodsReceiptRequest request, CancellationToken cancellationToken)
    {
        var receipt = await service.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = receipt.Id }, receipt);
    }

    [Authorize(Roles = "OWNER,ADMIN")]
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(GoodsReceiptDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<GoodsReceiptDetailResponse>> Update(
        Guid id, [FromBody] UpdateGoodsReceiptRequest request, CancellationToken cancellationToken) =>
        Ok(await service.UpdateAsync(id, request, cancellationToken));

    [Authorize(Roles = "OWNER,ADMIN")]
    [HttpPost("{id:guid}/complete")]
    [ProducesResponseType(typeof(GoodsReceiptDetailResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<GoodsReceiptDetailResponse>> Complete(Guid id, CancellationToken cancellationToken) =>
        Ok(await service.CompleteAsync(id, cancellationToken));

    [Authorize(Roles = "OWNER,ADMIN")]
    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await service.CancelAsync(id, cancellationToken);
        return NoContent();
    }
}
