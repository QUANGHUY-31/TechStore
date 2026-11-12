using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechStoreWebApi.DTOs.Address;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/addresses")]
public sealed class AddressesController(IAddressService addressService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AddressResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AddressResponse>>> List(
        CancellationToken cancellationToken) =>
        Ok(await addressService.ListAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(AddressResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AddressResponse>> GetById(
        Guid id, CancellationToken cancellationToken)
    {
        var address = await addressService.GetByIdAsync(id, cancellationToken);
        return address is null ? NotFound() : Ok(address);
    }

    [HttpPost]
    [ProducesResponseType(typeof(AddressResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AddressResponse>> Create(
        [FromBody] AddressRequest request, CancellationToken cancellationToken)
    {
        var address = await addressService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = address.Id }, address);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(AddressResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AddressResponse>> Update(
        Guid id, [FromBody] AddressRequest request, CancellationToken cancellationToken)
    {
        var address = await addressService.UpdateAsync(id, request, cancellationToken);
        return address is null ? NotFound() : Ok(address);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await addressService.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
