using Application.Common.Abstractions;
using Application.Common.Caching;
using Microsoft.Extensions.Caching.Hybrid;

namespace Infrastructure.Caching;

/// <summary>
/// <see cref="ICacheService"/> implementation backed by
/// <see cref="HybridCache"/> L1 in-process memory + L2 Redis.
/// <see cref="CacheBackplanePublisher"/> Backplane publisher for distributed cache invalidation.
///
/// HybridCache handles:
/// <list type="bullet">
///   <item>L1 hit → returns from memory, no Redis round-trip.</item>
///   <item>L1 miss, L2 hit → returns from Redis, repopulates L1.</item>
///   <item>L1 + L2 miss → invokes factory, writes to both layers.</item>
///   <item>Stampede protection → concurrent misses on the same key
///         share one factory invocation.</item>
/// </list>
/// </summary>
internal sealed class HybridCacheService(
    HybridCache cache,
    CacheBackplanePublisher publisher) : ICacheService
{
    public ValueTask<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, ValueTask<T>> factory,
        CacheEntryOptions? options = null,
        CancellationToken ct = default) =>
        cache.GetOrCreateAsync(
            key: key,
            factory: factory,
            options: ToHybridOptions(options),
            tags: options?.Tags,
            cancellationToken: ct);

    public async ValueTask<T?> GetAsync<T>(
        string key,
        CancellationToken ct = default)
    {
        // HybridCache doesn't expose a plain Get — use GetOrCreate with a
        // factory that returns default so nothing is populated on a miss.
        var found = false;
        var result = await cache.GetOrCreateAsync<T?>(
            key: key,
            factory: _ =>
            {
                found = false;
                return ValueTask.FromResult(default(T));
            },
            options: new HybridCacheEntryOptions
            {
                Flags = HybridCacheEntryFlags.DisableLocalCacheWrite | HybridCacheEntryFlags.DisableDistributedCacheWrite
            },
            cancellationToken: ct);

        return found ? result : default;
    }

    public ValueTask SetAsync<T>(
        string key,
        T value,
        CacheEntryOptions? options = null,
        CancellationToken ct = default) =>
        cache.SetAsync(
            key: key,
            value: value,
            options: ToHybridOptions(options),
            tags: options?.Tags,
            cancellationToken: ct);

    public async ValueTask RemoveAsync(
        string key,
        CancellationToken ct = default)
    {
        await cache.RemoveAsync(key, ct);
        await publisher.PublishKeyAsync(key, ct);
    }

    public async ValueTask RemoveByTagAsync(
        string tag,
        CancellationToken ct = default)
    {
        await cache.RemoveByTagAsync(tag, ct);
        await publisher.PublishTagAsync(tag, ct);
    }

    public async ValueTask RemoveByTagsAsync(
        IEnumerable<string> tags,
        CancellationToken ct = default)
    {
        foreach (var tag in tags)
            await RemoveByTagAsync(tag, ct);
    }

    /// <summary>
    /// Mapping to HybridCacheEntryOptions from CacheEntryOptions
    /// </summary>
    /// <param name="options"></param>
    /// <returns></returns>
    private static HybridCacheEntryOptions? ToHybridOptions(CacheEntryOptions? options)
    {
        if (options is null) return null;

        var hybrid = new HybridCacheEntryOptions
        {
            Expiration = options.Expiry,
            LocalCacheExpiration = options.LocalExpiry
        };

        return hybrid;
    }
}