using Catalog.Application.Exceptions;
using Catalog.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;

namespace Catalog.API.ExceptionHandling;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            CatalogDomainException => (
                StatusCodes.Status400BadRequest,
                "Domain Rule Violation",
                exception.Message),

            ValidationException => (
                StatusCodes.Status400BadRequest,
                "Validation Error",
                exception.Message),

            BadHttpRequestException => (
                StatusCodes.Status400BadRequest,
                "Invalid Request",
                "The request payload or parameters are invalid."),

            NotFoundException => (
                StatusCodes.Status404NotFound,
                "Resource Not Found",
                exception.Message),

            ConflictException => (
                StatusCodes.Status409Conflict,
                "Conflict",
                exception.Message),

            _ => (
                StatusCodes.Status500InternalServerError,
                "Internal Server Error",
                "An unexpected error occurred.")
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(
                exception,
                "Unhandled exception occurred while processing {Method} {Path}.",
                httpContext.Request.Method,
                httpContext.Request.Path);
        }

        await Results.Problem(
            statusCode: statusCode,
            title: title,
            detail: detail,
            instance: $"{httpContext.Request.Method} {httpContext.Request.Path}")
            .ExecuteAsync(httpContext);

        return true;
    }
}
