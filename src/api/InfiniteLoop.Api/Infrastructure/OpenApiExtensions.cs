using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;

namespace InfiniteLoop.Api.Infrastructure;

public static class OpenApiExtensions
{
    public const string DocumentName = "v1";
    public const string SessionCookieScheme = "sessionCookie";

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
                    Description = "Versioned contract for the web app. Errors are RFC 9457 ProblemDetails with a correlationId. "
                        + "The web app reaches the API on its own origin over HTTPS. Auth writes need a fresh antiforgery token: call GET /api/v1/auth/antiforgery, "
                        + "then send the XSRF-TOKEN cookie value as the X-XSRF-TOKEN header.",
                };

                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes[SessionCookieScheme] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.ApiKey,
                    In = ParameterLocation.Cookie,
                    Name = "__Host-session",
                    Description = "HttpOnly, Secure, SameSite=Lax session cookie set by POST /api/v1/auth/sign-in. Browser code never reads it.",
                };
                return Task.CompletedTask;
            });

            options.AddOperationTransformer((operation, context, _) =>
            {
                var metadata = context.Description.ActionDescriptor.EndpointMetadata;
                if (metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any() && context.Document is { } document)
                {
                    operation.Security ??= [];
                    operation.Security.Add(new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference(SessionCookieScheme, document)] = [],
                    });
                }

                if (operation.Responses is { } responses && responses.TryGetValue("429", out var tooMany) && tooMany is OpenApiResponse tooManyResponse)
                {
                    tooManyResponse.Headers ??= new Dictionary<string, IOpenApiHeader>();
                    tooManyResponse.Headers["Retry-After"] = new OpenApiHeader
                    {
                        Description = "Seconds to wait before trying again.",
                        Schema = new OpenApiSchema { Type = JsonSchemaType.Integer },
                    };
                }
                if (context.Description.HttpMethod == HttpMethods.Post && context.Description.RelativePath?.StartsWith("api/v1/auth/", StringComparison.Ordinal) == true)
                {
                    operation.Parameters ??= [];
                    operation.Parameters.Add(new OpenApiParameter
                    {
                        Name = "X-XSRF-TOKEN",
                        In = ParameterLocation.Header,
                        Required = true,
                        Description = "The XSRF-TOKEN cookie value from a fresh GET /api/v1/auth/antiforgery, fetched with the current session. Missing or invalid gives 400 (problem type antiforgery-invalid).",
                        Schema = new OpenApiSchema { Type = JsonSchemaType.String },
                    });
                }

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
            app.MapOpenApi().AllowAnonymous();
        }

        return app;
    }
}
