using API.Endpoints;
using Asp.Versioning;
using Asp.Versioning.Builder;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Reflection;

namespace API.Extensions;

public static class EndpointExtensions
{
    /// <summary>
    /// Scans <paramref name="assembly"/> for all <see cref="IEndpoint"/>
    /// implementations and registers them in the DI container so they can
    /// be resolved and mapped at startup.
    ///
    /// Call from <c>Program.cs</c> before <c>builder.Build()</c>:
    /// <code>
    /// builder.Services.AddEndpoints(typeof(Program).Assembly);
    /// </code>
    /// </summary>
    public static IServiceCollection AddEndpoints(
        this IServiceCollection services,
        Assembly assembly)
    {
        var endpointDescriptors = assembly
            .GetExportedTypes()
            .Where(t => t is { IsAbstract: false, IsInterface: false }
                        && t.IsAssignableTo(typeof(IEndpoint)))
            .Select(type => ServiceDescriptor.Transient(typeof(IEndpoint), type))
            .ToArray();

        services.TryAddEnumerable(endpointDescriptors);

        // Register groups so ConfigureGroup conventions can be resolved.
        var groupDescriptors = assembly
            .GetExportedTypes()
            .Where(t => t is { IsAbstract: false, IsInterface: false }
                        && t.IsAssignableTo(typeof(IEndpointGroup)))
            .Select(type => ServiceDescriptor.Singleton(typeof(IEndpointGroup), type))
            .ToArray();

        services.TryAddEnumerable(groupDescriptors);

        return services;
    }

    /// <summary>
    /// Resolves all registered <see cref="IEndpoint"/> implementations and
    /// maps them onto versioned route groups.
    ///
    /// Endpoints that implement <see cref="IEndpoint{TGroup}"/> are nested
    /// under their feature group's prefix and tag.
    /// Bare <see cref="IEndpoint"/> implementations are mapped directly onto
    /// the versioned group root.
    ///
    /// Call from <c>Program.cs</c> after <c>builder.Build()</c>:
    /// <code>
    /// app.MapEndpoints(versionSet);
    /// </code>
    /// </summary>
    public static IApplicationBuilder MapEndpoints(
        this WebApplication app,
        ApiVersionSet versionSet,
        string routePrefix = "/api")
    {
        var endpoints = app.Services.GetRequiredService<IEnumerable<IEndpoint>>();
        var groups = app.Services.GetRequiredService<IEnumerable<IEndpointGroup>>()
                           .ToDictionary(g => g.GetType());

        // Build one versioned RouteGroupBuilder per API version.
        // Versions are discovered from the ApiVersionSet.
        var versionedRoots = BuildVersionedRoots(app, versionSet, routePrefix);

        // Cache: group type → (v1 builder, v2 builder, …)
        // Each group prefix is applied under each version root.
        var groupBuilders = new Dictionary<Type, Dictionary<int, RouteGroupBuilder>>();

        foreach (var (groupType, group) in groups)
        {
            groupBuilders[groupType] = [];

            foreach (var (version, root) in versionedRoots)
            {
                var builder = root
                    .MapGroup(group.Prefix)
                    .WithTags(group.Tag)
                    .WithApiVersionSet(versionSet);

                // Let the group apply its own conventions (auth, caching…).
                builder = group.ConfigureGroup(builder);

                groupBuilders[groupType][version] = builder;
            }
        }

        // Map each endpoint onto the correct builder.
        foreach (var endpoint in endpoints)
        {
            var endpointType = endpoint.GetType();

            // Detect IEndpoint<TGroup> via interface inspection.
            var groupInterface = endpointType
                .GetInterfaces()
                .FirstOrDefault(i =>
                    i.IsGenericType &&
                    i.GetGenericTypeDefinition() == typeof(IEndpoint<>));

            if (groupInterface is not null)
            {
                var groupType = groupInterface.GetGenericArguments()[0];

                if (groupBuilders.TryGetValue(groupType, out var versionMap))
                {
                    // Map onto every version's group builder.
                    // The endpoint itself controls which versions it supports
                    // via .HasApiVersion() inside MapEndpoint.
                    foreach (var (_, groupBuilder) in versionMap)
                        endpoint.MapEndpoint(groupBuilder);
                }
            }
            else
            {
                // Bare IEndpoint — map onto every version root.
                foreach (var (_, root) in versionedRoots)
                    endpoint.MapEndpoint(root);
            }
        }

        return app;
    }

    #region Private helpers

    private static Dictionary<int, RouteGroupBuilder> BuildVersionedRoots(
        WebApplication app,
        ApiVersionSet versionSet,
        string routePrefix)
    {
        // Discover all registered versions from configuration.
        // Versions are declared in Program.cs when building the ApiVersionSet.
        // We read them back via the IApiVersioningFeature.
        // Conventionally we support v1 and v2; extend as needed.
        var versions = new[] { 1, 2 };  // extend when adding new API versions

        var roots = new Dictionary<int, RouteGroupBuilder>();

        foreach (var v in versions)
        {
            roots[v] = app
                .MapGroup($"{routePrefix}/v{v}")
                .WithApiVersionSet(versionSet)
                .HasApiVersion(new ApiVersion(v));
        }

        return roots;
    }

    #endregion Private helpers
}