using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;

namespace InfiniteLoop.Api.Infrastructure;

public static class OpenApiExtensions
{
    public const string DocumentName = "v1";

    public static IServiceCollection AddApiOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi(DocumentName, options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = "Infinite Loop Building Operations API",
                    Version = DocumentName,
                    Description = "Versioned contract for the web app. Errors are RFC 9457 ProblemDetails with a correlationId.",
                };
                return Task.CompletedTask;
            });

            options.AddSchemaTransformer((schema, context, _) =>
            {
                if (typeof(ProblemDetails).IsAssignableFrom(context.JsonTypeInfo.Type))
                {
                    schema.Properties ??= new Dictionary<string, IOpenApiSchema>();
                    schema.Properties["correlationId"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Description = "Identifier to quote when reporting a problem; it matches the X-Correlation-Id response header.",
                    };
                }

                return Task.CompletedTask;
            });
        });

        return services;
    }

    public static WebApplication MapApiOpenApi(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        return app;
    }
}
