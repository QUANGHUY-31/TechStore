using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TechStoreWebApi.Models.Exceptions;

namespace TechStoreWebApi.Middleware;

public sealed class ReturnExceptionHandler(ILogger<ReturnExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title) = exception switch
        {
            ReturnBadRequestException => (StatusCodes.Status400BadRequest, "Invalid return request"),
            ReturnNotFoundException => (StatusCodes.Status404NotFound, "Return not found"),
            ReturnConflictException => (StatusCodes.Status409Conflict, "Return conflict"),
            ReturnForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden"),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            _ => (0, string.Empty)
        };
        if (statusCode == 0)
        {
            return false;
        }

        logger.LogWarning(exception, "Handled return request failure: {Title}", title);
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
