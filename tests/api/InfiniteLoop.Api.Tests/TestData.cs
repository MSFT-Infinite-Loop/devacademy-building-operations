using InfiniteLoop.Api.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace InfiniteLoop.Api.Tests;

/// <summary>Negative authorization cases are built by the tests, not added to the demo seed.</summary>
public static class TestData
{
    public static async Task<string> CreateManagerAsync(ApiFactory factory, params Guid[] buildingIds)
    {
        ArgumentNullException.ThrowIfNull(factory);
        await using var scope = factory.Services.CreateAsyncScope();
        var (db, users) = Resolve(scope);
        var (email, account) = await CreateAccountAsync(db, users);

        foreach (var buildingId in buildingIds)
        {
            db.RoleAssignments.Add(new RoleAssignment
            {
                Id = Guid.NewGuid(),
                AccountId = account.Id,
                Role = RoleKind.BuildingManager,
                ScopeType = ScopeKind.Building,
                ScopeId = buildingId,
            });
        }

        await db.SaveChangesAsync();
        return email;
    }

    /// <summary>
    /// A Resident whose role assignment still says unit 4B, with a lease on 4B in the given state and dates relative to today.
    /// The assignment is kept in every case, so a test shows that the assignment alone grants nothing.
    /// </summary>
    public static async Task<string> CreateResidentWithLeaseAsync(ApiFactory factory, LeaseState state, int startOffsetDays, int? endOffsetDays)
    {
        ArgumentNullException.ThrowIfNull(factory);
        await using var scope = factory.Services.CreateAsyncScope();
        var (db, users) = Resolve(scope);
        var (email, account) = await CreateAccountAsync(db, users);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var leaseId = Guid.NewGuid();
        db.RoleAssignments.Add(new RoleAssignment
        {
            Id = Guid.NewGuid(),
            AccountId = account.Id,
            Role = RoleKind.Resident,
            ScopeType = ScopeKind.Unit,
            ScopeId = SeedIds.Unit4B,
        });
        db.Leases.Add(new Lease
        {
            Id = leaseId,
            UnitId = SeedIds.Unit4B,
            State = state,
            StartDate = today.AddDays(startOffsetDays),
            EndDate = endOffsetDays is { } end ? today.AddDays(end) : null,
        });
        await db.SaveChangesAsync();

        db.LeaseTenants.Add(new LeaseTenant { LeaseId = leaseId, PersonId = account.PersonId });
        await db.SaveChangesAsync();
        return email;
    }

    private static (AppDbContext Db, UserManager<Account> Users) Resolve(AsyncServiceScope scope) =>
        (scope.ServiceProvider.GetRequiredService<AppDbContext>(), scope.ServiceProvider.GetRequiredService<UserManager<Account>>());

    private static async Task<(string Email, Account Account)> CreateAccountAsync(AppDbContext db, UserManager<Account> users)
    {
        var personId = Guid.NewGuid();
        db.People.Add(new Person { Id = personId, DisplayName = "Test person" });
        await db.SaveChangesAsync();

        var email = $"{Guid.NewGuid():N}@example.test";
        var account = new Account { Id = Guid.NewGuid(), UserName = email, Email = email, PersonId = personId };
        var result = await users.CreateAsync(account, TestAccounts.Password);
        Assert.True(result.Succeeded, string.Join(", ", result.Errors.Select(e => e.Code)));
        return (email, account);
    }
}
