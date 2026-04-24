using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using System.Text.Json;

namespace Infrastructure.Caching;

/// <summary>
/// Background service that subscribes to the Redis invalidation channel
/// and busts the local L1 (in-memory) cache when another instance
/// publishes an invalidation message.
///
/// Self-published messages are ignored via <see cref="CacheBackplanePublisher.GetInstanceId"/>
/// because the publishing instance already busted its own L1 during the
/// original <see cref="HybridCacheService.RemoveAsync"/> call.
/// </summary>
internal sealed class CacheBackplaneSubscriber(
    IConnectionMultiplexer multiplexer,
    HybridCache hybridCache,
    IOptions<CacheBackplaneOptions> options,
    ILogger<CacheBackplaneSubscriber> logger)
    : BackgroundService
{
    private readonly CacheBackplaneOptions _options = options.Value;
    private ISubscriber? _subscriber;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        // Wait for Redis to be ready before subscribing
        while (!ct.IsCancellationRequested)
        {
            try
            {
                _subscriber = multiplexer.GetSubscriber();

                await _subscriber.SubscribeAsync(
                    RedisChannel.Literal(_options.ChannelName),
                    (_, value) => HandleMessageAsync(value, ct)); // Fire and Forget

                logger.LogInformation(
                    "Cache backplane subscriber started. Listening on channel {Channel}",
                    _options.ChannelName);

                break; // connected successfully
            }
            catch (RedisConnectionException ex)
            {
                logger.LogWarning(ex, "Redis not ready. Retrying in 5s...");
                await Task.Delay(TimeSpan.FromSeconds(5), ct);
            }
        }

        // Keep alive until app shuts down.
        await Task.Delay(Timeout.Infinite, ct).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
    }

    private async Task HandleMessageAsync(RedisValue value, CancellationToken ct)
    {
        if (value.IsNullOrEmpty) return;

        CacheInvalidationMessage? message;

        try
        {
            message = JsonSerializer.Deserialize<CacheInvalidationMessage>(value.ToString());
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Failed to deserialise cache invalidation message");
            return;
        }

        if (message is null) return;

        // Ignore messages we published ourselves — our L1 is already clean.
        if (message.PublisherId == CacheBackplanePublisher.GetInstanceId()) return;

        logger.LogDebug(
            "Backplane received {Type} invalidation from {Publisher}. Key={Key} Tag={Tag}",
            message.Type, message.PublisherId, message.Key, message.Tag);

        switch (message.Type)
        {
            case InvalidationType.Key when !string.IsNullOrWhiteSpace(message.Key):
                await hybridCache.RemoveAsync(message.Key, ct);
                break;

            case InvalidationType.Tag when !string.IsNullOrWhiteSpace(message.Tag):
                await hybridCache.RemoveByTagAsync(message.Tag, ct);
                break;

            default:
                logger.LogWarning(
                    "Received cache invalidation message with unknown type {Type}", message.Type);
                break;
        }
    }

    public override async Task StopAsync(CancellationToken ct)
    {
        if (_subscriber is not null)
            await _subscriber.UnsubscribeAsync(
                RedisChannel.Literal(_options.ChannelName));

        logger.LogInformation("Cache backplane subscriber stopped");
        await base.StopAsync(ct);
    }
}