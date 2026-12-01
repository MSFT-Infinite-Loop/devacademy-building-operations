using Microsoft.Net.Http.Headers;

namespace InfiniteLoop.Api.Infrastructure;

/// <summary>Marks an endpoint whose response may be stored by caches; every other API response is sent with <c>no-store</c>.</summary>
public sealed class AllowCachingMetadata;

public static class NoStoreExtensions
{
    public static TBuilder AllowCaching<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder => builder.WithMetadata(new AllowCachingMetadata());
}

/// <summary>
/// Stops the Next.js data cache, proxies and browsers from sharing personalised responses between users.
/// It covers every <c>/api</c> response, which is a superset of the authenticated ones.
/// </summary>
public sealed class NoStoreMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                if (!headers.ContainsKey(HeaderNames.CacheControl)
                    && context.GetEndpoint()?.Metadata.GetMetadata<AllowCachingMetadata>() is null)
                {
                    headers.CacheControl = "no-store";
                }

                return Task.CompletedTask;
            });
        }

        return next(context);
    }
}
