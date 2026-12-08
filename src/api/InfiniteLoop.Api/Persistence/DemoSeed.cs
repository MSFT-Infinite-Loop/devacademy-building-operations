using System.Linq.Expressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace InfiniteLoop.Api.Persistence;

public sealed class DemoSeedOptions
{
    public const string SectionName = "Seed:DemoAccounts";

    /// <summary>Creates the synthetic demo accounts. Off unless set explicitly, so no hosted environment gets them by accident.</summary>
    public bool Enabled { get; set; }

    /// <summary>Demo password shared by all demo accounts, supplied by configuration for local use only. It is never stored in the repository.</summary>
    public string? Password { get; set; }
}

/// <summary>Stable identifiers so the seed can run any number of times and change nothing after the first run.</summary>
public static class SeedIds
{
    // Ana's identifiers were published with the first version of the slice and must not change.
    public static readonly Guid AuroraResidence = Guid.Parse("018f0000-0000-7000-8000-000000000001");
    public static readonly Guid Unit4B = Guid.Parse("018f0000-0000-7000-8000-000000000002");
    public static readonly Guid PersonAna = Guid.Parse("018f0000-0000-7000-8000-000000000003");
    public static readonly Guid LeaseUnit4B = Guid.Parse("018f0000-0000-7000-8000-000000000004");
    public static readonly Guid AccountAna = Guid.Parse("018f0000-0000-7000-8000-000000000005");
    public static readonly Guid RoleAssignmentAna = Guid.Parse("018f0000-0000-7000-8000-000000000006");

    public static readonly Guid MeridianCourt = Guid.Parse("018f0000-0000-7000-8000-000000000011");
    public static readonly Guid UnitAurora4A = Guid.Parse("018f0000-0000-7000-8000-000000000012");
    public static readonly Guid UnitMeridian1A = Guid.Parse("018f0000-0000-7000-8000-000000000013");
    public static readonly Guid UnitMeridian1B = Guid.Parse("018f0000-0000-7000-8000-000000000014");

    public static readonly Guid PersonRadu = Guid.Parse("018f0000-0000-7000-8000-000000000021");
    public static readonly Guid AccountRadu = Guid.Parse("018f0000-0000-7000-8000-000000000022");
    public static readonly Guid RoleAssignmentRadu = Guid.Parse("018f0000-0000-7000-8000-000000000023");

    public static readonly Guid PersonMihai = Guid.Parse("018f0000-0000-7000-8000-000000000031");
    public static readonly Guid AccountMihai = Guid.Parse("018f0000-0000-7000-8000-000000000032");
    public static readonly Guid RoleAssignmentMihaiAurora = Guid.Parse("018f0000-0000-7000-8000-000000000033");
    public static readonly Guid RoleAssignmentMihaiMeridian = Guid.Parse("018f0000-0000-7000-8000-000000000034");

    public static readonly Guid PersonIoana = Guid.Parse("018f0000-0000-7000-8000-000000000041");
    public static readonly Guid AccountIoana = Guid.Parse("018f0000-0000-7000-8000-000000000042");
    public static readonly Guid RoleAssignmentIoana = Guid.Parse("018f0000-0000-7000-8000-000000000043");

    public const string AnaEmail = "ana.demo@example.test";
    public const string RaduEmail = "radu.demo@example.test";
    public const string MihaiEmail = "mihai.demo@example.test";
    public const string IoanaEmail = "ioana.demo@example.test";

    // Provisional: the spec only asks for at least two buildings (PX-08); the name of the second one is an open question.
    public const string SecondBuildingName = "Meridian Court";
}

/// <summary>
/// Synthetic data only. The domain rows are written first, because every account needs its person to exist.
/// Accounts are created through Identity so password hashing stays there. Every step checks before it writes, so a second run changes nothing.
/// </summary>
public sealed partial class DemoSeed(
    AppDbContext db,
    UserManager<Account> users,
    IOptions<DemoSeedOptions> options,
    ILogger<DemoSeed> logger)
{
    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        await SeedDomainAsync(cancellationToken);

        if (options.Value.Enabled)
        {
            await SeedAccountsAsync(cancellationToken);
        }
        else
        {
            LogDemoAccountsDisabled();
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Demo accounts are not enabled; only the domain data was seeded.")]
    private partial void LogDemoAccountsDisabled();

    private async Task SeedDomainAsync(CancellationToken cancellationToken)
    {
        await EnsureAsync(db.Buildings, b => b.Id == SeedIds.AuroraResidence, () => new Building { Id = SeedIds.AuroraResidence, Name = "Aurora Residence" }, cancellationToken);
        await EnsureAsync(db.Buildings, b => b.Id == SeedIds.MeridianCourt, () => new Building { Id = SeedIds.MeridianCourt, Name = SeedIds.SecondBuildingName }, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        await EnsureUnitAsync(SeedIds.Unit4B, SeedIds.AuroraResidence, "4B", cancellationToken);
        await EnsureUnitAsync(SeedIds.UnitAurora4A, SeedIds.AuroraResidence, "4A", cancellationToken);
        await EnsureUnitAsync(SeedIds.UnitMeridian1A, SeedIds.MeridianCourt, "1A", cancellationToken);
        await EnsureUnitAsync(SeedIds.UnitMeridian1B, SeedIds.MeridianCourt, "1B", cancellationToken);

        await EnsurePersonAsync(SeedIds.PersonAna, "Ana Demo", cancellationToken);
        await EnsurePersonAsync(SeedIds.PersonRadu, "Radu Demo", cancellationToken);
        await EnsurePersonAsync(SeedIds.PersonMihai, "Mihai Demo", cancellationToken);
        await EnsurePersonAsync(SeedIds.PersonIoana, "Ioana Demo", cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        await EnsureAsync(
            db.Leases,
            l => l.Id == SeedIds.LeaseUnit4B,
            () => new Lease
            {
                Id = SeedIds.LeaseUnit4B,
                UnitId = SeedIds.Unit4B,
                State = LeaseState.Active,
                StartDate = new DateOnly(2026, 1, 1),
                EndDate = new DateOnly(2027, 12, 31),
            },
            cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        await EnsureAsync(
            db.LeaseTenants,
            t => t.LeaseId == SeedIds.LeaseUnit4B && t.PersonId == SeedIds.PersonAna,
            () => new LeaseTenant { LeaseId = SeedIds.LeaseUnit4B, PersonId = SeedIds.PersonAna },
            cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    private Task EnsureUnitAsync(Guid id, Guid buildingId, string number, CancellationToken cancellationToken) =>
        EnsureAsync(db.Units, u => u.Id == id, () => new Unit { Id = id, BuildingId = buildingId, Number = number, UnitType = "Apartment" }, cancellationToken);

    private Task EnsurePersonAsync(Guid id, string displayName, CancellationToken cancellationToken) =>
        EnsureAsync(db.People, p => p.Id == id, () => new Person { Id = id, DisplayName = displayName }, cancellationToken);

    private static async Task EnsureAsync<T>(DbSet<T> set, Expression<Func<T, bool>> exists, Func<T> create, CancellationToken cancellationToken)
        where T : class
    {
        if (!await set.AnyAsync(exists, cancellationToken))
        {
            set.Add(create());
        }
    }

    private async Task SeedAccountsAsync(CancellationToken cancellationToken)
    {
        var password = options.Value.Password;
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException($"{DemoSeedOptions.SectionName}:Password must be set when demo accounts are enabled.");
        }

        await EnsureAccountAsync(SeedIds.AccountAna, SeedIds.PersonAna, SeedIds.AnaEmail, password,
            [new(SeedIds.RoleAssignmentAna, RoleKind.Resident, ScopeKind.Unit, SeedIds.Unit4B)], cancellationToken);

        await EnsureAccountAsync(SeedIds.AccountRadu, SeedIds.PersonRadu, SeedIds.RaduEmail, password,
            [new(SeedIds.RoleAssignmentRadu, RoleKind.Administrator, ScopeKind.Platform, null)], cancellationToken);

        await EnsureAccountAsync(SeedIds.AccountMihai, SeedIds.PersonMihai, SeedIds.MihaiEmail, password,
            [
                new(SeedIds.RoleAssignmentMihaiAurora, RoleKind.BuildingManager, ScopeKind.Building, SeedIds.AuroraResidence),
                new(SeedIds.RoleAssignmentMihaiMeridian, RoleKind.BuildingManager, ScopeKind.Building, SeedIds.MeridianCourt),
            ], cancellationToken);

        await EnsureAccountAsync(SeedIds.AccountIoana, SeedIds.PersonIoana, SeedIds.IoanaEmail, password,
            [new(SeedIds.RoleAssignmentIoana, RoleKind.Technician, ScopeKind.Building, SeedIds.AuroraResidence)], cancellationToken);
    }

    private sealed record Assignment(Guid Id, RoleKind Role, ScopeKind Scope, Guid? ScopeId);

    private async Task EnsureAccountAsync(
        Guid accountId, Guid personId, string email, string password, IReadOnlyList<Assignment> assignments, CancellationToken cancellationToken)
    {
        var account = await users.FindByEmailAsync(email);
        if (account is null)
        {
            account = new Account
            {
                Id = accountId,
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                PersonId = personId,
                IsActive = true,
            };

            var created = await users.CreateAsync(account, password);
            if (!created.Succeeded)
            {
                throw new InvalidOperationException(
                    "A demo account could not be created: " + string.Join(", ", created.Errors.Select(e => e.Code)));
            }
        }

        foreach (var assignment in assignments)
        {
            if (!await db.RoleAssignments.AnyAsync(r => r.Id == assignment.Id, cancellationToken))
            {
                db.RoleAssignments.Add(new RoleAssignment
                {
                    Id = assignment.Id,
                    AccountId = account.Id,
                    Role = assignment.Role,
                    ScopeType = assignment.Scope,
                    ScopeId = assignment.ScopeId,
                });
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
