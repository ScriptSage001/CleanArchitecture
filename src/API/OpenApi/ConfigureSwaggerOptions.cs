using Asp.Versioning.ApiExplorer;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace API.OpenApi;

/// <summary>
/// Dynamically generates one Swagger document per discovered API version.
/// Implements <see cref="IConfigureOptions{TOptions}"/> so it runs after
/// <see cref="IApiVersionDescriptionProvider"/> is fully populated — this
/// is the correct pattern for versioned Swagger with <c>Asp.Versioning</c>.
///
/// Each document gets:
/// <list type="bullet">
///   <item>A descriptive <see cref="OpenApiInfo"/> with version label.</item>
///   <item>A Bearer JWT <see cref="OpenApiSecurityScheme"/> so Swagger UI
///         shows the Authorize button and stamps the scheme on secured ops.</item>
/// </list>
/// </summary>
public sealed class ConfigureSwaggerOptions(IApiVersionDescriptionProvider provider)
    : IConfigureOptions<SwaggerGenOptions>
{
    private const string BearerScheme = "Bearer";

    public void Configure(SwaggerGenOptions options)
    {
        // One document per version — Swagger UI shows a dropdown.
        foreach (var description in provider.ApiVersionDescriptions)
            options.SwaggerDoc(description.GroupName, CreateInfo(description));

        // JWT Bearer security definition — shown once, applied per-operation
        // by AuthOperationFilter.
        options.AddSecurityDefinition(BearerScheme, new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Description = "Enter the Bearer token: **Bearer {token}**",
            In = ParameterLocation.Header,
            Type = SecuritySchemeType.Http,
            Scheme = BearerScheme,
            BearerFormat = "JWT"
        });

        // Apply auth + version filters to every operation.
        options.OperationFilter<AuthOperationFilter>();
        options.OperationFilter<ApiVersionOperationFilter>();

        // Include XML comments if the project emits them.
        var xmlFile = $"{typeof(ConfigureSwaggerOptions).Assembly.GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
        if (File.Exists(xmlPath))
            options.IncludeXmlComments(xmlPath);
    }

    private static OpenApiInfo CreateInfo(ApiVersionDescription description)
    {
        var info = new OpenApiInfo
        {
            Title = "Clean Architecture Template API",
            Version = description.GroupName,
            Description = "Clean Architecture Minimal API",
            Contact = new OpenApiContact
            {
                Name = "Kaustab Samanta",
                Email = "scriptsage001@gmail.com"
            }
        };

        if (description.IsDeprecated)
            info.Description += " — **This API version is deprecated.**";

        return info;
    }
}