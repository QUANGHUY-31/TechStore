using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TechStoreWebApi.Models.Exceptions;

namespace TechStoreWebApi.Middleware;

public sealed class UserExceptionHandler(
    ILogger<UserExceptionHandler> logger,
    IProblemDetailsService problemDetailsService)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title) = exception switch
        {
            UserBadRequestException => (StatusCodes.Status400BadRequest, "Invalid user request"),
            UserUnauthorizedException => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            UserForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden"),
            UserNotFoundException => (StatusCodes.Status404NotFound, "User not found"),
            UserConflictException => (StatusCodes.Status409Conflict, "User conflict"),
            _ => (0, string.Empty)
        };

        if (statusCode == 0)
        {
            return false;
        }

        logger.LogWarning(exception, "Handled user request failure: {Title}", title);
        httpContext.Response.StatusCode = statusCode;
        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = exception.Message,
                Instance = httpContext.Request.Path
            }
        });
        return true;
    }
}
