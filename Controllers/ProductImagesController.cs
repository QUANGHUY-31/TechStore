using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Services.Interfaces;

using TechStoreWebApi.Helpers;

namespace TechStoreWebApi.Controllers;

[ApiController]
[Route("api/v1/product-images")]
public sealed class ProductImagesController(IProductImageService productImageService) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(PagedResult<ProductImageResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ProductImageResponse>>> GetAll(
        [FromQuery] PagedQuery query,
        [FromQuery] Guid? productId,
        [FromQuery] Guid? variantId,
        CancellationToken cancellationToken,
        [FromQuery] bool includeHidden = false)
    {
        if (includeHidden)
        {
            if (User.Identity?.IsAuthenticated != true) return Unauthorized();
            if (!User.CanReadCatalog()) return Forbid();
        }
        return Ok(await productImageService.ListAsync(query, productId, variantId, cancellationToken, admin: includeHidden));
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ProductImageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductImageResponse>> GetById(
        Guid id, CancellationToken cancellationToken)
    {
        var image = await productImageService.GetByIdAsync(id, cancellationToken);
        return image is null ? NotFound() : Ok(image);
    }

    [Authorize(Roles = "OWNER,ADMIN")]
    [HttpPost]
    [ProducesResponseType(typeof(ProductImageResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProductImageResponse>> Create(
        [FromBody] CreateProductImageRequest request, CancellationToken cancellationToken)
    {
        var image = await productImageService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = image.Id }, image);
    }

    [Authorize(Roles = "OWNER,ADMIN")]
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ProductImageResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductImageResponse>> Upload(
        [FromForm] UploadProductImageRequest request,
        CancellationToken cancellationToken)
    {
        var image = await productImageService.UploadAndCreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = image.Id }, image);
    }

    [Authorize(Roles = "OWNER,ADMIN")]
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ProductImageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductImageResponse>> Update(
        Guid id, [FromBody] UpdateProductImageRequest request, CancellationToken cancellationToken)
    {
        var image = await productImageService.UpdateAsync(id, request, cancellationToken);
        return image is null ? NotFound() : Ok(image);
    }

    [Authorize(Roles = "OWNER,ADMIN")]
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await productImageService.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
