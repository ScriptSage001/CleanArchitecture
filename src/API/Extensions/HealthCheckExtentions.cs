using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace API.Extensions;

public static class HealthCheckExtentions
{
    public static IServiceCollection AddHealthChecksWithUI(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddHealthChecks()
            .AddNpgSql(
                connectionString: configuration.GetConnectionString("Database")!,
                name: "pg-sql",
                tags: ["database", "ready"])
            .AddRedis(
                redisConnectionString: configuration.GetConnectionString("Redis")!,
                name: "redis",
                tags: ["cache", "ready"])
            .AddRabbitMQ(
                name: "rabbitmq",
                tags: ["messaging", "ready"]);

        services
            .AddHealthChecksUI(options =>
            {
                options.SetEvaluationTimeInSeconds(15);
                options.AddHealthCheckEndpoint("API", "/health");
            })
            .AddInMemoryStorage();

        return services;
    }

    public static IApplicationBuilder UseHealthChecks(this WebApplication app)
    {
        app.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = _ => false
        });

        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains("ready")
        });

        app.MapHealthChecksUI(opts => opts.UIPath = "/health-ui");

        return app;
    }
}