using Application.Common.Abstractions;
using Infrastructure.Caching;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Infrastructure.Caching;

public static class CacheRegistration
{
    /// <summary>
    /// Registers HybridCache with Redis as the L2 distributed cache.
    /// </summary>
    public static IServiceCollection AddHybridCache(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var appName = configuration["AppSettings:ApplicationName"] ?? "app";
        var connection = configuration.GetConnectionString("Redis")
                ?? throw new InvalidOperationException("Redis:ConnectionString is required.");

        // IConnectionMultiplexer
        // Registered as singleton and shared between:
        //   - AddStackExchangeRedisCache (L2 distributed cache)
        //   - CacheBackplanePublisher    (pub/sub publish)
        //   - CacheBackplaneSubscriber   (pub/sub subscribe)
        // One connection pool, three consumers.
        services.AddSingleton<IConnectionMultiplexer>(_ =>
        {
            var configuration = ConfigurationOptions.Parse(connection);
            configuration.AbortOnConnectFail = false;
            configuration.ConnectRetry = 5;
            configuration.ConnectTimeout = 10000;
            configuration.SyncTimeout = 5000;
            configuration.ReconnectRetryPolicy = new ExponentialRetry(5000);
            
            return ConnectionMultiplexer.Connect(configuration);
        });

        // L2 — Redis distributed cache
        services.AddStackExchangeRedisCache(_ => { });

        services
            .AddOptions<RedisCacheOptions>()
            .Configure<IConnectionMultiplexer>((options, multiplexer) =>
            {
                options.ConnectionMultiplexerFactory = () => Task.FromResult(multiplexer);
                options.InstanceName = $"{appName}:";
            });

        // HybridCache — L1 memory + L2 Redis
        services.AddHybridCache(options =>
        {
            // Global defaults — overridden per-call via CacheEntryOptions.
            options.DefaultEntryOptions = new HybridCacheEntryOptions
            {
                Expiration = configuration.GetValue<TimeSpan?>("Cache:DefaultExpiry")
                                        ?? TimeSpan.FromMinutes(5),

                LocalCacheExpiration = configuration.GetValue<TimeSpan?>("Cache:DefaultLocalExpiry")
                                        ?? TimeSpan.FromMinutes(1),
            };

            // Maximum size of a single serialised cache entry.
            // Protects against accidentally caching huge result sets.
            options.MaximumPayloadBytes = 1_048_576;   // 1 MB
        });

        // Backplane Options
        services.Configure<CacheBackplaneOptions>(configuration.GetSection(CacheBackplaneOptions.SectionName));

        // Backplane publisher
        services.AddSingleton<CacheBackplanePublisher>();

        // Backplane subscriber (BackgroundService)
        services.AddHostedService<CacheBackplaneSubscriber>();

        services.AddSingleton<ICacheService, HybridCacheService>();

        return services;
    }
}