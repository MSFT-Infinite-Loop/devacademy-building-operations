using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using InfiniteLoop.Api.Infrastructure.Correlation;

namespace InfiniteLoop.Api.Tests;

public abstract class ErrorMatrixTests(HttpClient client)
{
    private static readonly string[] ForbiddenFragments =
    [
        "secret internal detail",
        "InvalidOperationException",
        "StackTrace",
        "   at ",
        "InfiniteLoop.Api.",
    ];

    public static TheoryData<string, string, HttpStatusCode> Failures => new()
    {
        { "GET", "/api/v1/__test/conflict", HttpStatusCode.Conflict },
        { "GET", "/api/v1/__test/rule", HttpStatusCode.UnprocessableEntity },
        { "GET", "/api/v1/__test/boom", HttpStatusCode.InternalServerError },
        { "GET", "/api/v1/__test/unauthorized", HttpStatusCode.Unauthorized },
        { "GET", "/api/v1/__test/forbidden", HttpStatusCode.Forbidden },
        { "GET", "/api/v1/does-not-exist", HttpStatusCode.NotFound },
    };

    [Theory]
    [MemberData(nameof(Failures))]
    public async Task Failure_is_returned_as_problem_details_with_correlation_id_and_no_internals(
        string method, string path, HttpStatusCode expected)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        var response = await client.SendAsync(request);

        await AssertProblemAsync(response, expected);
    }

    [Fact]
    public async Task Conflict_and_rule_violation_return_the_domain_message_as_detail()
    {
        using var conflict = await ReadProblemAsync("/api/v1/__test/conflict");
        using var rule = await ReadProblemAsync("/api/v1/__test/rule");

        Assert.Equal("The work order was changed by someone else.", conflict.RootElement.GetProperty("detail").GetString());
        Assert.Equal("conflict", conflict.RootElement.GetProperty("type").GetString());
        Assert.Equal("A lease cannot overlap an existing lease.", rule.RootElement.GetProperty("detail").GetString());
        Assert.Equal("domain-rule", rule.RootElement.GetProperty("type").GetString());
    }

    [Fact]
    public async Task Invalid_body_returns_400_with_field_errors()
    {
        var response = await client.PostAsJsonAsync("/api/v1/__test/validate", new { name = "far too long", quantity = 99 });

        using var problem = await AssertProblemAsync(response, HttpStatusCode.BadRequest);
        var errors = problem.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("name", out _) || errors.TryGetProperty("Name", out _));
        Assert.True(errors.TryGetProperty("quantity", out _) || errors.TryGetProperty("Quantity", out _));
    }

    [Fact]
    public async Task Malformed_json_returns_400_problem_details()
    {
        using var content = new StringContent("{ not json", Encoding.UTF8, "application/json");

        var response = await client.PostAsync("/api/v1/__test/validate", content);

        using var problem = await AssertProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.NotNull(problem);
    }

    private async Task<JsonDocument> ReadProblemAsync(string path)
    {
        var response = await client.GetAsync(path);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    private static async Task<JsonDocument> AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadAsStringAsync();
        foreach (var fragment in ForbiddenFragments)
        {
            Assert.DoesNotContain(fragment, body, StringComparison.Ordinal);
        }

        var problem = JsonDocument.Parse(body);
        Assert.Equal((int)expected, problem.RootElement.GetProperty("status").GetInt32());
        Assert.Equal(
            Assert.Single(response.Headers.GetValues(CorrelationIds.HeaderName)),
            problem.RootElement.GetProperty("correlationId").GetString());
        return problem;
    }
}

public sealed class ErrorMatrixProductionTests(ErrorTestFactory factory)
    : ErrorMatrixTests(factory.CreateClient()), IClassFixture<ErrorTestFactory>;

public sealed class ErrorMatrixDevelopmentTests(DevelopmentErrorTestFactory factory)
    : ErrorMatrixTests(factory.CreateClient()), IClassFixture<DevelopmentErrorTestFactory>;
