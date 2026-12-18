using Microsoft.AspNetCore.Mvc;
using ProductCatalog.Domain.Common;

namespace ProductCatalog.Api.Extensions;

public static class ResultExtensions
{
    public static IActionResult ToActionResult<TValue>(
        this Result<TValue> result,
        Func<TValue, IActionResult>? onSuccess = null)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.IsSuccess)
        {
            return onSuccess is not null
                ? onSuccess(result.Value)
                : new OkObjectResult(result.Value);
        }

        return result.Error.ToProblemResult();
    }

    public static IActionResult ToNoContentResult(this Result result)
    {
        ArgumentNullException.ThrowIfNull(result);

        return result.IsSuccess
            ? new NoContentResult()
            : result.Error.ToProblemResult();
    }

    public static IActionResult ToProblemResult(this Error error)
    {
        ArgumentNullException.ThrowIfNull(error);

        var (statusCode, title, typeUri) = error.Type switch
        {
            ErrorType.Validation => (
                StatusCodes.Status400BadRequest,
                "Bad Request",
                "https://tools.ietf.org/html/rfc9110#section-15.5.1"),
            ErrorType.NotFound => (
                StatusCodes.Status404NotFound,
                "Resource Not Found",
                "https://tools.ietf.org/html/rfc9110#section-15.5.5"),
            ErrorType.Conflict => (
                StatusCodes.Status409Conflict,
                "Conflict",
                "https://tools.ietf.org/html/rfc9110#section-15.5.10"),
            _ => (
                StatusCodes.Status500InternalServerError,
                "Internal Server Error",
                "https://tools.ietf.org/html/rfc9110#section-15.6.1")
        };

        var problemDetails = new ProblemDetails
        {
            Type = typeUri,
            Title = title,
            Detail = error.Description,
            Status = statusCode
        };

        problemDetails.Extensions["code"] = error.Code;

        return new ObjectResult(problemDetails)
        {
            StatusCode = statusCode
        };
    }
}
