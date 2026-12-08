using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace InfiniteLoop.Api.Persistence;

/// <summary>
/// Provisional schema for the walking skeleton. Roles live in <see cref="RoleAssignments"/> (scoped), not in Identity roles,
/// so the context derives from <see cref="IdentityUserContext{TUser, TKey}"/> and creates no Identity role tables.
/// The database owner reviews names and constraints (database ADR, #29).
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityUserContext<Account, Guid>(options), IDataProtectionKeyContext
{
    /// <summary>Shared key ring, so a cookie issued by one API replica can be read by every other replica.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    public DbSet<Person> People => Set<Person>();

    public DbSet<RoleAssignment> RoleAssignments => Set<RoleAssignment>();

    public DbSet<Building> Buildings => Set<Building>();

    public DbSet<Unit> Units => Set<Unit>();

    public DbSet<Lease> Leases => Set<Lease>();

    public DbSet<LeaseTenant> LeaseTenants => Set<LeaseTenant>();

    public DbSet<UserSession> UserSessions => Set<UserSession>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        base.OnModelCreating(builder);
        var modelBuilder = builder;

        modelBuilder.Entity<Account>(account =>
        {
            account.ToTable("Accounts");
            account.HasIndex(a => a.PersonId).IsUnique();
            account.HasOne(a => a.Person)
                .WithOne()
                .HasForeignKey<Account>(a => a.PersonId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("AccountClaims");
        modelBuilder.Entity<IdentityUserLogin<Guid>>().ToTable("AccountLogins");
        modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable("AccountTokens");

        modelBuilder.Entity<Person>(person =>
        {
            person.ToTable("People");
            person.Property(p => p.Id).ValueGeneratedNever();
            person.Property(p => p.DisplayName).HasMaxLength(200).IsRequired();
        });

        modelBuilder.Entity<RoleAssignment>(assignment =>
        {
            assignment.ToTable("RoleAssignments", table => table.HasCheckConstraint(
                "CK_RoleAssignments_Scope",
                "(\"ScopeType\" = 'Platform' AND \"ScopeId\" IS NULL) OR (\"ScopeType\" <> 'Platform' AND \"ScopeId\" IS NOT NULL)"));
            assignment.Property(a => a.Id).ValueGeneratedNever();
            assignment.Property(a => a.Role).HasConversion<string>().HasMaxLength(30);
            assignment.Property(a => a.ScopeType).HasConversion<string>().HasMaxLength(30);
            assignment.HasOne<Account>().WithMany().HasForeignKey(a => a.AccountId).OnDelete(DeleteBehavior.Restrict);
            assignment.HasIndex(a => new { a.AccountId, a.Role, a.ScopeType, a.ScopeId }).IsUnique().AreNullsDistinct(false);
        });

        modelBuilder.Entity<Building>(building =>
        {
            building.ToTable("Buildings");
            building.Property(b => b.Id).ValueGeneratedNever();
            building.Property(b => b.Name).HasMaxLength(200).IsRequired();
            building.HasIndex(b => b.Name).IsUnique();
        });

        modelBuilder.Entity<Unit>(unit =>
        {
            unit.ToTable("Units");
            unit.Property(u => u.Id).ValueGeneratedNever();
            unit.Property(u => u.Number).HasMaxLength(20).IsRequired();
            unit.Property(u => u.UnitType).HasMaxLength(50).IsRequired();
            unit.HasOne<Building>().WithMany().HasForeignKey(u => u.BuildingId).OnDelete(DeleteBehavior.Restrict);
            unit.HasIndex(u => new { u.BuildingId, u.Number }).IsUnique();
        });

        modelBuilder.Entity<Lease>(lease =>
        {
            lease.ToTable("Leases");
            lease.Property(l => l.Id).ValueGeneratedNever();
            lease.Property(l => l.State).HasConversion<string>().HasMaxLength(20);
            lease.HasOne<Unit>().WithMany().HasForeignKey(l => l.UnitId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LeaseTenant>(tenant =>
        {
            tenant.ToTable("LeaseTenants");
            tenant.HasKey(t => new { t.LeaseId, t.PersonId });
            tenant.HasOne<Lease>().WithMany().HasForeignKey(t => t.LeaseId).OnDelete(DeleteBehavior.Cascade);
            tenant.HasOne<Person>().WithMany().HasForeignKey(t => t.PersonId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<UserSession>(session =>
        {
            session.ToTable("UserSessions");
            session.Property(s => s.Id).ValueGeneratedNever();
            session.HasOne<Account>().WithMany().HasForeignKey(s => s.AccountId).OnDelete(DeleteBehavior.Cascade);
            session.HasIndex(s => s.AccountId);
        });
    }
}
