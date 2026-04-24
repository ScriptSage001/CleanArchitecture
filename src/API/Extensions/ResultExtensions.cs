using CoreKernel.Functional.Extensions;
using CoreKernel.Functional.Results;
using CoreKernel.Functional.Validation;

namespace API.Extensions;

/// <summary>
/// Extension methods for mapping Result types to HTTP IResult responses
/// </summary>
public static class ResultExtensions
{
    /// <summary>
    /// Converts a Result{T} to an HTTP IResult, returning OK with the value on success
    /// </summary>
    public static IResult ToHttpResult<T>(this Result<T> result)
    {
        return result.Match(
            onSuccess: value => Results.Ok(value),
            onFailure: r => HandleFailure(r)
        );
    }

    /// <summary>
    /// Converts a non-generic Result to an HTTP IResult with OK response
    /// </summary>
    public static IResult ToHttpResult(this Result result)
    {
        return result.Match(
            onSuccess: () => Results.Ok(),
            onFailure: r => HandleFailure(r)
        );
    }

    /// <summary>
    /// Converts a Result{T} to an HTTP IResult with a custom success response
    /// </summary>
    public static IResult ToHttpResult<T>(this Result<T> result, Func<T, IResult> onSuccess)
    {
        return result.Match(
            onSuccess: onSuccess,
            onFailure: r => HandleFailure(r)
        );
    }

    /// <summary>
    /// Converts a non-generic Result to an HTTP IResult with a custom success response
    /// </summary>
    public static IResult ToHttpResult(this Result result, Func<IResult> onSuccess)
    {
        return result.Match(
            onSuccess: onSuccess,
            onFailure: r => HandleFailure(r)
        );
    }

    /// <summary>
    /// Returns a typed <see cref="IResult"/> for a failure scenario,
    /// mapping <see cref="ErrorType"/> to the appropriate HTTP status code.
    /// </summary>
    private static IResult HandleFailure(Result result)
    {
        if (result.IsSuccess)
            throw new InvalidOperationException("HandleFailure called on a successful result.");

        if (result is IValidationResult validationResult)
        {
            var errors = validationResult.Errors
                .Select(e => $"{e.Code}: {e.Message}")
                .ToArray();

            return Results.ValidationProblem(
                errors: validationResult.Errors
                    .GroupBy(e => e.Code)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.Message).ToArray()),
                title: result.Error.Code,
                detail: result.Error.Message);
        }

        var error = result.Error;
        var statusCode = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Failure => StatusCodes.Status400BadRequest,
            ErrorType.BadRequest => StatusCodes.Status400BadRequest,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.Gone => StatusCodes.Status410Gone,
            ErrorType.NoContent => StatusCodes.Status204NoContent,
            _ => StatusCodes.Status500InternalServerError
        };

        if (statusCode == StatusCodes.Status204NoContent)
            return Results.NoContent();

        return Results.Problem(
            statusCode: statusCode,
            type: GetType(error.Type),
            title: GetTitle(error),
            detail: GetDetail(error),
            extensions: GetErrors(result));

        static string GetTitle(Error error) =>
            error.Type switch
            {
                ErrorType.Validation => error.Code,
                ErrorType.Unauthorized => error.Code,
                ErrorType.NotFound => error.Code,
                ErrorType.Conflict => error.Code,
                ErrorType.Failure => error.Code,
                ErrorType.BadRequest => error.Code,
                ErrorType.Forbidden => error.Code,
                ErrorType.Gone => error.Code,
                ErrorType.NoContent => error.Code,
                _ => "Server failure"
            };

        static string GetDetail(Error error) =>
            error.Type switch
            {
                ErrorType.Validation => error.Message,
                ErrorType.Unauthorized => error.Message,
                ErrorType.NotFound => error.Message,
                ErrorType.Conflict => error.Message,
                ErrorType.Failure => error.Message,
                ErrorType.BadRequest => error.Message,
                ErrorType.Forbidden => error.Message,
                ErrorType.Gone => error.Message,
                ErrorType.NoContent => error.Message,
                _ => "An unexpected error occurred"
            };

        static string GetType(ErrorType errorType) =>
            errorType switch
            {
                ErrorType.Validation => "https://tools.ietf.org/html/rfc7231#section-6.5.1",
                ErrorType.Unauthorized => "https://datatracker.ietf.org/doc/html/rfc7235#section-3.1",
                ErrorType.NotFound => "https://tools.ietf.org/html/rfc7231#section-6.5.4",
                ErrorType.Conflict => "https://tools.ietf.org/html/rfc7231#section-6.5.8",
                ErrorType.Failure => "https://tools.ietf.org/html/rfc7231#section-6.5.1",
                ErrorType.BadRequest => "https://tools.ietf.org/html/rfc7231#section-6.5.1",
                ErrorType.Forbidden => "https://datatracker.ietf.org/doc/html/rfc7231#section-6.5.3",
                ErrorType.Gone => "https://datatracker.ietf.org/doc/html/rfc7231#section-6.5.9",
                ErrorType.NoContent => "https://datatracker.ietf.org/doc/html/rfc7231#section-6.3.5",
                _ => "https://tools.ietf.org/html/rfc7231#section-6.6.1"
            };

        static Dictionary<string, object?>? GetErrors(Result result)
        {
            if (result is not IValidationResult validationResult)
            {
                return null;
            }

            return new Dictionary<string, object?>
            {
                { "errors", validationResult.Errors }
            };
        }
    }
}