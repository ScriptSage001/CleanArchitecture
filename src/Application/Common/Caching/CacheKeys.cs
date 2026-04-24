using System.IO.Hashing;
using System.Text;
using System.Text.Json;

namespace Application.Common.Caching;

/// <summary>
/// Centralised cache key and tag definitions.
///
/// Keeping keys here prevents magic strings scattered across handlers,
/// ensures consistent key formatting, and makes cache invalidation
/// straightforward — search for usages of a key method to find every
/// place that reads or writes a given cache entry.
///
/// Convention:
///   Keys  → "{entity}:{id}"         e.g. "order:3fa85f64"
///   Tags  → "{entity}s"             e.g. "orders"
///   Lists → "{entity}s:list:{hash}" e.g. "orders:list:page1-size20"
/// </summary>
public static class CacheKeys
{
    #region Orders

    public static string Order(Guid id) => $"order:{id}";
    public static string OrderList(string suffix) => $"orders:list:{suffix}";

    #endregion Orders

    #region Users

    public static string User(Guid id) => $"user:{id}";
    public static string UserList(string suffix) => $"users:list:{suffix}";

    #endregion Users

    /// <summary>
    /// Tags
    /// Used with RemoveByTagAsync for group invalidation
    /// </summary>
    public static class Tags
    {
        public const string Orders = "orders";
        public const string Users = "users";
    }

    /// <summary>
    /// Generates a stable, short hash string from an object's properties.
    /// Use for list/paged query cache keys where the full query params
    /// are too long to embed directly in the key.
    ///
    /// <code>
    /// var key = CacheKeys.OrderList(CacheKeys.HashOf(query));
    /// </code>
    /// </summary>
    public static string HashOf(object obj)
    {
        var json = JsonSerializer.Serialize(obj);
        var hash = XxHash32.HashToUInt32(Encoding.UTF8.GetBytes(json));
        return hash.ToString("x8");
    }
}