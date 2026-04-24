namespace Application.Common.Abstractions.Tracing;

/// <summary>
/// Write side of the tracing abstraction.
/// Called once per scope at the entry point — middleware, job host, or
/// event consumer base — before any application code runs.
///
/// Application handlers and domain services depend only on the read-side
/// <see cref="ITraceContext"/> and are unaware this interface exists.
/// </summary>
public interface ITraceContextSetter
{
    /// <summary>
    /// Initialises the trace context for an HTTP request.
    /// Uses the <c>X-Correlation-Id</c> header value when it is a valid
    /// <see cref="Guid"/>; generates a new one otherwise.
    /// Called by <c>TraceContextMiddleware</c> — do not call manually.
    /// </summary>
    void SetForHttpRequest(string? correlationIdHeader, string operationName);

    /// <summary>
    /// Initialises the trace context for a background job.
    /// Always generates a fresh <see cref="Guid"/> correlation id.
    /// </summary>
    /// <param name="jobName">
    /// Identifies the job, e.g. <c>"job:nightly-invoice"</c>.
    /// Becomes both <see cref="ITraceContext.TraceSource"/>.
    /// </param>
    void SetForJob(string jobName);

    /// <summary>
    /// Initialises the trace context for an event consumer.
    /// Reuses <paramref name="correlationId"/> from the event envelope when
    /// provided and a valid <see cref="Guid"/>; generates a new one otherwise.
    /// </summary>
    void SetForConsumer(string consumerName, Guid? correlationId = null);

    /// <summary>
    /// Full manual override — useful for integration tests or
    /// custom entry points not covered by the three methods above.
    /// </summary>
    void SetManually(Guid correlationId, string traceSource, string operationName);
}