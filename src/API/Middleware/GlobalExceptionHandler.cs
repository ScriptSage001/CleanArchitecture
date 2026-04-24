using Application.Common.Abstractions.Tracing;
using Infrastructure.Tracing;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Serilog.Context;
using System.ComponentModel.DataAnnotations;

namespace API.Middleware;

/// <summary>
/// Global exception handler registered with <c>UseExceptionHandler</c>.
/// </summary>
public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // Re-push the trace enricher so all log statements below — and any
        // middleware that runs after us in the error pipeline — carry the
        // original CorrelationId / TraceSource / OperationName.
        var enricher = httpContext.RequestServices.GetRequiredService<TraceContextEnricher>();

        using (LogContext.Push(enricher))
        {
            logger.LogError(
                exception,
                "Unhandled exception on {Method} {Path}",
                httpContext.Request.Method,
                httpContext.Request.Path);

            var (statusCode, title) = MapException(exception);

            var problemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = exception.Message,
                Instance = httpContext.Request.Path,
                Extensions =
                {
                    ["correlationId"] = httpContext
                                            .RequestServices
                                            .GetRequiredService<ITraceContext>()
                                            .CorrelationId
                }
            };

            httpContext.Response.StatusCode = statusCode;
            await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
        }

        return true;
    }

    private static (int statusCode, string title) MapException(Exception exception) =>
        exception switch
        {
            ValidationException => (StatusCodes.Status422UnprocessableEntity, "Validation failed"),
            OperationCanceledException => (StatusCodes.Status499ClientClosedRequest, "Request cancelled"),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred")
        };
}