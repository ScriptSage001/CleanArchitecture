using Microsoft.Extensions.Options;
using StackExchange.Redis;
using System.Text.Json;

namespace Infrastructure.Caching;

/// <summary>
/// Publishes cache invalidation messages to the Redis pub/sub backplane
/// channel so all other instances can bust their own L1 caches.
/// </summary>
internal sealed class CacheBackplanePublisher(
    IConnectionMultiplexer multiplexer,
    IOptions<CacheBackplaneOptions> options)
{
    private readonly CacheBackplaneOptions _options = options.Value;
    private readonly ISubscriber _subscriber = multiplexer.GetSubscriber();

    // Unique id for this instance — messages from self are ignored by
    // the subscriber so we don't double-bust our own L1.
    private static readonly string InstanceId =
        $"{Environment.MachineName}:{Environment.ProcessId}";

    public async Task PublishKeyAsync(string key, CancellationToken ct = default)
    {
        var message = new CacheInvalidationMessage
        {
            PublisherId = InstanceId,
            Type = InvalidationType.Key,
            Key = key
        };

        await PublishAsync(message);
    }

    public async Task PublishTagAsync(string tag, CancellationToken ct = default)
    {
        var message = new CacheInvalidationMessage
        {
            PublisherId = InstanceId,
            Type = InvalidationType.Tag,
            Tag = tag
        };

        await PublishAsync(message);
    }

    private async Task PublishAsync(CacheInvalidationMessage message)
    {
        var payload = JsonSerializer.Serialize(message);
        await _subscriber.PublishAsync(
            RedisChannel.Literal(_options.ChannelName),
            payload);
    }

    public static string GetInstanceId() => InstanceId;
}