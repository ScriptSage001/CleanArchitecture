using Application.Common.Abstractions.Tracing;
using Application.Common.Telemetry;
using MediatR;
using System.Diagnostics;

namespace Application.Common.Behaviors;

public sealed class TracingBehaviour<TRequest, TResponse>(ITraceContext traceContext)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        var operationName = typeof(TRequest).Name;

        using var activity = AppActivitySource.Instance.StartActivity(operationName);

        activity?.SetTag("correlation.id", traceContext.CorrelationId);
        activity?.SetTag("trace.source", traceContext.TraceSource);
        activity?.SetTag("handler", operationName);

        try
        {
            var response = await next();

            activity?.SetStatus(ActivityStatusCode.Ok);
            return response;
        }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            activity?.AddException(ex);
            throw;
        }
    }
}