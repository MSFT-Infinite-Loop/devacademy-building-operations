using System.Linq.Expressions;
using InfiniteLoop.Api.Persistence;

namespace InfiniteLoop.Api.Modules.Access;

public static class LeaseRules
{
    /// <summary>
    /// The database owner's rule (data model, #39): periods are half-open, so a lease is in effect on date d when it is Active or Terminated,
    /// <c>start &lt;= d</c> and the end is absent or <c>d &lt; end</c>. Draft, Cancelled and Ended leases never grant access.
    /// For a Terminated lease the end date holds the termination's effective date, the exclusive end of its period, so it grants nothing on or after it.
    /// Provisional: that representation of the effective date and the building time zone (today is the UTC date for now) are for the database owner.
    /// </summary>
    public static Expression<Func<Lease, bool>> InEffectOn(DateOnly today) =>
        lease => (lease.State == LeaseState.Active || lease.State == LeaseState.Terminated)
            && lease.StartDate <= today
            && (lease.EndDate == null || today < lease.EndDate);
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
