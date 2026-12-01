using System.Reflection;
using InfiniteLoop.Api.Infrastructure;

namespace InfiniteLoop.Api.Modules.System;

public sealed record SystemInfo(string Name, string Version);

public sealed class SystemModule : IApiModule
{
    private static readonly SystemInfo Info = new(
        "Infinite Loop Building Operations API",
        typeof(SystemModule).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "unknown");

    public void MapEndpoints(RouteGroupBuilder v1)
    {
        var group = v1.MapGroup("/system").WithTags("System");

        group.MapGet("/info", () => TypedResults.Ok(Info))
            .WithName("GetSystemInfo")
            .WithSummary("Name and build version of the running API, for smoke checks")
            .AllowAnonymous();
    }
}
