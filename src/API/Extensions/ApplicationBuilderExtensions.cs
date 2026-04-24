namespace API.Extensions;

public static class ApplicationBuilderExtensions
{
    public static IApplicationBuilder UseSwaggerWithUi(this WebApplication app)
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            var descriptions = app.DescribeApiVersions();
            foreach (var description in descriptions)
            {
                options.SwaggerEndpoint(
                    url: $"/swagger/{description.GroupName}/swagger.json", 
                    name: $"CleanArchitecture_Template API {description.GroupName.ToUpperInvariant()}");
            }

            // Pre-configure the Authorize dialog to use Bearer scheme.
            options.OAuthUsePkce();
            options.EnablePersistAuthorization();
            options.DisplayRequestDuration();
            options.DefaultModelsExpandDepth(-1);
        });

        return app;
    }
}