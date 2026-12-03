using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechStoreWebApi.DTOs.Common;
using TechStoreWebApi.DTOs.User;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Controllers;

[ApiController]
[Authorize(Roles = "OWNER,ADMIN")]
[Route("api/v1/users")]
public sealed class UsersController(IUserService userService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<UserAdminResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<UserAdminResponse>>> List(
        [FromQuery] PagedQuery query,
        [FromQuery] UserQueryFilter filter,
        CancellationToken cancellationToken) =>
        Ok(await userService.ListAsync(query, filter, cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(UserDetailAdminResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDetailAdminResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken) =>
        Ok(await userService.GetByIdAsync(id, cancellationToken));

    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(UserAdminResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserAdminResponse>> UpdateStatus(
        Guid id,
        [FromBody] UpdateUserStatusRequest request,
        CancellationToken cancellationToken) =>
        Ok(await userService.UpdateStatusAsync(id, request, cancellationToken));

    [HttpPut("{id:guid}/roles")]
    [ProducesResponseType(typeof(UserAdminResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserAdminResponse>> UpdateRoles(
        Guid id,
        [FromBody] UpdateUserRolesRequest request,
        CancellationToken cancellationToken) =>
        Ok(await userService.UpdateRolesAsync(id, request, cancellationToken));
}
