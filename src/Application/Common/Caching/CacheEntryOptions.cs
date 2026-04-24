using Application.Common.Abstractions;

namespace Application.Common.Caching;

/// <summary>
/// Per-call cache options passed to <see cref="ICacheService"/> methods.
/// Keeps the Application layer free of any HybridCache / Infra dependency
/// while still exposing the full feature set (TTL, tags, local-only).
/// </summary>
public sealed class CacheEntryOptions
{
    /// <summary>
    /// How long the entry lives in both L1 (memory) and L2 (Redis).
    /// Null uses the globally configured default TTL.
    /// </summary>
    public TimeSpan? Expiry { get; init; }

    /// <summary>
    /// How long the entry lives in L1 (memory) only.
    /// Must be less than or equal to <see cref="Expiry"/>.
    /// Null uses the globally configured local TTL.
    /// </summary>
    public TimeSpan? LocalExpiry { get; init; }

    /// <summary>
    /// Tags associated with this entry.
    /// Use <see cref="ICacheService.RemoveByTagAsync"/> to invalidate all
    /// entries sharing a tag in one call — e.g. invalidate all "orders"
    /// entries when any order is modified.
    /// </summary>
    public IReadOnlyList<string> Tags { get; init; } = [];

    #region Common presets — use these for consistency across the codebase

    /// <summary>
    /// Short-lived entry — 1 minute. Good for volatile lookups.
    /// </summary>
    public static readonly CacheEntryOptions Short = new()
    { 
        Expiry = TimeSpan.FromMinutes(1) 
    };

    /// <summary>
    /// Standard entry — 5 minutes. Default for most queries.
    /// </summary>
    public static readonly CacheEntryOptions Default = new()
    { 
        Expiry = TimeSpan.FromMinutes(5) 
    };

    /// <summary>
    /// Long-lived entry — 30 minutes. Good for reference data.
    /// </summary>
    public static readonly CacheEntryOptions Long = new()
    { 
        Expiry = TimeSpan.FromMinutes(30) 
    };

    /// <summary>
    /// Very long-lived entry — 24 hours. Good for near-static data.
    /// </summary>
    public static readonly CacheEntryOptions Day = new()
    { 
        Expiry = TimeSpan.FromHours(24) 
    };

    #endregion Common presets — use these for consistency across the codebase

    #region Fluent builder methods

    public CacheEntryOptions WithExpiry(TimeSpan expiry) =>
        new() { Expiry = expiry, LocalExpiry = LocalExpiry, Tags = Tags };

    public CacheEntryOptions WithLocalExpiry(TimeSpan localExpiry) =>
        new() { Expiry = Expiry, LocalExpiry = localExpiry, Tags = Tags };

    public CacheEntryOptions WithTags(params string[] tags) =>
        new() { Expiry = Expiry, LocalExpiry = LocalExpiry, Tags = tags };

    #endregion Fluent builder methods
}