using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Controllers;

[ApiController]
[Route("api/v1/brands")]
public sealed class BrandsController(IBrandService brandService) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<BrandResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<BrandResponse>>> GetAll(
        [FromQuery] PagedQuery query, CancellationToken cancellationToken) =>
        Ok(await brandService.ListAsync(query, cancellationToken));

    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(BrandResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BrandResponse>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var brand = await brandService.GetByIdAsync(id, cancellationToken);
        return brand is null ? NotFound() : Ok(brand);
    }

    [Authorize(Roles = "OWNER,ADMIN")]
    [HttpPost]
    [ProducesResponseType(typeof(BrandResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BrandResponse>> Create(
        [FromBody] CreateBrandRequest request, CancellationToken cancellationToken)
    {
        var brand = await brandService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = brand.Id }, brand);
    }

    [Authorize(Roles = "OWNER,ADMIN")]
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(BrandResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BrandResponse>> Update(
        Guid id, [FromBody] UpdateBrandRequest request, CancellationToken cancellationToken)
    {
        var brand = await brandService.UpdateAsync(id, request, cancellationToken);
        return brand is null ? NotFound() : Ok(brand);
    }

    [Authorize(Roles = "OWNER,ADMIN")]
    [HttpPost("logo")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(BrandLogoUploadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<BrandLogoUploadResponse>> UploadLogo(
        [FromForm] UploadBrandLogoRequest request, CancellationToken cancellationToken) =>
        Ok(await brandService.UploadLogoAsync(request, cancellationToken));

    [Authorize(Roles = "OWNER,ADMIN")]
    [HttpPost("{id:guid}/logo")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(BrandResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BrandResponse>> UploadLogoForBrand(
        Guid id, [FromForm] UploadBrandLogoRequest request, CancellationToken cancellationToken)
    {
        var brand = await brandService.UploadLogoAsync(id, request, cancellationToken);
        return brand is null ? NotFound() : Ok(brand);
    }

    [Authorize(Roles = "OWNER,ADMIN")]
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await brandService.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
