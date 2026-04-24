using Application.Common.Caching;

namespace Application.Common.Abstractions;

/// <summary>
/// Hybrid cache abstraction for the Application layer.
///
/// Key design principles:
/// <list type="bullet">
///   <item>GetOrCreateAsync is the primary API — fetch-or-populate in one call,
///         preventing cache stampedes via built-in stampede protection.</item>
///   <item>Tags enable group invalidation — tag related entries and invalidate
///         the whole group when the underlying data changes.</item>
///   <item>Explicit Remove for targeted single-key invalidation.</item>
/// </list>
///
/// Typical usage pattern:
/// <code>
/// // Query handler — cache the result
/// return await _cache.GetOrCreateAsync(
///     key:     CacheKeys.Order(query.OrderId),
///     factory: ct => _repo.GetByIdAsync(query.OrderId, ct),
///     options: CacheEntryOptions.Default.WithTags(CacheKeys.Tags.Orders),
///     ct:      ct);
///
/// // Command handler — invalidate on mutation
/// await _cache.RemoveByTagAsync(CacheKeys.Tags.Orders, ct);
/// </code>
/// </summary>
public interface ICacheService
{
    /// <summary>
    /// Returns the cached value for <paramref name="key"/> if present;
    /// otherwise invokes <paramref name="factory"/>, caches the result,
    /// and returns it.
    ///
    /// HybridCache provides built-in stampede protection — concurrent
    /// calls for the same key during a cache miss share a single factory
    /// invocation rather than each hitting the database independently.
    /// </summary>
    ValueTask<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, ValueTask<T>> factory,
        CacheEntryOptions? options = null,
        CancellationToken ct = default);

    /// <summary>
    /// Returns the cached value or null if not present.
    /// Does not populate the cache on a miss — use when you want to
    /// check the cache without triggering a factory.
    /// </summary>
    ValueTask<T?> GetAsync<T>(
        string key,
        CancellationToken ct = default);

    /// <summary>
    /// Explicitly sets a value in the cache.
    /// Use sparingly — prefer <see cref="GetOrCreateAsync{T}"/> for
    /// most scenarios to avoid race conditions.
    /// </summary>
    ValueTask SetAsync<T>(
        string key,
        T value,
        CacheEntryOptions? options = null,
        CancellationToken ct = default);

    /// <summary>
    /// Removes a single entry by key from both L1 and L2.
    /// </summary>
    ValueTask RemoveAsync(
        string key,
        CancellationToken ct = default);

    /// <summary>
    /// Removes all entries sharing <paramref name="tag"/> from both L1 and L2.
    /// The primary invalidation mechanism for aggregate-level cache busting.
    /// </summary>
    ValueTask RemoveByTagAsync(
        string tag,
        CancellationToken ct = default);

    /// <summary>
    /// Removes all entries sharing any of the provided <paramref name="tags"/>.
    /// </summary>
    ValueTask RemoveByTagsAsync(
        IEnumerable<string> tags,
        CancellationToken ct = default);
}