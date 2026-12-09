using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using InfiniteLoop.Api.Infrastructure;
using InfiniteLoop.Api.Modules.Access;
using InfiniteLoop.Api.Persistence;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace InfiniteLoop.Api.Modules.Auth;

public sealed record SignInRequest(
    [property: Required, EmailAddress, StringLength(256)] string? Email,
    [property: Required, StringLength(256)] string? Password);

public sealed record ScopeDto(ScopeKind Type, Guid? Id, string? Name);

public sealed record RoleScopeDto(RoleKind Role, ScopeDto Scope);

public sealed record MeResponse(Guid PersonId, string DisplayName, IReadOnlyList<RoleScopeDto> Roles);

public sealed class AuthModule : IApiModule
{
    // Verified against a throwaway hash when the email is unknown, so an unknown email takes about as long as a wrong password.
    private static readonly PasswordHasher<Account> Hasher = new();
    private static readonly string DummyHash = Hasher.HashPassword(new Account(), "unused-placeholder-password");

    public void MapEndpoints(RouteGroupBuilder v1)
    {
        ArgumentNullException.ThrowIfNull(v1);

        var auth = v1.MapGroup("/auth").WithTags("Authentication");
        auth.AddEndpointFilter(async (context, next) =>
        {
            if (!context.HttpContext.Request.IsHttps)
            {
                throw new HttpsRequiredException();
            }

            return await next(context);
        });

        auth.MapGet("/antiforgery", IssueAntiforgery)
            .WithName("GetAntiforgeryToken")
            .WithSummary("Sets the antiforgery cookie and a script-readable XSRF-TOKEN cookie. Send its value as X-XSRF-TOKEN on the next auth write.")
            .AllowAnonymous();

        auth.MapPost("/sign-in", SignIn)
            .WithName("SignIn")
            .WithSummary("Signs in with email and password and sets the session cookie.")
            .AllowAnonymous()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        auth.MapPost("/sign-out", SignOut)
            .WithName("SignOut")
            .WithSummary("Ends the current session on the server. Other sessions of the same account keep working.")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        v1.MapGet("/me", GetMe)
            .WithTags("Authentication")
            .WithName("GetMe")
            .WithSummary("The signed-in person with their roles and the scope of each role.")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static NoContent IssueAntiforgery(HttpContext http, IAntiforgery antiforgery)
    {
        var tokens = antiforgery.GetAndStoreTokens(http);
        http.Response.Cookies.Append(AuthDefaults.AntiforgeryRequestCookie, tokens.RequestToken!, new CookieOptions
        {
            HttpOnly = false,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            IsEssential = true,
        });
        return TypedResults.NoContent();
    }

    private static async Task<NoContent> SignIn(
        SignInRequest request,
        HttpContext http,
        IAntiforgery antiforgery,
        UserManager<Account> users,
        SignInManager<Account> signInManager,
        SignInRateLimiter limiter,
        AppDbContext db,
        TimeProvider clock,
        IOptions<SessionOptions> sessionOptions)
    {
        // The address limit comes first so a flood of bad requests is stopped before any other work.
        var address = http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        if (limiter.TryAcquireAddress(address) is { } addressWait)
        {
            throw new TooManyRequestsException(addressWait);
        }

        await EnsureAntiforgeryAsync(http, antiforgery);

        if (limiter.TryAcquirePair(address, request.Email!) is { } pairWait)
        {
            throw new TooManyRequestsException(pairWait);
        }

        var account = await users.FindByEmailAsync(request.Email!);
        if (account is null)
        {
            Hasher.VerifyHashedPassword(new Account(), DummyHash, request.Password!);
            throw new SignInFailedException();
        }

        var result = await signInManager.CheckPasswordSignInAsync(account, request.Password!, lockoutOnFailure: true);
        if (!result.Succeeded || !account.IsActive)
        {
            throw new SignInFailedException();
        }

        var now = clock.GetUtcNow();
        var session = new UserSession
        {
            Id = Guid.CreateVersion7(),
            AccountId = account.Id,
            CreatedAt = now,
            ExpiresAt = now + sessionOptions.Value.Lifetime,
        };
        db.UserSessions.Add(session);
        await db.SaveChangesAsync(http.RequestAborted);

        await signInManager.SignInWithClaimsAsync(
            account,
            isPersistent: false,
            [new Claim(AuthDefaults.SessionClaim, session.Id.ToString())]);

        return TypedResults.NoContent();
    }

    private static async Task<NoContent> SignOut(
        ClaimsPrincipal principal,
        HttpContext http,
        IAntiforgery antiforgery,
        SignInManager<Account> signInManager,
        AppDbContext db,
        TimeProvider clock)
    {
        await EnsureAntiforgeryAsync(http, antiforgery);

        if (Guid.TryParse(principal.FindFirstValue(AuthDefaults.SessionClaim), out var sessionId))
        {
            var now = clock.GetUtcNow();
            await db.UserSessions
                .Where(s => s.Id == sessionId && s.RevokedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAt, now), http.RequestAborted);
        }

        await signInManager.SignOutAsync();
        return TypedResults.NoContent();
    }

    private static async Task<Ok<MeResponse>> GetMe(ClaimsPrincipal principal, AppDbContext db, TimeProvider clock, CancellationToken cancellationToken)
    {
        var accountId = Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var person = await db.Users.AsNoTracking()
            .Where(u => u.Id == accountId)
            .Select(u => new { u.PersonId, u.Person!.DisplayName })
            .SingleAsync(cancellationToken);

        var assignments = await db.RoleAssignments.AsNoTracking()
            .Where(r => r.AccountId == accountId)
            .OrderBy(r => r.Role).ThenBy(r => r.ScopeType)
            .ToListAsync(cancellationToken);

        var buildingIds = assignments.Where(a => a.ScopeType == ScopeKind.Building).Select(a => a.ScopeId!.Value).ToList();
        var unitIds = assignments.Where(a => a.ScopeType == ScopeKind.Unit).Select(a => a.ScopeId!.Value).ToList();
        var buildingNames = await db.Buildings.AsNoTracking()
            .Where(b => buildingIds.Contains(b.Id))
            .ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);
        var unitNames = await db.Units.AsNoTracking()
            .Where(u => unitIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Number, cancellationToken);

        // A Resident's units are derived from current leases, never read from the assignment, so a unit stops showing the moment the lease stops being in effect.
        var residentAssignments = assignments.Where(a => a.Role == RoleKind.Resident).ToList();
        var residentUnits = residentAssignments.Count == 0
            ? []
            : await UnitAccess.VisibleTo(db, new UserAccess(accountId, person.PersonId, residentAssignments), DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime))
                .AsNoTracking()
                .OrderBy(u => u.Number).ThenBy(u => u.Id)
                .Select(u => new { u.Id, u.Number })
                .ToListAsync(cancellationToken);

        var roles = assignments
            .Where(a => a.Role != RoleKind.Resident)
            .Select(a => new RoleScopeDto(
                a.Role,
                new ScopeDto(
                    a.ScopeType,
                    a.ScopeId,
                    a.ScopeType switch
                    {
                        ScopeKind.Building => buildingNames.GetValueOrDefault(a.ScopeId!.Value),
                        ScopeKind.Unit => unitNames.GetValueOrDefault(a.ScopeId!.Value),
                        _ => null,
                    })))
            .Concat(residentUnits.Select(u => new RoleScopeDto(RoleKind.Resident, new ScopeDto(ScopeKind.Unit, u.Id, u.Number))))
            .OrderBy(r => r.Role).ThenBy(r => r.Scope.Type).ThenBy(r => r.Scope.Name, StringComparer.Ordinal)
            .ToList();

        return TypedResults.Ok(new MeResponse(person.PersonId, person.DisplayName, roles));
    }

    private static async Task EnsureAntiforgeryAsync(HttpContext http, IAntiforgery antiforgery)
    {
        try
        {
            await antiforgery.ValidateRequestAsync(http);
        }
        catch (AntiforgeryValidationException)
        {
            throw new AntiforgeryInvalidException();
        }
    }
}
