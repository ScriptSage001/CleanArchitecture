namespace Application.Common.Abstractions.Tracing;

/// <summary>
/// Read-only view of the distributed tracing context for the current scope.
///
/// Provides the three pillars of per-operation observability:
/// <list type="bullet">
///   <item><see cref="CorrelationId"/> — ties all log entries for one
///         logical request/job/event together across services.</item>
///   <item><see cref="TraceSource"/> — identifies the system or entry point
///         that originated the operation (API, job name, consumer name).</item>
///   <item><see cref="OperationName"/> — the specific operation or process
///         being executed within that source.</item>
/// </list>
///
/// Consume this anywhere in the Application layer. Serilog is enriched
/// automatically — you do not need to log these properties manually.
/// </summary>
public interface ITraceContext
{
    /// <summary>
    /// Unique identifier for this logical operation.
    /// Sourced from the <c>X-Correlation-Id</c> HTTP header when present,
    /// extracted from the event envelope for consumers, or generated fresh
    /// for background jobs and header-less HTTP requests.
    /// </summary>
    Guid CorrelationId { get; }

    /// <summary>
    /// The system or entry point that initiated the trace.
    /// Examples: <c>"API"</c>, <c>"job:nightly-invoice"</c>,
    /// <c>"consumer:order-events"</c>.
    /// </summary>
    string TraceSource { get; }

    /// <summary>
    /// The specific operation or process being executed.
    /// Examples: <c>"POST /orders"</c>, <c>"GenerateInvoices"</c>,
    /// <c>"OrderCreated"</c>.
    /// </summary>
    string OperationName { get; }

    /// <summary>
    /// Whether the trace context has been fully initialised.
    /// </summary>
    bool IsInitialised { get; }
}