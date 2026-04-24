using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace API.OpenApi;

/// <summary>
/// Stamps the Bearer JWT security requirement on every Swagger operation
/// whose endpoint has <c>[Authorize]</c> or <c>.RequireAuthorization()</c>
/// and is not explicitly marked with <c>[AllowAnonymous]</c>.
///
/// This means:
/// <list type="bullet">
///   <item>Protected endpoints show a padlock icon in Swagger UI.</item>
///   <item>The Authorize button pre-fills the Bearer scheme.</item>
///   <item>Anonymous endpoints (login, register, health) show no padlock.</item>
/// </list>
/// </summary>
public sealed class AuthOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        // Check for [AllowAnonymous] on the endpoint or its declaring type.
        var hasAllowAnonymous =
            context.MethodInfo.GetCustomAttributes(true)
                   .OfType<AllowAnonymousAttribute>()
                   .Any()
            || (context.MethodInfo.DeclaringType?.GetCustomAttributes(true)
                       .OfType<AllowAnonymousAttribute>()
                       .Any() ?? false);
 
        if (hasAllowAnonymous) return;
 
        // Check for [Authorize] on the endpoint or its declaring type.
        var hasAuthorize =
            context.MethodInfo.GetCustomAttributes(true)
                   .OfType<AuthorizeAttribute>()
                   .Any()
            || (context.MethodInfo.DeclaringType?.GetCustomAttributes(true)
                       .OfType<AuthorizeAttribute>()
                       .Any() ?? false);
 
        // Also check endpoint metadata for .RequireAuthorization() on minimal APIs.
        var hasRequireAuthorization =
            context.ApiDescription.ActionDescriptor.EndpointMetadata
                   .OfType<IAuthorizeData>()
                   .Any();
 
        if (!hasAuthorize && !hasRequireAuthorization) return;

        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
        });

        // Append 401/403 responses if not already documented.
        operation.Responses.TryAdd("401", new OpenApiResponse
            { Description = "Unauthorised — valid Bearer token required" });
        operation.Responses.TryAdd("403", new OpenApiResponse
            { Description = "Forbidden — insufficient permissions" });
    }
}