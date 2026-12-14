using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Services.Interfaces;

using TechStoreWebApi.Helpers;

namespace TechStoreWebApi.Controllers;

[ApiController]
[Route("api/v1/variant-specifications")]
public sealed class VariantSpecificationsController(
    IVariantSpecificationService variantSpecificationService) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(PagedResult<VariantSpecificationResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<VariantSpecificationResponse>>> GetAll(
        [FromQuery] PagedQuery query,
        [FromQuery] Guid? variantId,
        CancellationToken cancellationToken,
        [FromQuery] bool includeHidden = false)
    {
        if (includeHidden)
        {
            if (User.Identity?.IsAuthenticated != true) return Unauthorized();
            if (!User.CanReadCatalog()) return Forbid();
        }
        return Ok(await variantSpecificationService.ListAsync(query, variantId, cancellationToken, admin: includeHidden));
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(VariantSpecificationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VariantSpecificationResponse>> GetById(
        Guid id, CancellationToken cancellationToken)
    {
        var specification = await variantSpecificationService.GetByIdAsync(id, cancellationToken);
        return specification is null ? NotFound() : Ok(specification);
    }

    [Authorize(Roles = "OWNER,ADMIN")]
    [HttpPost]
    [ProducesResponseType(typeof(VariantSpecificationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VariantSpecificationResponse>> Create(
        [FromBody] CreateVariantSpecificationRequest request, CancellationToken cancellationToken)
    {
        var specification = await variantSpecificationService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = specification.Id }, specification);
    }

    [Authorize(Roles = "OWNER,ADMIN")]
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(VariantSpecificationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VariantSpecificationResponse>> Update(
        Guid id, [FromBody] UpdateVariantSpecificationRequest request, CancellationToken cancellationToken)
    {
        var specification = await variantSpecificationService.UpdateAsync(
            id, request, cancellationToken);
        return specification is null ? NotFound() : Ok(specification);
    }

    [Authorize(Roles = "OWNER,ADMIN")]
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await variantSpecificationService.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
