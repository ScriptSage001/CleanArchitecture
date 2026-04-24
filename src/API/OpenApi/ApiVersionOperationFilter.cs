using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Text.Json.Nodes;

namespace API.OpenApi;

/// <summary>
/// Adds the <c>api-version</c> header parameter to every Swagger operation
/// when header-based versioning is active.
///
/// This ensures Swagger UI shows the version input field so testers can
/// switch API versions without changing the URL.
/// </summary>
public sealed class ApiVersionOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        operation.Parameters ??= [];

        // Avoid duplicating if already present (e.g. added by versioning middleware).
        if (operation.Parameters.Any(p =>
                p.Name == "api-version" &&
                p.In == ParameterLocation.Header))
            return;

        operation.Parameters.Add(new OpenApiParameter
        {
            Name = "api-version",
            In = ParameterLocation.Header,
            Required = false,
            Description = "API version. Defaults to the latest version if omitted.",
            Schema = new OpenApiSchema 
            { 
                Type = JsonSchemaType.String, 
                Example = JsonValue.Create("1.0")
            }
        });
    }
}