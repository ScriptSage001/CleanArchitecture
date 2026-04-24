using Application.Common.Abstractions.Tracing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Serilog.Context;

namespace Infrastructure.Tracing;

/// <summary>
/// ASP.NET Core middleware that:
/// <list type="number">
///   <item>Reads the <c>X-Correlation-Id</c> request header.</item>
///   <item>Initialises the scoped <see cref="ITraceContext"/> via
///         <see cref="ITraceContextSetter.SetForHttpRequest"/>.</item>
///   <item>Echoes the resolved correlation id back in the response header
///         so callers can correlate client-side logs with server logs.</item>
///   <item>Pushes a <see cref="TraceContextEnricher"/> onto Serilog's
///         <see cref="LogContext"/> so every log statement within this
///         request scope automatically carries the tracing properties —
///         no manual logging ceremony required.</item>
/// </list>
///
/// Register early in the pipeline — before authentication, routing, or
/// any middleware that logs:
/// <code>
/// app.UseTraceContext();
/// app.UseAuthentication();
/// app.UseAuthorization();
/// </code>
/// </summary>
public sealed class TraceContextMiddleware(RequestDelegate next)
{
    private const string CorrelationIdHeader = "X-Correlation-Id";

    public async Task InvokeAsync(
        HttpContext httpContext,
        ITraceContextSetter setter,
        ITraceContext traceContext,
        TraceContextEnricher enricher)
    {
        var correlationHeader = httpContext.Request.Headers[CorrelationIdHeader].FirstOrDefault();

        // Build a human-readable operation name from the HTTP method + path.
        var operationName = $"{httpContext.Request.Method} {httpContext.Request.Path}";

        setter.SetForHttpRequest(correlationHeader, operationName);

        // Echo the resolved (or newly generated) correlation id back to the caller.
        httpContext.Response.OnStarting(() =>
        {
            httpContext.Response.Headers.TryAdd(CorrelationIdHeader, traceContext.CorrelationId.ToString());
            return Task.CompletedTask;
        });

        // Push the enricher for the lifetime of this request.
        // LogContext.Push returns an IDisposable that pops the enricher when disposed.
        using (LogContext.Push(enricher))
        {
            await next(httpContext);
        }
    }
}

/// <summary>
/// Extension to register the middleware cleanly.
/// </summary>
public static class TraceContextMiddlewareExtensions
{
    public static IApplicationBuilder UseTraceContext(this WebApplication app)
    {
        app.UseMiddleware<TraceContextMiddleware>();
        
        return app;
    }
}