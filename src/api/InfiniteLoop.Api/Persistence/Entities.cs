using Microsoft.AspNetCore.Identity;

namespace InfiniteLoop.Api.Persistence;

public enum RoleKind
{
    Administrator,
    BuildingManager,
    Resident,
    Technician,
}

public enum ScopeKind
{
    Platform,
    Building,
    Unit,

    /// <summary>
    /// Stored for a Resident: the units come from the person's current lease, ownership or household records, never from the assignment.
    /// It is not returned by the API; <c>/me</c> lists the derived units as <see cref="Unit"/> scopes.
    /// </summary>
    Derived,
}

public enum LeaseState
{
    Draft,
    Active,
    Ended,
    Cancelled,
    Terminated,
}

/// <summary>Identity and contact data, kept apart from sign-in so a person can exist without an account (M1-03).</summary>
public sealed class Person
{
    public Guid Id { get; set; }

    public string DisplayName { get; set; } = string.Empty;
}

/// <summary>The ASP.NET Core Identity user. Each account refers to exactly one person (required, unique <see cref="PersonId"/>).</summary>
public sealed class Account : IdentityUser<Guid>
{
    public Guid PersonId { get; set; }

    public Person? Person { get; set; }

    public bool IsActive { get; set; } = true;
}

/// <summary>A role with the scope it applies to. <see cref="ScopeId"/> points at a building or unit and is empty for the platform scope.</summary>
public sealed class RoleAssignment
{
    public Guid Id { get; set; }

    public Guid AccountId { get; set; }

    public RoleKind Role { get; set; }

    public ScopeKind ScopeType { get; set; }

    public Guid? ScopeId { get; set; }
}

public sealed class Building
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;
}

public sealed class Unit
{
    public Guid Id { get; set; }

    public Guid BuildingId { get; set; }

    public string Number { get; set; } = string.Empty;

    public string UnitType { get; set; } = string.Empty;
}

public sealed class Lease
{
    public Guid Id { get; set; }

    public Guid UnitId { get; set; }

    public LeaseState State { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly? EndDate { get; set; }
}

public sealed class LeaseTenant
{
    public Guid LeaseId { get; set; }

    public Guid PersonId { get; set; }
}

/// <summary>One row per sign-in. The session cookie carries the id; a request is accepted only while the row is not revoked or expired.</summary>
public sealed class UserSession
{
    public Guid Id { get; set; }

    public Guid AccountId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }
}
