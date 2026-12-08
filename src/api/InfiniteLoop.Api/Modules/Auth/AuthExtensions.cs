using System.Security.Claims;
using InfiniteLoop.Api.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace InfiniteLoop.Api.Modules.Auth;

public static class AuthDefaults
{
    public const string SessionClaim = "sid";
    public const string AntiforgeryHeader = "X-XSRF-TOKEN";
    public const string AntiforgeryRequestCookie = "XSRF-TOKEN";
}

/// <summary>Provisional values; the authentication ADR still lists lifetime and lockout as numbers for the team to confirm.</summary>
public sealed class SessionOptions
{
    public const string SectionName = "Auth:Session";

    /// <summary>Absolute lifetime of a session, enforced by the cookie and by the session row.</summary>
    public TimeSpan Lifetime { get; set; } = TimeSpan.FromHours(8);
}

public static class AuthExtensions
{
    public static IServiceCollection AddApiAuth(this IServiceCollection services)
    {
        services.AddOptions<SessionOptions>().BindConfiguration(SessionOptions.SectionName);
        services.AddOptions<SignInRateLimitOptions>()
            .BindConfiguration(SignInRateLimitOptions.SectionName)
            .Validate(o => o.PairPermitLimit > 0 && o.AddressPermitLimit > 0 && o.Window > TimeSpan.Zero, "Sign-in rate limits and window must be positive.")
            .ValidateOnStart();
        services.AddSingleton<SignInRateLimiter>();

        services.AddIdentityCore<Account>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager();

        services.AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddIdentityCookies(identity => identity.ApplicationCookie!.Configure<Microsoft.Extensions.Options.IOptions<SessionOptions>>(
                (cookie, session) =>
                {
                    cookie.Cookie.Name = "__Host-session";
                    cookie.Cookie.HttpOnly = true;
                    cookie.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                    cookie.Cookie.SameSite = SameSiteMode.Lax;
                    cookie.Cookie.Path = "/";
                    cookie.ExpireTimeSpan = session.Value.Lifetime;
                    cookie.SlidingExpiration = false;
                    cookie.Events = new CookieAuthenticationEvents
                    {
                        OnValidatePrincipal = SessionValidator.ValidateAsync,
                        OnRedirectToLogin = context =>
                        {
                            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                            return Task.CompletedTask;
                        },
                        OnRedirectToAccessDenied = context =>
                        {
                            context.Response.StatusCode = StatusCodes.Status403Forbidden;
                            return Task.CompletedTask;
                        },
                    };
                }));

        // Deny by default is applied to the whole /api/v1 group (see ApiHost.MapApi). A fallback policy is not used because it
        // would also answer unknown routes with 401, which hides typos in a URL behind what looks like a permissions problem.
        services.AddAuthorization();

        services.AddAntiforgery(options =>
        {
            options.HeaderName = AuthDefaults.AntiforgeryHeader;
            options.Cookie.Name = "__Host-antiforgery";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.Path = "/";
        });

        return services;
    }
}

/// <summary>
/// Accepts a request only while its session row is present, not revoked and not expired, and the account is active.
/// There is no cache: every replica reads the same row, so a sign-out or deactivation takes effect everywhere at once.
/// </summary>
public static class SessionValidator
{
    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var principal = context.Principal;
        var valid = false;
        if (Guid.TryParse(principal?.FindFirstValue(AuthDefaults.SessionClaim), out var sessionId)
            && Guid.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId))
        {
            var services = context.HttpContext.RequestServices;
            var db = services.GetRequiredService<AppDbContext>();
            var now = services.GetRequiredService<TimeProvider>().GetUtcNow();

            valid = await db.UserSessions.AnyAsync(
                s => s.Id == sessionId
                    && s.AccountId == accountId
                    && s.RevokedAt == null
                    && s.ExpiresAt > now
                    && db.Users.Any(u => u.Id == accountId && u.IsActive),
                context.HttpContext.RequestAborted);
        }

        if (!valid)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        }
    }
}
