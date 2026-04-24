using Application.Common.Abstractions.Tracing;
using Serilog.Core;
using Serilog.Events;

namespace Infrastructure.Tracing;

/// <summary>
/// Serilog <see cref="ILogEventEnricher"/> that injects the three tracing
/// properties into every log event produced within the current DI scope.
///
/// Properties added to every log event:
/// <list type="bullet">
///   <item><c>CorrelationId</c></item>
///   <item><c>TraceSource</c></item>
///   <item><c>OperationName</c></item>
/// </list>
///
/// Because Serilog's static pipeline is a singleton, we cannot inject the
/// scoped <see cref="ITraceContext"/> directly. Instead we inject the
/// <see cref="IServiceProvider"/> (root) and resolve the scoped service via
/// <see cref="IHttpContextAccessor"/> ambient scope detection, falling back
/// to a direct resolution when called from a manually-created DI scope
/// (jobs, consumers).
///
/// In practice the enricher is pushed onto Serilog's
/// <see cref="Serilog.Context.LogContext"/> per-scope by the middleware and
/// the job/consumer base classes, which is the correct pattern — the enricher
/// instance is therefore always created within the right scope.
/// </summary>
public sealed class TraceContextEnricher(ITraceContext traceContext) : ILogEventEnricher
{
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        if (!traceContext.IsInitialised) return;

        logEvent.AddPropertyIfAbsent(
            propertyFactory.CreateProperty("CorrelationId", traceContext.CorrelationId));

        logEvent.AddPropertyIfAbsent(
            propertyFactory.CreateProperty("TraceSource", traceContext.TraceSource));

        logEvent.AddPropertyIfAbsent(
            propertyFactory.CreateProperty("OperationName", traceContext.OperationName));
    }
}