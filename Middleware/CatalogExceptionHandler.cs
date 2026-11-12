using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TechStoreWebApi.Models.Exceptions;

namespace TechStoreWebApi.Middleware;

public sealed class CatalogExceptionHandler(ILogger<CatalogExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is CatalogConflictException conflict)
        {
            logger.LogWarning(conflict, "Catalog request conflict.");
            httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
            await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Catalog conflict",
                Detail = conflict.Message,
                Instance = httpContext.Request.Path
            }, cancellationToken);
            return true;
        }

        if (exception is ArgumentException argument)
        {
            logger.LogWarning(argument, "Catalog request validation failed.");
            var key = string.IsNullOrWhiteSpace(argument.ParamName)
                ? "request"
                : argument.ParamName;
            var details = new ValidationProblemDetails(
                new Dictionary<string, string[]> { [key] = [argument.Message] })
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Catalog request validation failed",
                Instance = httpContext.Request.Path
            };
            httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            await httpContext.Response.WriteAsJsonAsync(details, cancellationToken);
            return true;
        }

        return false;
    }
}
