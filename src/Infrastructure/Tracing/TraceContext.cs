namespace Infrastructure.Tracing;

/// <summary>
/// Internal scoped state bag backing both <see cref="ITraceContext"/> and
/// <see cref="ITraceContextSetter"/>.
/// Never expose outside the Infrastructure assembly.
/// </summary>
internal sealed class TraceContext
{
    public Guid CorrelationId { get; set; } = Guid.Empty;
    public string TraceSource { get; set; } = string.Empty;
    public string OperationName { get; set; } = string.Empty;
    public bool IsInitialised { get; set; }
}