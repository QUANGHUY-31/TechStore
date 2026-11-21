using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TechStoreWebApi.Models.Exceptions;
using TechStoreWebApi.Services.Models;

namespace TechStoreWebApi.Middleware;

public sealed class PaymentExceptionHandler(ILogger<PaymentExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (httpContext.Request.Path.Equals("/api/payment/vnpay-ipn") &&
            exception is not OperationCanceledException)
        {
            logger.LogError(exception, "VNPAY IPN processing failed.");
            httpContext.Response.StatusCode = StatusCodes.Status200OK;
            await httpContext.Response.WriteAsJsonAsync(
                new VnPayIpnResponse("99", "Unknown error"),
                cancellationToken);
            return true;
        }

        var (statusCode, title) = exception switch
        {
            PaymentBadRequestException => (StatusCodes.Status400BadRequest, "Invalid payment request"),
            PaymentConflictException => (StatusCodes.Status409Conflict, "Payment conflict"),
            PaymentNotFoundException => (StatusCodes.Status404NotFound, "Payment not found"),
            PaymentForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden"),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            PaymentGatewayUnavailableException =>
                (StatusCodes.Status501NotImplemented, "Payment gateway unavailable"),
            _ => (0, string.Empty)
        };
        if (statusCode == 0)
        {
            return false;
        }

        logger.LogWarning(exception, "Handled payment request failure: {Title}", title);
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
