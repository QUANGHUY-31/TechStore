using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TechStoreWebApi.Models.Exceptions;

namespace TechStoreWebApi.Middleware;

public sealed class ShippingExceptionHandler(ILogger<ShippingExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title) = exception switch
        {
            ShippingBadRequestException => (StatusCodes.Status400BadRequest, "Invalid shipping request"),
            ShippingForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden"),
            ShippingNotFoundException => (StatusCodes.Status404NotFound, "Shipment not found"),
            ShippingConflictException => (StatusCodes.Status409Conflict, "Shipping conflict"),
            ShippingProviderUnavailableException =>
                (StatusCodes.Status503ServiceUnavailable, "Shipping provider unavailable"),
            ShippingProviderException =>
                (StatusCodes.Status502BadGateway, "Shipping provider request failed"),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            _ => (0, string.Empty)
        };
        if (statusCode == 0)
        {
            return false;
        }

        logger.LogWarning(exception, "Handled shipping request failure: {Title}", title);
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
