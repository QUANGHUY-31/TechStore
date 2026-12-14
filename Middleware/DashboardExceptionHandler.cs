using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TechStoreWebApi.Models.Exceptions;

namespace TechStoreWebApi.Middleware;

public sealed class DashboardExceptionHandler(ILogger<DashboardExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not DashboardBadRequestException badRequest)
        {
            return false;
        }

        logger.LogWarning(badRequest, "Dashboard request validation failed.");
        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
        await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Invalid dashboard request",
            Detail = badRequest.Message,
            Instance = httpContext.Request.Path
        }, cancellationToken);
        return true;
    }
}
