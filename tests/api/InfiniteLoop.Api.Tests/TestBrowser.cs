using System.Net.Http.Json;
using InfiniteLoop.Api.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Net.Http.Headers;

namespace InfiniteLoop.Api.Tests;

/// <summary>A browser stand-in: keeps cookies by hand, so a test can see their flags and copy them to another API instance.</summary>
public sealed class TestBrowser(HttpClient client)
{
    private readonly Dictionary<string, SetCookieHeaderValue> cookies = new(StringComparer.Ordinal);

    public string? CookieValue(string name) => cookies.TryGetValue(name, out var cookie) ? cookie.Value.Value : null;

    public SetCookieHeaderValue? Cookie(string name) => cookies.GetValueOrDefault(name);

    public string CookieHeader => string.Join("; ", cookies.Values.Select(c => $"{c.Name}={c.Value}"));

    public void UseCookiesFrom(TestBrowser other)
    {
        ArgumentNullException.ThrowIfNull(other);
        foreach (var (name, cookie) in other.cookies)
        {
            cookies[name] = cookie;
        }
    }

    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, object? body = null, string? xsrf = null)
    {
        using var request = new HttpRequestMessage(method, path);
        if (cookies.Count > 0)
        {
            request.Headers.TryAddWithoutValidation("Cookie", CookieHeader);
        }

        if (xsrf is not null)
        {
            request.Headers.TryAddWithoutValidation("X-XSRF-TOKEN", xsrf);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        var response = await client.SendAsync(request);
        Absorb(response);
        return response;
    }

    public Task<HttpResponseMessage> GetAsync(string path) => SendAsync(HttpMethod.Get, path);

    /// <summary>Fetches a fresh antiforgery token for the current identity, as the web app does before each auth write.</summary>
    public async Task<string> FreshTokenAsync()
    {
        var response = await GetAsync("/api/v1/auth/antiforgery");
        Assert.Equal(System.Net.HttpStatusCode.NoContent, response.StatusCode);
        return CookieValue("XSRF-TOKEN") ?? throw new InvalidOperationException("No XSRF-TOKEN cookie was set.");
    }

    public async Task<HttpResponseMessage> SignInAsync(string email, string password, string? xsrf = null)
    {
        xsrf ??= await FreshTokenAsync();
        return await SendAsync(HttpMethod.Post, "/api/v1/auth/sign-in", new { email, password }, xsrf);
    }

    public async Task<HttpResponseMessage> SignOutAsync()
    {
        var xsrf = await FreshTokenAsync();
        return await SendAsync(HttpMethod.Post, "/api/v1/auth/sign-out", xsrf: xsrf);
    }

    private void Absorb(HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var headers))
        {
            return;
        }

        foreach (var header in headers)
        {
            var cookie = SetCookieHeaderValue.Parse(header);
            var expired = cookie.Expires is { } expires && expires <= DateTimeOffset.UtcNow
                || cookie.MaxAge is { } maxAge && maxAge <= TimeSpan.Zero;
            if (expired || string.IsNullOrEmpty(cookie.Value.Value))
            {
                cookies.Remove(cookie.Name.Value!);
            }
            else
            {
                cookies[cookie.Name.Value!] = cookie;
            }
        }
    }
}

public static class TestFactoryExtensions
{
    /// <summary>A client on an HTTPS address, because the auth cookies are Secure and the endpoints refuse plain HTTP.</summary>
    public static TestBrowser NewBrowser(this ApiFactory factory)
    {
        ArgumentNullException.ThrowIfNull(factory);
        return new TestBrowser(factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false,
            AllowAutoRedirect = false,
        }));
    }
}

public static class TestAccounts
{
    /// <summary>Synthetic and used only by the tests.</summary>
    public const string Password = "Test-only-password-123456";

    public const string AnaEmail = SeedIds.AnaEmail;

    /// <summary>Adds an account with its own person, so a test can change it without affecting the others.</summary>
    public static async Task<string> CreateAsync(ApiFactory factory, bool active = true)
    {
        ArgumentNullException.ThrowIfNull(factory);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<Account>>();

        var personId = Guid.NewGuid();
        db.People.Add(new Person { Id = personId, DisplayName = "Test person" });
        await db.SaveChangesAsync();

        var email = $"{Guid.NewGuid():N}@example.test";
        var result = await users.CreateAsync(
            new Account { Id = Guid.NewGuid(), UserName = email, Email = email, PersonId = personId, IsActive = active },
            Password);
        Assert.True(result.Succeeded, string.Join(", ", result.Errors.Select(e => e.Code)));
        return email;
    }

    public static async Task DeactivateAsync(ApiFactory factory, string email)
    {
        ArgumentNullException.ThrowIfNull(factory);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Users.Where(u => u.Email == email).ExecuteUpdateAsync(s => s.SetProperty(u => u.IsActive, false));
    }

    public static async Task ExpireSessionsAsync(ApiFactory factory, string email)
    {
        ArgumentNullException.ThrowIfNull(factory);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var past = DateTimeOffset.UtcNow.AddMinutes(-1);
        await db.UserSessions
            .Where(s => db.Users.Any(u => u.Id == s.AccountId && u.Email == email))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ExpiresAt, past));
    }
}
