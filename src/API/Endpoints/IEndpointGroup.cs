namespace API.Endpoints;

/// <summary>
/// Defines a feature group that logically owns a set of endpoints.
///
/// Implement once per feature folder. The group provides:
/// <list type="bullet">
///   <item><see cref="Prefix"/> — the route prefix shared by all endpoints
///         in this group, e.g. <c>"/orders"</c>.</item>
///   <item><see cref="Tag"/> — the Swagger/OpenAPI tag that groups all
///         operations under a named section in the docs UI.</item>
///   <item><see cref="ConfigureGroup"/> — optional hook to apply additional
///         conventions to the group's <see cref="RouteGroupBuilder"/> (e.g.
///         <c>.RequireAuthorization()</c>, rate limiting, caching).</item>
/// </list>
///
/// Example:
/// <code>
/// public sealed class OrdersGroup : IEndpointGroup
/// {
///     public string Prefix => "/orders";
///     public string Tag    => "Orders";
///
///     public RouteGroupBuilder ConfigureGroup(RouteGroupBuilder group) =>
///         group.RequireAuthorization();
/// }
/// </code>
/// </summary>
public interface IEndpointGroup
{
    /// <summary>
    /// Route prefix for all endpoints in this group.
    /// </summary>
    string Prefix { get; }

    /// <summary>
    /// OpenAPI tag applied to all operations in this group.
    /// </summary>
    string Tag { get; }

    /// <summary>
    /// Optional additional conventions applied to the group builder.
    /// Default implementation returns the group unchanged.
    /// Override to add auth, rate limiting, output caching, etc.
    /// </summary>
    RouteGroupBuilder ConfigureGroup(RouteGroupBuilder group) => group;
}