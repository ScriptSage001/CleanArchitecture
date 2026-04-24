namespace API.Endpoints.Users;

/// <summary>
/// Groups all User endpoints under <c>/users</c> with the "Users" tag.
/// All endpoints in this group require authentication.
/// </summary>
public sealed class UsersGroup : IEndpointGroup
{
    public string Prefix => Prefixes.Users;
    public string Tag => Tags.Users;

    public RouteGroupBuilder ConfigureGroup(RouteGroupBuilder group) => group;
}