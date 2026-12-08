using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace InfiniteLoop.Api.Tests;

/// <summary>Deny by default (SEC-03): a new endpoint is protected unless someone deliberately makes it anonymous, and this list shows when they do.</summary>
public class AuthorizationConventionTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public void Every_api_endpoint_requires_authorization_unless_it_is_explicitly_anonymous()
    {
        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText?.StartsWith("/api/v1", StringComparison.Ordinal) == true)
            .ToList();

        Assert.NotEmpty(endpoints);
        foreach (var endpoint in endpoints)
        {
            var anonymous = endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null;
            var protectedEndpoint = endpoint.Metadata.GetMetadata<IAuthorizeData>() is not null;
            Assert.True(anonymous || protectedEndpoint, $"{endpoint.RoutePattern.RawText} has no authorization metadata.");
        }
    }

    [Fact]
    public void Only_these_api_endpoints_are_anonymous()
    {
        var anonymous = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText?.StartsWith("/api/v1", StringComparison.Ordinal) == true)
            .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(e => e.RoutePattern.RawText)
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.Equal(
            ["/api/v1/auth/antiforgery", "/api/v1/auth/sign-in", "/api/v1/system/info"],
            anonymous);
    }
}
