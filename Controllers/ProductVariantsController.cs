using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Services.Interfaces;

using TechStoreWebApi.Helpers;

namespace TechStoreWebApi.Controllers;

[ApiController]
[Route("api/v1/product-variants")]
public sealed class ProductVariantsController(IProductVariantService productVariantService) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(PagedResult<ProductVariantResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ProductVariantResponse>>> GetAll(
        [FromQuery] PagedQuery query,
        [FromQuery] Guid? productId,
        [FromQuery] string? status,
        CancellationToken cancellationToken,
        [FromQuery] bool includeHidden = false)
    {
        if (includeHidden)
        {
            if (User.Identity?.IsAuthenticated != true) return Unauthorized();
            if (!User.CanReadCatalog()) return Forbid();
        }
        return Ok(await productVariantService.ListAsync(query, productId, status, cancellationToken, admin: includeHidden));
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ProductVariantResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductVariantResponse>> GetById(
        Guid id, CancellationToken cancellationToken)
    {
        var variant = await productVariantService.GetByIdAsync(id, cancellationToken);
        return variant is null ? NotFound() : Ok(variant);
    }

    [Authorize(Roles = "OWNER,ADMIN")]
    [HttpPost]
    [ProducesResponseType(typeof(ProductVariantResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProductVariantResponse>> Create(
        [FromBody] CreateProductVariantRequest request, CancellationToken cancellationToken)
    {
        var variant = await productVariantService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = variant.Id }, variant);
    }

    [Authorize(Roles = "OWNER,ADMIN")]
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ProductVariantResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProductVariantResponse>> Update(
        Guid id, [FromBody] UpdateProductVariantRequest request, CancellationToken cancellationToken)
    {
        var variant = await productVariantService.UpdateAsync(id, request, cancellationToken);
        return variant is null ? NotFound() : Ok(variant);
    }

    [Authorize(Roles = "OWNER,ADMIN")]
    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(ProductVariantResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductVariantResponse>> UpdateStatus(
        Guid id, [FromBody] UpdateProductVariantStatusRequest request, CancellationToken cancellationToken)
    {
        var variant = await productVariantService.UpdateStatusAsync(id, request.Status, cancellationToken);
        return variant is null ? NotFound() : Ok(variant);
    }

    [Authorize(Roles = "OWNER,ADMIN")]
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await productVariantService.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
