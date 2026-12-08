using InfiniteLoop.Api.Infrastructure;
using InfiniteLoop.Api.Infrastructure.Correlation;
using InfiniteLoop.Api.Infrastructure.Errors;
using InfiniteLoop.Api.Modules.Access;
using InfiniteLoop.Api.Modules.Auth;
using InfiniteLoop.Api.Modules.System;
using InfiniteLoop.Api.Persistence;

namespace InfiniteLoop.Api;

public static class ApiHost
{
    public static WebApplicationBuilder AddApiServices(this WebApplicationBuilder builder)
    {
        builder.Logging.AddJsonConsole(options =>
        {
            options.IncludeScopes = true;
            options.UseUtcTimestamp = true;
            options.TimestampFormat = "O";
        });

        builder.Services.AddApiForwardedHeaders();
        builder.Services.AddApiHealth();
        builder.Services.AddApiErrorHandling();
        builder.Services.AddApiOpenApi();
        builder.Services.AddApiPersistence();
        builder.Services.AddApiAuth();
        builder.Services.AddApiAccess();
        builder.Services.AddSingleton<IApiModule, SystemModule>();
        builder.Services.AddSingleton<IApiModule, AuthModule>();
        builder.Services.AddSingleton<IApiModule, AccessModule>();

        return builder;
    }

    public static WebApplication UseApiPipeline(this WebApplication app)
    {
        app.UseForwardedHeaders();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseMiddleware<NoStoreMiddleware>();
        app.UseApiErrorHandling();
        app.UseAuthentication();
        app.UseAuthorization();
        return app;
    }

    public static WebApplication MapApi(this WebApplication app)
    {
        app.MapApiHealth();
        app.MapApiOpenApi();

        // Deny by default: every endpoint in this group needs a signed-in user unless it opts out with AllowAnonymous().
        var v1 = app.MapGroup("/api/v1").RequireAuthorization();
        v1.ProducesProblem(StatusCodes.Status500InternalServerError);
        foreach (var module in app.Services.GetServices<IApiModule>())
        {
            module.MapEndpoints(v1);
        }

        return app;
    }
}
