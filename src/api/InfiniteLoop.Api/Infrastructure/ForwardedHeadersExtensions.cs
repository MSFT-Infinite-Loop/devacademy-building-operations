using System.Net;
using Microsoft.AspNetCore.HttpOverrides;

namespace InfiniteLoop.Api.Infrastructure;

/// <summary>
/// Honours X-Forwarded-For and X-Forwarded-Proto only from trusted proxies, so the API can tell a request arrived over HTTPS
/// at the browser-facing origin and can partition rate limits by the real client address. By default only loopback is trusted.
/// A compose stack or hosted proxy adds its network under <c>ForwardedHeaders:KnownNetworks</c> (CIDR) or <c>ForwardedHeaders:KnownProxies</c>.
/// </summary>
public static class ForwardedHeadersExtensions
{
    public static IServiceCollection AddApiForwardedHeaders(this IServiceCollection services)
    {
        services.AddOptions<ForwardedHeadersOptions>().Configure<IConfiguration>((options, configuration) =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 1;

            foreach (var network in configuration.GetSection("ForwardedHeaders:KnownNetworks").Get<string[]>() ?? [])
            {
                options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
            }

            foreach (var proxy in configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [])
            {
                options.KnownProxies.Add(IPAddress.Parse(proxy));
            }
        });

        return services;
    }
}
