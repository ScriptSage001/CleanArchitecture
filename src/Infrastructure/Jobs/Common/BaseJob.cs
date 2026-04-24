using Application.Common.Abstractions.Identity;
using Application.Common.Abstractions.Tracing;
using Infrastructure.Tracing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog.Context;

namespace Infrastructure.Jobs.Common;

/// <summary>
/// Abstract base for all background jobs (hosted services, Quartz, Hangfire).
///
/// Handles the three setup steps that
/// every job execution needs so concrete jobs never have to:
/// <list type="number">
///   <item>Creates a fresh DI scope per execution.</item>
///   <item>Calls <see cref="ITraceContextSetter.SetForJob"/> with a new
///         <see cref="Guid"/> correlation id.</item>
///   <item>Calls <see cref="ICurrentUserSetter.SetProcessName"/> so audit
///         fields are never blank.</item>
///   <item>Pushes <see cref="TraceContextEnricher"/> onto Serilog's
///         <see cref="LogContext"/> so every log line from the concrete job
///         carries <c>CorrelationId</c>, <c>TraceSource</c>, and
///         <c>OperationName</c> automatically.</item>
/// </list>
///
/// Derive and implement <see cref="ExecuteJobAsync"/>:
/// <code>
/// public sealed class NightlyInvoiceJob(IServiceScopeFactory scopeFactory)
///     : BaseJob(scopeFactory, "job:nightly-invoice")
/// {
///     protected override async Task ExecuteJobAsync(
///         IServiceProvider sp, CancellationToken ct)
///     {
///         await sp.GetRequiredService&lt;IMediator&gt;()
///                 .Send(new GenerateInvoicesCommand(), ct);
///     }
/// }
/// </code>
/// </summary>
public abstract class BaseJob(
    IServiceScopeFactory scopeFactory,
    string jobName)
    : BackgroundService
{
    /// <summary>
    /// The outer loop — controls scheduling (delay, cron, etc.).
    /// Calls <see cref="RunOnceAsync"/> for each execution cycle.
    /// Override if you need a custom scheduling strategy.
    /// </summary>
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            await RunOnceAsync(ct);
            await DelayAsync(ct);
        }
    }

    /// <summary>
    /// Wraps a single job execution in a clean scope with tracing and
    /// Serilog enrichment fully configured before handing off to
    /// <see cref="ExecuteJobAsync"/>.
    /// </summary>
    protected async Task RunOnceAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var sp = scope.ServiceProvider;

        // Initialise trace context — fresh correlation id per execution.
        sp.GetRequiredService<ITraceContextSetter>()
          .SetForJob(jobName);

        // Initialise current user — job is a process account.
        sp.GetRequiredService<ICurrentUserSetter>()
          .SetProcessName(jobName);

        // Push Serilog enricher for this execution's scope.
        // Every log line inside ExecuteJobAsync carries CorrelationId,
        // TraceSource, and OperationName with zero ceremony.
        var enricher = sp.GetRequiredService<TraceContextEnricher>();
        var logger = sp.GetRequiredService<ILogger<BaseJob>>();

        using (LogContext.Push(enricher))
        {
            var traceCtx = sp.GetRequiredService<ITraceContext>();

            logger.LogInformation(
                "Job {JobName} starting. CorrelationId {CorrelationId}",
                jobName, traceCtx.CorrelationId);

            try
            {
                await ExecuteJobAsync(sp, ct);

                logger.LogInformation(
                    "Job {JobName} completed. CorrelationId {CorrelationId}",
                    jobName, traceCtx.CorrelationId);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex,
                    "Job {JobName} failed. CorrelationId {CorrelationId}",
                    jobName, traceCtx.CorrelationId);
                throw;
            }
        }
    }

    /// <summary>
    /// Implement the actual job logic here.
    /// All scoped services (mediator, repositories, etc.) are available
    /// via <paramref name="sp"/> and are already correlated and auditable.
    /// </summary>
    protected abstract Task ExecuteJobAsync(IServiceProvider sp, CancellationToken ct);

    /// <summary>
    /// Controls the pause between executions.
    /// Override to implement cron-style scheduling or dynamic intervals.
    /// Default: 24 hours.
    /// </summary>
    protected virtual Task DelayAsync(CancellationToken ct) =>
        Task.Delay(TimeSpan.FromHours(24), ct);
}