using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using System.Security;
using TechStoreWebApi.Models.Exceptions;

namespace TechStoreWebApi.Middleware;

public sealed class InventoryExceptionHandler(ILogger<InventoryExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title) = exception switch
        {
            InventoryBadRequestException => (StatusCodes.Status400BadRequest, "Invalid inventory request"),
            InventoryConflictException => (StatusCodes.Status409Conflict, "Inventory conflict"),
            InventoryNotFoundException => (StatusCodes.Status404NotFound, "Inventory not found"),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            SecurityException => (StatusCodes.Status403Forbidden, "Forbidden"),
            _ => (0, string.Empty)
        };
        if (statusCode == 0)
        {
            return false;
        }

        logger.LogWarning(exception, "Handled inventory request failure: {Title}", title);
        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = exception.Message,
            Instance = httpContext.Request.Path
        }, cancellationToken);
        return true;
    }
}
