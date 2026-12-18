using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ProductCatalog.Application.Common.Exceptions;
using ProductCatalog.Domain.Exceptions;

namespace ProductCatalog.Api.Middleware;

public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IHostEnvironment hostEnvironment) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        switch (exception)
        {
            case ApplicationValidationException validationException:
            {
                logger.LogWarning(
                    "Validation failed for {Method} {Path}",
                    httpContext.Request.Method,
                    httpContext.Request.Path);

                var validationProblem = new ValidationProblemDetails(
                    new Dictionary<string, string[]>(validationException.Errors))
                {
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                    Title = "Validation Failed",
                    Detail = "One or more validation errors occurred.",
                    Status = StatusCodes.Status400BadRequest,
                    Instance = httpContext.Request.Path
                };

                httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
                await httpContext.Response.WriteAsJsonAsync(validationProblem, cancellationToken);
                return true;
            }

            case DomainException domainException:
            {
                logger.LogWarning(
                    domainException,
                    "Domain rule violation on {Method} {Path}",
                    httpContext.Request.Method,
                    httpContext.Request.Path);

                var domainProblem = new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                    Title = "Domain Rule Violation",
                    Detail = domainException.Message,
                    Status = StatusCodes.Status400BadRequest,
                    Instance = httpContext.Request.Path
                };

                httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
                await httpContext.Response.WriteAsJsonAsync(domainProblem, cancellationToken);
                return true;
            }

            default:
            {
                logger.LogError(
                    exception,
                    "Unhandled exception on {Method} {Path}",
                    httpContext.Request.Method,
                    httpContext.Request.Path);

                var serverProblem = new ProblemDetails
                {
                    Type = "https://tools.ietf.org/html/rfc9110#section-15.6.1",
                    Title = "Internal Server Error",
                    Detail = hostEnvironment.IsDevelopment()
                        ? exception.Message
                        : "An unexpected error occurred while processing the request.",
                    Status = StatusCodes.Status500InternalServerError,
                    Instance = httpContext.Request.Path
                };

                httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
                await httpContext.Response.WriteAsJsonAsync(serverProblem, cancellationToken);
                return true;
            }
        }
    }
}
