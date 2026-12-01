using System.Net;
using System.Net.Http.Json;
using InfiniteLoop.Api.Infrastructure.Correlation;
using InfiniteLoop.Api.Modules.System;

namespace InfiniteLoop.Api.Tests;

public class BaselineEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient client = factory.CreateClient();

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task Health_endpoints_report_healthy_without_authentication(string path)
    {
        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task System_info_returns_name_and_version()
    {
        var info = await client.GetFromJsonAsync<SystemInfo>("/api/v1/system/info");

        Assert.NotNull(info);
        Assert.Equal("Infinite Loop Building Operations API", info.Name);
        Assert.StartsWith("0.1.0", info.Version, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Response_carries_a_generated_correlation_id_when_none_is_supplied()
    {
        var response = await client.GetAsync("/api/v1/system/info");

        var id = Assert.Single(response.Headers.GetValues(CorrelationIds.HeaderName));
        Assert.Matches("^[0-9a-f]{32}$", id);
    }

    [Fact]
    public async Task Response_echoes_an_acceptable_supplied_correlation_id()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/system/info");
        request.Headers.Add(CorrelationIds.HeaderName, "web-4f2a.1_x");

        var response = await client.SendAsync(request);

        Assert.Equal("web-4f2a.1_x", Assert.Single(response.Headers.GetValues(CorrelationIds.HeaderName)));
    }

    [Theory]
    [InlineData("has space")]
    [InlineData("semi;colon")]
    [InlineData("0123456789012345678901234567890123456789012345678901234567890123456789")]
    public async Task Response_replaces_an_unacceptable_supplied_correlation_id(string supplied)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/system/info");
        request.Headers.TryAddWithoutValidation(CorrelationIds.HeaderName, supplied);

        var response = await client.SendAsync(request);

        var id = Assert.Single(response.Headers.GetValues(CorrelationIds.HeaderName));
        Assert.NotEqual(supplied, id);
        Assert.Matches("^[0-9a-f]{32}$", id);
    }
}
