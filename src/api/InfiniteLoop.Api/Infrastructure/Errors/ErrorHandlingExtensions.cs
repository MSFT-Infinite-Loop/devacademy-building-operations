using System.Text.Json.Serialization;
using InfiniteLoop.Api.Infrastructure.Correlation;
using Microsoft.AspNetCore.Http.Json;

namespace InfiniteLoop.Api.Infrastructure.Errors;

public static class ErrorHandlingExtensions
{
    public static IServiceCollection AddApiErrorHandling(this IServiceCollection services)
    {
        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = context =>
                context.ProblemDetails.Extensions["correlationId"] = context.HttpContext.GetCorrelationId());

        services.AddExceptionHandler<DomainExceptionHandler>();
        services.AddValidation();

        // Bad-request handling must behave the same in every environment (the default differs in Development).
        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);

        services.Configure<JsonOptions>(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        return services;
    }

    public static WebApplication UseApiErrorHandling(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        return app;
    }
}
