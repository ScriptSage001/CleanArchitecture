using Application.Common.Abstractions.Tracing;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Tracing;

public static class TracingServiceRegistration
{
    /// <summary>
    /// Registers all tracing infrastructure.
    ///
    /// Call from <c>Program.cs</c>:
    /// <code>
    /// builder.Services.AddTracing();
    /// // ...
    /// app.UseTraceContext(); // must be first middleware
    /// </code>
    ///
    /// For worker projects (no HTTP pipeline), omit <c>UseTraceContext()</c>
    /// and call <c>ITraceContextSetter.SetForJob()</c> manually per execution.
    /// </summary>
    public static IServiceCollection AddTracing(this IServiceCollection services)
    {
        // Scoped state bag — one per DI scope (request / job execution / message).
        services.AddScoped<TraceContext>();

        // Single concrete instance, forwarded to both interfaces.
        services.AddScoped<TraceContextService>();
        services.AddScoped<ITraceContext>(sp =>
            sp.GetRequiredService<TraceContextService>());
        services.AddScoped<ITraceContextSetter>(sp =>
            sp.GetRequiredService<TraceContextService>());

        // Scoped enricher — resolves ITraceContext from the same scope,
        // so it always sees the correct correlation id for this request/job/message.
        services.AddScoped<TraceContextEnricher>();

        return services;
    }
}