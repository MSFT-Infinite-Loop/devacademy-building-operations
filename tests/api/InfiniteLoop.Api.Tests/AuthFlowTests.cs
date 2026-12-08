using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using InfiniteLoop.Api.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace InfiniteLoop.Api.Tests;

/// <summary>Sign-in, session, antiforgery, /me and sign-out against a real PostgreSQL database (spec acceptance criteria 2, 3, 5, 6, 7, 10, 12, 13).</summary>
public class AuthFlowTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static async Task<ProblemDetails> ProblemAsync(HttpResponseMessage response)
    {
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        return problem ?? throw new InvalidOperationException("The response had no ProblemDetails body.");
    }

    [Fact]
    public async Task Antiforgery_sets_an_httponly_cookie_and_a_script_readable_token_cookie()
    {
        var browser = factory.NewBrowser();

        var response = await browser.GetAsync("/api/v1/auth/antiforgery");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.True(browser.Cookie("__Host-antiforgery")?.HttpOnly);
        var token = browser.Cookie("XSRF-TOKEN");
        Assert.NotNull(token);
        Assert.False(token.HttpOnly);
        Assert.True(token.Secure);
    }

    [Fact]
    public async Task Sign_in_sets_a_secure_httponly_session_cookie_and_returns_no_token_in_the_body()
    {
        var browser = factory.NewBrowser();

        var response = await browser.SignInAsync(TestAccounts.AnaEmail, TestAccounts.Password);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var session = browser.Cookie("__Host-session");
        Assert.NotNull(session);
        Assert.True(session.HttpOnly);
        Assert.True(session.Secure);
        Assert.Equal(Microsoft.Net.Http.Headers.SameSiteMode.Lax, session.SameSite);
        Assert.Equal(string.Empty, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Me_returns_the_person_roles_and_scope_of_the_seeded_resident()
    {
        var browser = factory.NewBrowser();
        await browser.SignInAsync(TestAccounts.AnaEmail, TestAccounts.Password);

        var response = await browser.GetAsync("/api/v1/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = body.RootElement;
        Assert.Equal(SeedIds.PersonAna, root.GetProperty("personId").GetGuid());
        Assert.Equal("Ana Demo", root.GetProperty("displayName").GetString());
        var role = Assert.Single(root.GetProperty("roles").EnumerateArray());
        Assert.Equal("Resident", role.GetProperty("role").GetString());
        Assert.Equal("Unit", role.GetProperty("scope").GetProperty("type").GetString());
        Assert.Equal(SeedIds.Unit4B, role.GetProperty("scope").GetProperty("id").GetGuid());
        Assert.Equal("4B", role.GetProperty("scope").GetProperty("name").GetString());
    }

    [Fact]
    public async Task Protected_endpoints_refuse_a_request_without_a_session()
    {
        var browser = factory.NewBrowser();

        var me = await browser.GetAsync("/api/v1/me");
        var signOut = await browser.SendAsync(HttpMethod.Post, "/api/v1/auth/sign-out");

        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, signOut.StatusCode);
        Assert.NotNull((await ProblemAsync(me)).Extensions["correlationId"]);
    }

    [Fact]
    public async Task Every_sign_in_failure_gives_the_same_generic_response()
    {
        var active = await TestAccounts.CreateAsync(factory);
        var inactive = await TestAccounts.CreateAsync(factory, active: false);
        var locked = await TestAccounts.CreateAsync(factory);
        var lockoutBrowser = factory.NewBrowser();
        for (var i = 0; i < 5; i++)
        {
            await lockoutBrowser.SignInAsync(locked, "not-the-password-0");
        }

        var attempts = new List<(string Email, string Password)>
        {
            (active, "wrong-password-0000"),
            ("nobody@example.test", TestAccounts.Password),
            (inactive, TestAccounts.Password),
            (locked, TestAccounts.Password),
        };

        var problems = new List<ProblemDetails>();
        foreach (var (email, password) in attempts)
        {
            var response = await factory.NewBrowser().SignInAsync(email, password);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.False(response.Headers.Contains("Set-Cookie") && response.Headers.GetValues("Set-Cookie").Any(c => c.StartsWith("__Host-session", StringComparison.Ordinal)));
            problems.Add(await ProblemAsync(response));
        }

        Assert.Single(problems.Select(p => (p.Type, p.Title, p.Detail, p.Status)).Distinct());
        Assert.Equal("sign-in-failed", problems[0].Type);
    }

    [Fact]
    public async Task Sign_in_without_an_antiforgery_token_is_rejected_and_starts_no_session()
    {
        var browser = factory.NewBrowser();
        await browser.FreshTokenAsync();

        var response = await browser.SendAsync(
            HttpMethod.Post, "/api/v1/auth/sign-in", new { email = TestAccounts.AnaEmail, password = TestAccounts.Password });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ProblemAsync(response);
        Assert.Equal("antiforgery-invalid", problem.Type);
        Assert.NotNull(problem.Extensions["correlationId"]);
        Assert.Null(browser.Cookie("__Host-session"));
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/v1/me")).StatusCode);
    }

    [Fact]
    public async Task Sign_in_with_a_tampered_antiforgery_token_is_rejected()
    {
        var browser = factory.NewBrowser();
        var token = await browser.FreshTokenAsync();

        var response = await browser.SignInAsync(TestAccounts.AnaEmail, TestAccounts.Password, xsrf: token + "tampered");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("antiforgery-invalid", (await ProblemAsync(response)).Type);
    }

    [Fact]
    public async Task Sign_out_with_a_token_fetched_before_sign_in_is_rejected_and_the_session_survives()
    {
        var browser = factory.NewBrowser();
        var preSignInToken = await browser.FreshTokenAsync();
        await browser.SignInAsync(TestAccounts.AnaEmail, TestAccounts.Password, preSignInToken);

        var response = await browser.SendAsync(HttpMethod.Post, "/api/v1/auth/sign-out", xsrf: preSignInToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("antiforgery-invalid", (await ProblemAsync(response)).Type);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/v1/me")).StatusCode);
    }

    [Fact]
    public async Task Sign_out_with_a_fresh_token_ends_only_that_session()
    {
        var first = factory.NewBrowser();
        var second = factory.NewBrowser();
        await first.SignInAsync(TestAccounts.AnaEmail, TestAccounts.Password);
        await second.SignInAsync(TestAccounts.AnaEmail, TestAccounts.Password);
        var copiedCookie = factory.NewBrowser();
        copiedCookie.UseCookiesFrom(first);

        var signOut = await first.SignOutAsync();

        Assert.Equal(HttpStatusCode.NoContent, signOut.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await first.GetAsync("/api/v1/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await copiedCookie.GetAsync("/api/v1/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await second.GetAsync("/api/v1/me")).StatusCode);
    }

    [Fact]
    public async Task A_session_ended_on_one_replica_is_refused_by_another_replica()
    {
        await using var replica = factory.CreateReplica();
        var onFirst = factory.NewBrowser();
        await onFirst.SignInAsync(TestAccounts.AnaEmail, TestAccounts.Password);
        var onSecond = replica.NewBrowser();
        onSecond.UseCookiesFrom(onFirst);

        Assert.Equal(HttpStatusCode.OK, (await onSecond.GetAsync("/api/v1/me")).StatusCode);

        await onFirst.SignOutAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, (await onSecond.GetAsync("/api/v1/me")).StatusCode);
    }

    [Fact]
    public async Task A_deactivated_account_loses_its_existing_session_at_once()
    {
        var email = await TestAccounts.CreateAsync(factory);
        var browser = factory.NewBrowser();
        await browser.SignInAsync(email, TestAccounts.Password);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/v1/me")).StatusCode);

        await TestAccounts.DeactivateAsync(factory, email);

        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/v1/me")).StatusCode);
    }

    [Fact]
    public async Task An_expired_session_is_refused_even_though_the_cookie_is_still_sent()
    {
        var email = await TestAccounts.CreateAsync(factory);
        var browser = factory.NewBrowser();
        await browser.SignInAsync(email, TestAccounts.Password);

        await TestAccounts.ExpireSessionsAsync(factory, email);

        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/v1/me")).StatusCode);
    }

    [Theory]
    [InlineData(null, "some-password-0000")]
    [InlineData("not-an-email", "some-password-0000")]
    [InlineData("a@example.test", null)]
    public async Task Sign_in_validates_the_request_body(string? email, string? password)
    {
        var browser = factory.NewBrowser();
        var token = await browser.FreshTokenAsync();

        var response = await browser.SendAsync(HttpMethod.Post, "/api/v1/auth/sign-in", new { email, password }, token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.NotNull((await ProblemAsync(response)).Extensions["correlationId"]);
    }

    [Fact]
    public async Task The_auth_endpoints_refuse_a_plain_http_request()
    {
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("http://localhost"),
        });

        var response = await client.GetAsync("/api/v1/auth/antiforgery");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("https-required", (await ProblemAsync(response)).Type);
    }

    [Fact]
    public async Task The_seed_can_run_again_without_changing_anything()
    {
        async Task<int[]> CountAsync()
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            return
            [
                await db.People.CountAsync(),
                await db.Users.CountAsync(),
                await db.RoleAssignments.CountAsync(),
                await db.Buildings.CountAsync(),
                await db.Units.CountAsync(),
                await db.Leases.CountAsync(),
                await db.LeaseTenants.CountAsync(),
            ];
        }

        var before = await CountAsync();
        await factory.Services.MigrateDatabaseAsync(seed: true);
        var after = await CountAsync();

        Assert.Equal(before, after);

        // Other tests in this class add their own accounts, so the seeded rows are counted by their identifiers.
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Guid[] people = [SeedIds.PersonAna, SeedIds.PersonRadu, SeedIds.PersonMihai, SeedIds.PersonIoana];
        string[] emails = [SeedIds.AnaEmail, SeedIds.RaduEmail, SeedIds.MihaiEmail, SeedIds.IoanaEmail];
        Guid[] assignments =
        [
            SeedIds.RoleAssignmentAna, SeedIds.RoleAssignmentRadu, SeedIds.RoleAssignmentMihaiAurora,
            SeedIds.RoleAssignmentMihaiMeridian, SeedIds.RoleAssignmentIoana,
        ];
        Assert.Equal(4, await db.People.CountAsync(p => people.Contains(p.Id)));
        Assert.Equal(4, await db.Users.CountAsync(u => emails.Contains(u.Email!)));
        Assert.Equal(5, await db.RoleAssignments.CountAsync(r => assignments.Contains(r.Id)));
        Assert.Equal(2, await db.Buildings.CountAsync());
        Assert.Equal(4, await db.Units.CountAsync());
        Assert.Equal(1, await db.Leases.CountAsync(l => l.Id == SeedIds.LeaseUnit4B));
    }

    [Fact]
    public async Task Every_account_refers_to_exactly_one_person()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var email = await TestAccounts.CreateAsync(factory);
        var personId = await db.Users.Where(u => u.Email == email).Select(u => u.PersonId).SingleAsync();
        var duplicate = new Account
        {
            Id = Guid.NewGuid(),
            UserName = "second@example.test",
            Email = "second@example.test",
            PersonId = personId,
        };
        db.Users.Add(duplicate);

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
