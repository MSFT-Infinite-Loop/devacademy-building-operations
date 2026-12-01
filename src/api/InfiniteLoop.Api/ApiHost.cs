using InfiniteLoop.Api.Infrastructure;
using InfiniteLoop.Api.Infrastructure.Correlation;
using InfiniteLoop.Api.Infrastructure.Errors;
using InfiniteLoop.Api.Modules.System;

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

        builder.Services.AddApiHealth();
        builder.Services.AddApiErrorHandling();
        builder.Services.AddApiOpenApi();
        builder.Services.AddSingleton<IApiModule, SystemModule>();

        return builder;
    }

    public static WebApplication UseApiPipeline(this WebApplication app)
    {
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseMiddleware<NoStoreMiddleware>();
        app.UseApiErrorHandling();
        return app;
    }

    public static WebApplication MapApi(this WebApplication app)
    {
        app.MapApiHealth();
        app.MapApiOpenApi();

        var v1 = app.MapGroup("/api/v1");
        v1.ProducesProblem(StatusCodes.Status500InternalServerError);
        foreach (var module in app.Services.GetServices<IApiModule>())
        {
            module.MapEndpoints(v1);
        }

        return app;
    }
}
