using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace InfiniteLoop.Api.Persistence;

public sealed class DemoSeedOptions
{
    public const string SectionName = "Seed:DemoAccounts";

    /// <summary>Creates the synthetic demo accounts. Off unless set explicitly, so no hosted environment gets them by accident.</summary>
    public bool Enabled { get; set; }

    /// <summary>Demo password, supplied by configuration for local use only. It is never stored in the repository.</summary>
    public string? Password { get; set; }
}

/// <summary>Stable identifiers so the seed can run any number of times and change nothing after the first run.</summary>
public static class SeedIds
{
    public static readonly Guid AuroraResidence = Guid.Parse("018f0000-0000-7000-8000-000000000001");
    public static readonly Guid Unit4B = Guid.Parse("018f0000-0000-7000-8000-000000000002");
    public static readonly Guid PersonAna = Guid.Parse("018f0000-0000-7000-8000-000000000003");
    public static readonly Guid LeaseUnit4B = Guid.Parse("018f0000-0000-7000-8000-000000000004");
    public static readonly Guid AccountAna = Guid.Parse("018f0000-0000-7000-8000-000000000005");
    public static readonly Guid RoleAssignmentAna = Guid.Parse("018f0000-0000-7000-8000-000000000006");

    public const string AnaEmail = "ana.demo@example.test";
}

/// <summary>
/// Synthetic data only. The domain rows are written first, because every account needs its person to exist.
/// Accounts are created through Identity so password hashing stays there.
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
        if (!await db.Buildings.AnyAsync(b => b.Id == SeedIds.AuroraResidence, cancellationToken))
        {
            db.Buildings.Add(new Building { Id = SeedIds.AuroraResidence, Name = "Aurora Residence" });
        }

        if (!await db.Units.AnyAsync(u => u.Id == SeedIds.Unit4B, cancellationToken))
        {
            db.Units.Add(new Unit { Id = SeedIds.Unit4B, BuildingId = SeedIds.AuroraResidence, Number = "4B", UnitType = "Apartment" });
        }

        if (!await db.People.AnyAsync(p => p.Id == SeedIds.PersonAna, cancellationToken))
        {
            db.People.Add(new Person { Id = SeedIds.PersonAna, DisplayName = "Ana Demo" });
        }

        if (!await db.Leases.AnyAsync(l => l.Id == SeedIds.LeaseUnit4B, cancellationToken))
        {
            db.Leases.Add(new Lease
            {
                Id = SeedIds.LeaseUnit4B,
                UnitId = SeedIds.Unit4B,
                State = LeaseState.Active,
                StartDate = new DateOnly(2026, 1, 1),
                EndDate = new DateOnly(2027, 12, 31),
            });
        }

        if (!await db.LeaseTenants.AnyAsync(t => t.LeaseId == SeedIds.LeaseUnit4B && t.PersonId == SeedIds.PersonAna, cancellationToken))
        {
            db.LeaseTenants.Add(new LeaseTenant { LeaseId = SeedIds.LeaseUnit4B, PersonId = SeedIds.PersonAna });
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedAccountsAsync(CancellationToken cancellationToken)
    {
        var password = options.Value.Password;
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException($"{DemoSeedOptions.SectionName}:Password must be set when demo accounts are enabled.");
        }

        var account = await users.FindByEmailAsync(SeedIds.AnaEmail);
        if (account is null)
        {
            account = new Account
            {
                Id = SeedIds.AccountAna,
                UserName = SeedIds.AnaEmail,
                Email = SeedIds.AnaEmail,
                EmailConfirmed = true,
                PersonId = SeedIds.PersonAna,
                IsActive = true,
            };

            var created = await users.CreateAsync(account, password);
            if (!created.Succeeded)
            {
                throw new InvalidOperationException(
                    "The demo account could not be created: " + string.Join(", ", created.Errors.Select(e => e.Code)));
            }
        }

        if (!await db.RoleAssignments.AnyAsync(r => r.Id == SeedIds.RoleAssignmentAna, cancellationToken))
        {
            db.RoleAssignments.Add(new RoleAssignment
            {
                Id = SeedIds.RoleAssignmentAna,
                AccountId = account.Id,
                Role = RoleKind.Resident,
                ScopeType = ScopeKind.Unit,
                ScopeId = SeedIds.Unit4B,
            });
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
