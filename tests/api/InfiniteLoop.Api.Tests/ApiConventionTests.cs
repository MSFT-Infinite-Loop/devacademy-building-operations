using System.Net;
using System.Text.Json;

namespace InfiniteLoop.Api.Tests;

public class CacheControlTests(ErrorTestFactory factory) : IClassFixture<ErrorTestFactory>
{
    private readonly HttpClient client = factory.CreateClient();

    [Theory]
    [InlineData("/api/v1/system/info")]
    [InlineData("/api/v1/__test/conflict")]
    [InlineData("/api/v1/__test/boom")]
    [InlineData("/api/v1/does-not-exist")]
    public async Task Api_responses_are_not_stored_by_default(string path)
    {
        var response = await client.GetAsync(path);

        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task Endpoint_marked_cacheable_is_not_forced_to_no_store()
    {
        var response = await client.GetAsync("/api/v1/__test/cacheable");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null(response.Headers.CacheControl);
    }
}

public sealed class OpenApiDocumentTests(DevelopmentApiFactory development, ApiFactory production)
    : IClassFixture<DevelopmentApiFactory>, IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Development_serves_the_v1_document_with_conventions_applied()
    {
        var response = await development.CreateClient().GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;
        Assert.Equal("v1", root.GetProperty("info").GetProperty("version").GetString());
        Assert.True(root.GetProperty("paths").TryGetProperty("/api/v1/system/info", out var operation));
        Assert.True(operation.GetProperty("get").GetProperty("responses").TryGetProperty("500", out _));
        Assert.True(root.GetProperty("components").GetProperty("schemas").GetProperty("ProblemDetails")
            .GetProperty("properties").TryGetProperty("correlationId", out _));
    }

    [Fact]
    public async Task Production_does_not_serve_the_document()
    {
        var response = await production.CreateClient().GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
