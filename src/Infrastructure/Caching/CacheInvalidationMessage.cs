namespace Infrastructure.Caching;

/// <summary>
/// Message published to the Redis backplane channel when a cache entry
/// or tag group is invalidated on any instance.
/// All other instances receive this and bust their own L1 accordingly.
/// </summary>
internal sealed record CacheInvalidationMessage
{
    /// <summary>
    /// The instance that published this invalidation.
    /// </summary>
    public string PublisherId { get; init; } = string.Empty;

    /// <summary>
    /// Invalidation type — drives how receivers handle the message.
    /// </summary>
    public InvalidationType Type { get; init; }

    /// <summary>
    /// The specific key to invalidate.
    /// Populated when <see cref="Type"/> is <see cref="InvalidationType.Key"/>.
    /// </summary>
    public string? Key { get; init; }

    /// <summary>
    /// The tag to invalidate — all entries sharing this tag are busted.
    /// Populated when <see cref="Type"/> is <see cref="InvalidationType.Tag"/>.
    /// </summary>
    public string? Tag { get; init; }
}

internal enum InvalidationType
{
    Key,
    Tag
}