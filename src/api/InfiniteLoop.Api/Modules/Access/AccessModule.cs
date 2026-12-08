using System.Linq.Expressions;
using System.Security.Claims;
using InfiniteLoop.Api.Infrastructure;
using InfiniteLoop.Api.Persistence;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace InfiniteLoop.Api.Modules.Access;

/// <summary>The list envelope from the API conventions: <c>{ items, page, pageSize, totalCount }</c>.</summary>
public sealed record Paged<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public sealed record BuildingDto(Guid Id, string Name);

public sealed record UnitDto(Guid Id, string Number, string Type, Guid BuildingId);

public sealed record AdminOverviewResponse(int Buildings, int Units, int Accounts);

/// <summary>Placeholder: work orders do not exist yet, so the technician list is always empty in this slice.</summary>
public sealed record WorkOrderSummary(Guid Id);

public sealed record TechnicianAssignmentsResponse(IReadOnlyList<BuildingDto> Buildings, IReadOnlyList<WorkOrderSummary> WorkOrders);

/// <summary>One endpoint per role plus the object-level unit endpoint that proves access depends on the relationship, not only the role.</summary>
public sealed class AccessModule : IApiModule
{
    public const int DefaultPageSize = 25;
    public const int MaxPageSize = 100;

    public void MapEndpoints(RouteGroupBuilder v1)
    {
        ArgumentNullException.ThrowIfNull(v1);

        v1.MapGet("/admin/overview", GetAdminOverview)
            .WithTags("Administrator").WithName("GetAdminOverview")
            .WithSummary("Counts of buildings, units and accounts across the platform.")
            .RequireAuthorization(AccessPolicies.Administrator)
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden);

        v1.MapGet("/manager/buildings", GetManagerBuildings)
            .WithTags("Building Manager").WithName("GetManagerBuildings")
            .WithSummary("The buildings the signed-in Building Manager is assigned to.")
            .RequireAuthorization(AccessPolicies.BuildingManager)
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden);

        v1.MapGet("/resident/units", GetResidentUnits)
            .WithTags("Resident").WithName("GetResidentUnits")
            .WithSummary("The units where the signed-in Resident is a tenant on a lease in effect.")
            .RequireAuthorization(AccessPolicies.Resident)
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden);

        v1.MapGet("/technician/assignments", GetTechnicianAssignments)
            .WithTags("Technician").WithName("GetTechnicianAssignments")
            .WithSummary("The buildings the signed-in Technician is assigned to, and their work orders (none exist yet).")
            .RequireAuthorization(AccessPolicies.Technician)
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden);

        v1.MapGet("/units/{unitId:guid}", GetUnit)
            .WithTags("Units").WithName("GetUnit")
            .WithSummary("One unit. Access depends on the caller's role and relationship to the unit; an unrelated or unknown unit is 404.")
            .ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden);
    }

    private static async Task<Ok<AdminOverviewResponse>> GetAdminOverview(AppDbContext db, CancellationToken cancellationToken) =>
        TypedResults.Ok(new AdminOverviewResponse(
            await db.Buildings.CountAsync(cancellationToken),
            await db.Units.CountAsync(cancellationToken),
            await db.Users.CountAsync(cancellationToken)));

    private static async Task<Results<Ok<Paged<BuildingDto>>, ValidationProblem>> GetManagerBuildings(
        ClaimsPrincipal principal, AccessContext access, AppDbContext db, CancellationToken cancellationToken, int page = 1, int pageSize = DefaultPageSize)
    {
        if (PagingProblem(page, pageSize) is { } problem)
        {
            return problem;
        }

        var user = await access.LoadAsync(principal, cancellationToken);
        var buildingIds = user.BuildingScopes(RoleKind.BuildingManager);
        var query = db.Buildings.AsNoTracking().Where(b => buildingIds.Contains(b.Id));

        return TypedResults.Ok(await PageAsync(
            query.OrderBy(b => b.Name).ThenBy(b => b.Id), b => new BuildingDto(b.Id, b.Name), page, pageSize, cancellationToken));
    }

    private static async Task<Results<Ok<Paged<UnitDto>>, ValidationProblem>> GetResidentUnits(
        ClaimsPrincipal principal, AccessContext access, AppDbContext db, TimeProvider clock, CancellationToken cancellationToken,
        int page = 1, int pageSize = DefaultPageSize)
    {
        if (PagingProblem(page, pageSize) is { } problem)
        {
            return problem;
        }

        var user = await access.LoadAsync(principal, cancellationToken);
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);

        // Only the Resident rule applies here, so a caller who is also a manager does not see managed units on a resident list.
        var residentOnly = user with { Assignments = [.. user.Assignments.Where(a => a.Role == RoleKind.Resident)] };
        var query = UnitAccess.VisibleTo(db, residentOnly, today).AsNoTracking();

        return TypedResults.Ok(await PageAsync(
            query.OrderBy(u => u.Number).ThenBy(u => u.Id), u => new UnitDto(u.Id, u.Number, u.UnitType, u.BuildingId), page, pageSize, cancellationToken));
    }

    private static async Task<Ok<TechnicianAssignmentsResponse>> GetTechnicianAssignments(
        ClaimsPrincipal principal, AccessContext access, AppDbContext db, CancellationToken cancellationToken)
    {
        var user = await access.LoadAsync(principal, cancellationToken);
        var buildingIds = user.BuildingScopes(RoleKind.Technician);
        var buildings = await db.Buildings.AsNoTracking()
            .Where(b => buildingIds.Contains(b.Id))
            .OrderBy(b => b.Name).ThenBy(b => b.Id)
            .Select(b => new BuildingDto(b.Id, b.Name))
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(new TechnicianAssignmentsResponse(buildings, []));
    }

    private static async Task<Results<Ok<UnitDto>, NotFound, ForbidHttpResult>> GetUnit(
        Guid unitId, ClaimsPrincipal principal, AccessContext access, AppDbContext db, TimeProvider clock, CancellationToken cancellationToken)
    {
        var user = await access.LoadAsync(principal, cancellationToken);
        if (!UnitAccess.HasUnitRole(user))
        {
            return TypedResults.Forbid();
        }

        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var unit = await UnitAccess.VisibleTo(db, user, today).AsNoTracking()
            .Where(u => u.Id == unitId)
            .Select(u => new UnitDto(u.Id, u.Number, u.UnitType, u.BuildingId))
            .SingleOrDefaultAsync(cancellationToken);

        // The same answer for a unit that does not exist and one the caller has no relationship to, so the API never confirms it exists.
        return unit is null ? TypedResults.NotFound() : TypedResults.Ok(unit);
    }

    private static ValidationProblem? PagingProblem(int page, int pageSize)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (page < 1)
        {
            errors["page"] = ["The page number starts at 1."];
        }

        if (pageSize is < 1 or > MaxPageSize)
        {
            errors["pageSize"] = [$"The page size must be between 1 and {MaxPageSize}."];
        }

        return errors.Count == 0 ? null : TypedResults.ValidationProblem(errors);
    }

    // The filter is applied by the caller's query before the count, so totals never reveal records the caller cannot see.
    private static async Task<Paged<TResult>> PageAsync<TSource, TResult>(
        IOrderedQueryable<TSource> query, Expression<Func<TSource, TResult>> select, int page, int pageSize, CancellationToken cancellationToken)
    {
        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).Select(select).ToListAsync(cancellationToken);
        return new Paged<TResult>(items, page, pageSize, total);
    }
}
