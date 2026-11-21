using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechStoreWebApi.DTOs.Location;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Controllers;

[ApiController]
[Route("api/v1/locations")]
[AllowAnonymous]
public sealed class LocationsController(ILocationService locationService) : ControllerBase
{
    [HttpGet("provinces")]
    [ProducesResponseType(typeof(IReadOnlyList<LocationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IReadOnlyList<LocationResponse>>> GetProvinces(
        CancellationToken cancellationToken) =>
        Ok(await locationService.GetProvincesAsync(cancellationToken));

    [HttpGet("districts")]
    [ProducesResponseType(typeof(IReadOnlyList<LocationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IReadOnlyList<LocationResponse>>> GetDistricts(
        [FromQuery] int provinceId,
        CancellationToken cancellationToken) =>
        Ok(await locationService.GetDistrictsAsync(provinceId, cancellationToken));

    [HttpGet("wards")]
    [ProducesResponseType(typeof(IReadOnlyList<LocationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IReadOnlyList<LocationResponse>>> GetWards(
        [FromQuery] int districtId,
        CancellationToken cancellationToken) =>
        Ok(await locationService.GetWardsAsync(districtId, cancellationToken));
}
