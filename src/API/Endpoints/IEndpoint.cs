namespace API.Endpoints;

/// <summary>
/// Marker interface for all minimal API endpoints.
/// Each implementation represents a single HTTP verb + route combination.
///
/// Implement this directly when the endpoint does not belong to a feature
/// group (e.g. health checks, root redirects).
///
/// For feature endpoints, implement <see cref="IEndpoint{TGroup}"/> instead
/// so the endpoint is automatically nested under the group's route prefix
/// and inherits its tag.
/// </summary>
public interface IEndpoint
{
    void MapEndpoint(IEndpointRouteBuilder app);
}

/// <summary>
/// Typed variant that associates an endpoint with a feature group.
/// The group's <see cref="IEndpointGroup.Prefix"/> and
/// <see cref="IEndpointGroup.Tag"/> are applied automatically by
/// <see cref="EndpointExtensions"/> — the endpoint only maps its own
/// relative route and verb.
/// </summary>
/// <typeparam name="TGroup">
/// The feature group this endpoint belongs to.
/// Must implement <see cref="IEndpointGroup"/>.
/// </typeparam>
public interface IEndpoint<TGroup> : IEndpoint where TGroup : IEndpointGroup;