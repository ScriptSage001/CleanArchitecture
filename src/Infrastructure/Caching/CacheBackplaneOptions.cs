namespace Infrastructure.Caching;

/// <summary>
/// Configuration for the Redis pub/sub backplane.
/// Bound from appsettings "Cache:Backplane" section.
/// </summary>
public sealed class CacheBackplaneOptions
{
    public const string SectionName = "Cache:Backplane";

    /// <summary>
    /// Redis pub/sub channel name all instances publish to and subscribe from.
    /// Should be unique per application to avoid cross-app interference
    /// when multiple apps share a Redis instance.
    /// Default: "cache:invalidation"
    /// </summary>
    public string ChannelName { get; init; } = "cache:invalidation";
}