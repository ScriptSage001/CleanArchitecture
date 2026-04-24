using Application.Common.Abstractions.Tracing;
using Microsoft.Extensions.Hosting;

namespace Infrastructure.Tracing;

/// <summary>
/// Single scoped implementation of both <see cref="ITraceContext"/> and
/// <see cref="ITraceContextSetter"/>.
/// Registered once as <c>TraceContextService</c>; both interfaces are
/// forwarded to the same instance via factory registrations so that
/// mutations from the setter are immediately visible through the reader.
/// </summary>
internal sealed class TraceContextService(
    TraceContext ctx,
    IHostEnvironment env) 
    : ITraceContext, ITraceContextSetter
{
    private string AppName => env.ApplicationName;

    #region ITraceContext — read side

    public Guid CorrelationId => ctx.CorrelationId;
    public string TraceSource => ctx.TraceSource;
    public string OperationName => ctx.OperationName;
    public bool IsInitialised => ctx.IsInitialised;

    #endregion ITraceContext — read side

    #region ITraceContextSetter — write side

    public void SetForHttpRequest(string? correlationIdHeader, string operationName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(operationName);

        ctx.CorrelationId = ParseOrNew(correlationIdHeader);
        ctx.TraceSource = $"{AppName}-API";
        ctx.OperationName = operationName;
        ctx.IsInitialised = true;
    }

    public void SetForJob(string jobName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jobName);

        ctx.CorrelationId = Guid.NewGuid();
        ctx.TraceSource = $"{AppName}-JOB";
        ctx.OperationName = jobName;
        ctx.IsInitialised = true;
    }

    public void SetForConsumer(string consumerName, Guid? correlationId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(consumerName);

        // Reuse the event's correlation id so the full async flow is traceable
        // across the publisher and all downstream consumers.
        ctx.CorrelationId = correlationId ?? Guid.NewGuid();
        ctx.TraceSource = $"{AppName}-CONSUMER";
        ctx.OperationName = consumerName;
        ctx.IsInitialised = true;
    }

    public void SetManually(Guid correlationId, string traceSource, string operationName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(traceSource);
        ArgumentException.ThrowIfNullOrWhiteSpace(operationName);

        ctx.CorrelationId = correlationId;
        ctx.TraceSource = traceSource;
        ctx.OperationName = operationName;
        ctx.IsInitialised = true;
    }

    #endregion ITraceContextSetter — write side

    #region Helper Methods

    private static Guid ParseOrNew(string? value) =>
        Guid.TryParse(value, out var parsed) ? parsed : Guid.NewGuid();

    #endregion Helper Methods
}