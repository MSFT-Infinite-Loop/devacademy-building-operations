using System.Net;
using System.Net.Http.Json;
using InfiniteLoop.Api.Persistence;
using Microsoft.AspNetCore.Mvc;

namespace InfiniteLoop.Api.Tests;

/// <summary>Spec acceptance criterion 4 and SEC-12: 429 with Retry-After, and normal traffic unaffected. Limits are 3 per account and 8 per address.</summary>
public class RateLimitTests
{
    private const string WrongPassword = "not-the-password-0000";

    private static async Task<ProblemDetails> ProblemAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<ProblemDetails>() ?? throw new InvalidOperationException("No ProblemDetails body.");

    private static void AssertRateLimited(HttpResponseMessage response, ProblemDetails problem, TestBrowser browser)
    {
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        var wait = response.Headers.RetryAfter?.Delta ?? throw new InvalidOperationException("No Retry-After header.");
        Assert.InRange(wait.TotalSeconds, 1, 60);
        Assert.Equal("rate-limited", problem.Type);
        Assert.NotNull(problem.Extensions["correlationId"]);
        Assert.Null(browser.Cookie("__Host-session"));
    }

    [Fact]
    public async Task The_same_account_from_the_same_address_is_limited_after_three_attempts()
    {
        await using var factory = new RateLimitedApiFactory();
        var browser = factory.NewBrowser();

        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await browser.SignInAsync(TestAccounts.AnaEmail, WrongPassword)).StatusCode);
        }

        var limited = await browser.SignInAsync(TestAccounts.AnaEmail, WrongPassword);

        AssertRateLimited(limited, await ProblemAsync(limited), browser);
    }

    [Fact]
    public async Task A_limited_account_is_refused_even_with_the_correct_password()
    {
        await using var factory = new RateLimitedApiFactory();
        var browser = factory.NewBrowser();
        for (var i = 0; i < 3; i++)
        {
            await browser.SignInAsync(TestAccounts.AnaEmail, WrongPassword);
        }

        var response = await browser.SignInAsync(TestAccounts.AnaEmail, TestAccounts.Password);

        AssertRateLimited(response, await ProblemAsync(response), browser);
    }

    [Fact]
    public async Task Limiting_one_account_does_not_stop_another_account_from_signing_in()
    {
        await using var factory = new RateLimitedApiFactory();
        var browser = factory.NewBrowser();
        for (var i = 0; i < 4; i++)
        {
            await browser.SignInAsync(TestAccounts.AnaEmail, WrongPassword);
        }

        var other = await browser.SignInAsync(SeedIds.RaduEmail, TestAccounts.Password);

        Assert.Equal(HttpStatusCode.NoContent, other.StatusCode);
    }

    [Fact]
    public async Task One_address_trying_many_accounts_is_limited_after_eight_attempts()
    {
        await using var factory = new RateLimitedApiFactory();
        var browser = factory.NewBrowser();

        for (var i = 0; i < 8; i++)
        {
            var attempt = await browser.SignInAsync($"unknown{i}@example.test", WrongPassword);
            Assert.Equal(HttpStatusCode.Unauthorized, attempt.StatusCode);
        }

        var limited = await browser.SignInAsync("unknown-last@example.test", WrongPassword);
        AssertRateLimited(limited, await ProblemAsync(limited), browser);

        var valid = await browser.SignInAsync(SeedIds.RaduEmail, TestAccounts.Password);
        AssertRateLimited(valid, await ProblemAsync(valid), browser);
    }

    [Fact]
    public async Task Normal_use_is_not_limited()
    {
        await using var factory = new RateLimitedApiFactory();
        var browser = factory.NewBrowser();

        var response = await browser.SignInAsync(TestAccounts.AnaEmail, TestAccounts.Password);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/v1/me")).StatusCode);
    }
}
