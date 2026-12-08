using System.Security.Claims;
using InfiniteLoop.Api.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace InfiniteLoop.Api.Modules.Access;

/// <summary>Who the caller is and what they have been assigned. Read from the database, never from the cookie, so a role change applies at once.</summary>
public sealed record UserAccess(Guid AccountId, Guid PersonId, IReadOnlyList<RoleAssignment> Assignments)
{
    public bool Has(RoleKind role) => Assignments.Any(a => a.Role == role);

    public IReadOnlyList<Guid> BuildingScopes(RoleKind role) =>
        [.. Assignments.Where(a => a.Role == role && a.ScopeType == ScopeKind.Building).Select(a => a.ScopeId!.Value)];
}

/// <summary>Loads <see cref="UserAccess"/> once per request, so several checks in one request cost one query.</summary>
public sealed class AccessContext(AppDbContext db)
{
    private UserAccess? loaded;

    public async Task<UserAccess> LoadAsync(ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(principal);
        if (loaded is not null)
        {
            return loaded;
        }

        var accountId = Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var personId = await db.Users.AsNoTracking()
            .Where(u => u.Id == accountId)
            .Select(u => u.PersonId)
            .SingleAsync(cancellationToken);
        var assignments = await db.RoleAssignments.AsNoTracking()
            .Where(r => r.AccountId == accountId)
            .ToListAsync(cancellationToken);

        return loaded = new UserAccess(accountId, personId, assignments);
    }
}

public sealed class RoleRequirement(RoleKind role) : IAuthorizationRequirement
{
    public RoleKind Role { get; } = role;
}

internal sealed class RoleRequirementHandler(AccessContext access) : AuthorizationHandler<RoleRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, RoleRequirement requirement)
    {
        // Every handler runs even when the caller is not signed in, so an anonymous request must fail here, not throw.
        if (context.User.Identity?.IsAuthenticated != true)
        {
            return;
        }

        var cancellationToken = (context.Resource as HttpContext)?.RequestAborted ?? CancellationToken.None;
        var user = await access.LoadAsync(context.User, cancellationToken);
        if (user.Has(requirement.Role))
        {
            context.Succeed(requirement);
        }
    }
}

public static class AccessPolicies
{
    public const string Administrator = "role:Administrator";
    public const string BuildingManager = "role:BuildingManager";
    public const string Resident = "role:Resident";
    public const string Technician = "role:Technician";

    public static IServiceCollection AddApiAccess(this IServiceCollection services)
    {
        services.AddScoped<AccessContext>();
        services.AddScoped<IAuthorizationHandler, RoleRequirementHandler>();
        services.AddAuthorizationBuilder()
            .AddPolicy(Administrator, p => p.RequireAuthenticatedUser().AddRequirements(new RoleRequirement(RoleKind.Administrator)))
            .AddPolicy(BuildingManager, p => p.RequireAuthenticatedUser().AddRequirements(new RoleRequirement(RoleKind.BuildingManager)))
            .AddPolicy(Resident, p => p.RequireAuthenticatedUser().AddRequirements(new RoleRequirement(RoleKind.Resident)))
            .AddPolicy(Technician, p => p.RequireAuthenticatedUser().AddRequirements(new RoleRequirement(RoleKind.Technician)));
        return services;
    }
}
