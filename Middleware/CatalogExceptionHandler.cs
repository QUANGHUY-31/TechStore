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
        var (statusCode, title) = exception switch
        {
            CatalogConflictException => (StatusCodes.Status409Conflict, "Catalog conflict"),
            CatalogForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden"),
            CatalogNotFoundException => (StatusCodes.Status404NotFound, "Catalog resource not found"),
            _ => (0, string.Empty)
        };
        if (statusCode != 0)
        {
            logger.LogWarning(exception, "Handled catalog request failure: {Title}", title);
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
