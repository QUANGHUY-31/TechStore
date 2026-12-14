using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TechStoreWebApi.Models.Exceptions;

namespace TechStoreWebApi.Middleware;

public sealed class SupplierExceptionHandler(ILogger<SupplierExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (statusCode, title) = exception switch
        {
            SupplierNotFoundException => (StatusCodes.Status404NotFound, "Supplier not found"),
            SupplierConflictException => (StatusCodes.Status409Conflict, "Supplier conflict"),
            SupplierBadRequestException => (StatusCodes.Status400BadRequest, "Invalid supplier request"),
            GoodsReceiptNotFoundException => (StatusCodes.Status404NotFound, "Goods receipt not found"),
            GoodsReceiptConflictException => (StatusCodes.Status409Conflict, "Goods receipt conflict"),
            GoodsReceiptBadRequestException => (StatusCodes.Status400BadRequest, "Invalid goods receipt request"),
            _ => (0, string.Empty)
        };
        if (statusCode == 0)
        {
            return false;
        }

        logger.LogWarning(exception, "Handled supplier request failure: {Title}", title);
        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = exception.Message,
            Instance = httpContext.Request.Path,
            Type = "about:blank"
        }, options: null, contentType: "application/problem+json", cancellationToken: cancellationToken);
        return true;
    }
}
