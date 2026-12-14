using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TechStoreWebApi.Models.Exceptions;

namespace TechStoreWebApi.Middleware;

public sealed class OrderExceptionHandler(ILogger<OrderExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is ArgumentException argument)
        {
            logger.LogWarning(argument, "Order request validation failed.");
            var key = string.IsNullOrWhiteSpace(argument.ParamName)
                ? "request"
                : argument.ParamName;
            var details = new ValidationProblemDetails(
                new Dictionary<string, string[]> { [key] = [argument.Message] })
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Order request validation failed",
                Instance = httpContext.Request.Path
            };
            httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            await httpContext.Response.WriteAsJsonAsync(details, cancellationToken);
            return true;
        }

        var (statusCode, title) = exception switch
        {
            OrderForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden"),
            OrderConflictException => (StatusCodes.Status409Conflict, "Order conflict"),
            KeyNotFoundException => (StatusCodes.Status404NotFound, "Order not found"),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            _ => (0, string.Empty)
        };
        if (statusCode == 0)
        {
            return false;
        }

        logger.LogWarning(exception, "Handled order request failure: {Title}", title);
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
