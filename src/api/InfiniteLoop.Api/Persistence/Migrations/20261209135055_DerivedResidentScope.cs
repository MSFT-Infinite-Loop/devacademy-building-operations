using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InfiniteLoop.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DerivedResidentScope : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_RoleAssignments_Scope",
                table: "RoleAssignments");

            // A Resident's units come from the person's current leases, not from the assignment (data model, #39). Existing rows
            // from the first version of the slice carried the unit; convert them so the old scope can no longer be mistaken for access.
            migrationBuilder.Sql("UPDATE \"RoleAssignments\" SET \"ScopeType\" = 'Derived', \"ScopeId\" = NULL WHERE \"Role\" = 'Resident' AND \"ScopeType\" = 'Unit';");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RoleAssignments_Scope",
                table: "RoleAssignments",
                sql: "(\"ScopeType\" IN ('Platform', 'Derived') AND \"ScopeId\" IS NULL) OR (\"ScopeType\" IN ('Building', 'Unit') AND \"ScopeId\" IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_RoleAssignments_Scope",
                table: "RoleAssignments");

            // The unit that a derived assignment stood for cannot be restored, so a rollback leaves it without a scope.
            migrationBuilder.Sql("UPDATE \"RoleAssignments\" SET \"ScopeType\" = 'Platform' WHERE \"ScopeType\" = 'Derived';");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RoleAssignments_Scope",
                table: "RoleAssignments",
                sql: "(\"ScopeType\" = 'Platform' AND \"ScopeId\" IS NULL) OR (\"ScopeType\" <> 'Platform' AND \"ScopeId\" IS NOT NULL)");
        }
    }
}
