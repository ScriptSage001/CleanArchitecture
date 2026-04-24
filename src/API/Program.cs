using API;
using API.Extensions;
using Application;
using Application.Common.Abstractions.Tracing;
using Asp.Versioning;
using Infrastructure;
using Infrastructure.Tracing;
using Persistence;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, loggerConfig) =>
{
    loggerConfig
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services);
});

builder.Services
            .AddPresentation(builder.Configuration, builder.Environment.ApplicationName)
            .AddPersistence(builder.Configuration)
            .AddInfrastructure(builder.Configuration)
            .AddApplication(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();

app.UseTraceContext();
app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000}ms";
    options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
    {
        diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value);
        diagnosticContext.Set("RequestScheme", httpContext.Request.Scheme);
        diagnosticContext.Set("UserAgent", httpContext.Request.Headers.UserAgent);
        diagnosticContext.Set("CorrelationId", httpContext
                                                    .RequestServices
                                                    .GetRequiredService<ITraceContext>()
                                                    .CorrelationId);
    };
});

app.UseAuthentication();
app.UseAuthorization();

app.MapPrometheusScrapingEndpoint();

if (app.Environment.IsDevelopment())
{
    app.UseSwaggerWithUi();

    app.ApplyMigrations();
}

var apiVersionSet = app
                        .NewApiVersionSet()
                        .HasApiVersion(new ApiVersion(1, 0))
                        .HasApiVersion(new ApiVersion(2, 0))
                        .ReportApiVersions()
                        .Build();

app.MapEndpoints(apiVersionSet, routePrefix: "/api");

app.UseHealthChecks();

await app.RunAsync();