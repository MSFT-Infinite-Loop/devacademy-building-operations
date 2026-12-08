using System.Linq.Expressions;
using InfiniteLoop.Api.Persistence;

namespace InfiniteLoop.Api.Modules.Access;

public static class LeaseRules
{
    /// <summary>
    /// A lease is in effect when it is Active and the business date lies within its start and end dates (end inclusive, no end date means open-ended).
    /// Provisional: the end-date boundary, early termination and the building time zone are still to be agreed with the database owner.
    /// </summary>
    public static Expression<Func<Lease, bool>> InEffectOn(DateOnly today) =>
        lease => lease.State == LeaseState.Active
            && lease.StartDate <= today
            && (lease.EndDate == null || lease.EndDate >= today);
}

public static class UnitAccess
{
    /// <summary>
    /// The units this caller may see, as a query so the filter is applied before any counting or paging (M1-05, SEC-03).
    /// Administrator: every unit. Building Manager: units in assigned buildings. Resident: units with a lease in effect on which they are a tenant.
    /// Technician: none (the permissions matrix gives Technicians no unit access). Several roles combine.
    /// </summary>
    public static IQueryable<Unit> VisibleTo(AppDbContext db, UserAccess user, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(user);

        var isAdministrator = user.Has(RoleKind.Administrator);
        var managedBuildings = user.BuildingScopes(RoleKind.BuildingManager);
        var tenantPersonId = user.Has(RoleKind.Resident) ? user.PersonId : Guid.Empty;
        var inEffect = LeaseRules.InEffectOn(today);

        return db.Units.Where(unit =>
            isAdministrator
            || managedBuildings.Contains(unit.BuildingId)
            || (tenantPersonId != Guid.Empty
                && db.Leases.Where(inEffect).Any(lease =>
                    lease.UnitId == unit.Id
                    && db.LeaseTenants.Any(tenant => tenant.LeaseId == lease.Id && tenant.PersonId == tenantPersonId))));
    }

    /// <summary>True when at least one role the caller holds can ever grant unit access. A Technician-only caller is refused with 403, not 404.</summary>
    public static bool HasUnitRole(UserAccess user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return user.Has(RoleKind.Administrator) || user.Has(RoleKind.BuildingManager) || user.Has(RoleKind.Resident);
    }
}
