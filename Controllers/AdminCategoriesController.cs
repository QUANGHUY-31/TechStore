using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TechStoreWebApi.DTOs.Catalog;
using TechStoreWebApi.Services.Interfaces;

namespace TechStoreWebApi.Controllers;

[ApiController]
[Authorize(Roles = "OWNER,ADMIN")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[Route("api/v1/admin/categories")]
public sealed class AdminCategoriesController(ICategoryService service) : ControllerBase
{
    [HttpGet("tree")]
    [ProducesResponseType(typeof(IReadOnlyList<CategoryTreeNode>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CategoryTreeNode>>> GetTree(CancellationToken ct) =>
        Ok(await service.GetTreeAsync(ct, admin: true));

    [HttpGet("{id:guid}/breadcrumb")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(IReadOnlyList<CategoryBreadcrumbItem>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CategoryBreadcrumbItem>>> GetBreadcrumb(Guid id, CancellationToken ct)
    {
        var breadcrumb = await service.GetBreadcrumbAsync(id, ct, admin: true);
        return breadcrumb is null ? NotFound() : Ok(breadcrumb);
    }
}
