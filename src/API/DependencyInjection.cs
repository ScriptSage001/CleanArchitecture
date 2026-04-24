using API.Extensions;
using API.Middleware;
using API.OpenApi;
using Application.Common.Telemetry;
using Asp.Versioning;
using Microsoft.Extensions.Options;
using Npgsql;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Reflection;

namespace API;

public static class DependencyInjection
{
    public static IServiceCollection AddPresentation(this IServiceCollection services, IConfiguration configuration, string applicationName)
    {
        services.AddOpenTelemetryTracing(applicationName);

        services.AddHealthChecksWithUI(configuration);

        services.AddApiVersioningInternal();
        
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen();
        services.AddTransient<IConfigureOptions<SwaggerGenOptions>, ConfigureSwaggerOptions>();

        services.AddEndpoints(Assembly.GetExecutingAssembly());

        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();

        return services;
    }

    private static IServiceCollection AddApiVersioningInternal(this IServiceCollection services)
    {
        services.AddApiVersioning(options =>
        {
            // Header versioning: client sends "api-version: 2" in request headers.
            options.ApiVersionReader = new HeaderApiVersionReader("api-version");

            // Default to v1 when no header is present — never break unversioned clients.
            options.DefaultApiVersion = new ApiVersion(1);
            options.AssumeDefaultVersionWhenUnspecified = true;
            options.ReportApiVersions = true;   // adds "api-supported-versions" response header
        })
        .AddApiExplorer(options =>
        {
            // Group name format used by Swagger doc names and SwaggerUI dropdown.
            options.GroupNameFormat = "'v'VVV";
            options.SubstituteApiVersionInUrl = true;
        });

        return services;
    }

    private static IServiceCollection AddOpenTelemetryTracing(this IServiceCollection services, string applicationName) 
    {
        services
            .AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(
                    serviceName: applicationName,
                    serviceVersion: Assembly
                                        .GetExecutingAssembly()
                                        .GetName()
                                        .Version?
                                        .ToString() ?? "unknown"))
            .WithTracing(tracing => tracing
                .AddAspNetCoreInstrumentation(options =>
                {
                    options.EnrichWithHttpRequest = (activity, request) =>
                    {
                        var correlationId = request.Headers["X-Correlation-Id"].FirstOrDefault();
                        if (!string.IsNullOrWhiteSpace(correlationId))
                            activity.SetTag("correlation.id", correlationId);
                    };
                    options.RecordException = true;
                })
                .AddHttpClientInstrumentation()
                .AddNpgsql()
                .AddOtlpExporter()
                .AddSource(AppActivitySource.Instance.Name))
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation()
                .AddPrometheusExporter());

        return services;
    }
}