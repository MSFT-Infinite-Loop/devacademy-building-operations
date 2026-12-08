using System.ComponentModel.DataAnnotations;
using InfiniteLoop.Api.Infrastructure;
using InfiniteLoop.Api.Infrastructure.Errors;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace InfiniteLoop.Api.Tests;

public sealed record ValidatedBody([property: Required, StringLength(5)] string? Name, [property: Range(1, 10)] int Quantity);

public sealed class ErrorTestModule : IApiModule
{
    public void MapEndpoints(RouteGroupBuilder v1)
    {
        var group = v1.MapGroup("/__test").AllowAnonymous();

        group.MapGet("/conflict", IResult () => throw new DomainConflictException("The work order was changed by someone else."));
        group.MapGet("/rule", IResult () => throw new DomainRuleViolationException("A lease cannot overlap an existing lease."));
        group.MapGet("/boom", IResult () => throw new InvalidOperationException("secret internal detail"));
        group.MapGet("/unauthorized", () => Results.Unauthorized());
        group.MapGet("/forbidden", () => Results.StatusCode(StatusCodes.Status403Forbidden));
        group.MapPost("/validate", (ValidatedBody body) => TypedResults.Ok(body));
        group.MapGet("/cacheable", () => Results.Ok("cacheable")).AllowCaching();
    }
}

public class ErrorTestFactory : ApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureServices(services =>
        {
            services.AddSingleton<IApiModule, ErrorTestModule>();
            services.AddValidation();
        });
    }
}

public sealed class DevelopmentErrorTestFactory : ErrorTestFactory
{
    protected override string EnvironmentName => "Development";
}
