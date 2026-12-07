using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <summary>
    /// Gives a role grant a real foreign key to the account it was granted to, and removes
    /// the two columns EF invented because it never had one. Phase G.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <c>UserRole.UserId</c> holds a <c>UserAccount</c> identifier and is the column the
    /// whole authorization path reads — <c>PermissionCache</c> loads a user's grants with
    /// <c>ur.UserId == userId AND ur.IsActive</c>. It was never configured as a relationship,
    /// so it had <b>no foreign key and no index</b>. EF built the two relationships it could
    /// infer instead: the <c>UserAccount.UserRoles</c> collection became a shadow
    /// <c>UserAccountId</c>, and a navigation to the legacy survey <c>User</c> entity — which
    /// keys on an <c>int</c>, so <c>UserId</c> could not serve it — became <c>UserId1</c>,
    /// carrying a real foreign key from the permissions table to the survey table.
    /// </para>
    /// <para>
    /// Nothing ever wrote either column. Both were null on every row, they held the only
    /// indexes on the user side of the table, and <c>UserAccount.UserRoles</c> was therefore
    /// permanently empty because it joined on one of them — which is why the authorization
    /// filter has that approach commented out. Meanwhile a grant could name an account that
    /// does not exist, and deleting an account left its grants behind.
    /// </para>
    /// <para>
    /// The unique index is filtered to <c>IsActive = 1</c>: one <i>live</i> grant of a role to
    /// an account, with revoked rows free to accumulate because they are the record of who
    /// held what. It also stops the duplicate rows the service used to insert when a revoked
    /// role was granted again.
    /// </para>
    /// </remarks>
    public partial class UserRoleAccountForeignKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Guards. Each names the condition it refuses to proceed under, rather than
            // letting the failure surface as a constraint violation with no explanation.
            //
            // The two data guards matter on any database but this one: a grant pointing at an
            // account that no longer exists would fail the foreign key, and two live grants of
            // one role to one account would fail the unique index. Both are possible precisely
            // because neither constraint has existed until now. Neither is repaired here -
            // deciding which duplicate to keep, or whose orphaned permissions to discard, is
            // not a migration's business.
            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.tables t
               JOIN sys.schemas s ON s.schema_id = t.schema_id
               WHERE s.name = 'Authentication' AND t.name = 'UserRole')
    THROW 50150, 'Authentication.UserRole does not exist. Apply the earlier migrations first.', 1;

IF NOT EXISTS (SELECT 1 FROM sys.tables t
               JOIN sys.schemas s ON s.schema_id = t.schema_id
               WHERE s.name = 'Authentication' AND t.name = 'UserAccount')
    THROW 50151, 'Authentication.UserAccount does not exist, so the foreign key cannot be created.', 1;

IF EXISTS (SELECT 1 FROM sys.foreign_keys
           WHERE name = 'FK_UserRole_UserAccount_UserId')
    THROW 50152, 'FK_UserRole_UserAccount_UserId already exists. This migration has already been applied.', 1;

IF EXISTS (SELECT 1 FROM [Authentication].[UserRole] ur
           WHERE NOT EXISTS (SELECT 1 FROM [Authentication].[UserAccount] ua WHERE ua.[Id] = ur.[UserId]))
    THROW 50153, 'Some role grants name an account that does not exist. Resolve those rows before adding the foreign key; this migration will not discard anybody''s permissions for them.', 1;

IF EXISTS (SELECT [UserId], [RoleId] FROM [Authentication].[UserRole]
           WHERE [IsActive] = 1
           GROUP BY [UserId], [RoleId] HAVING COUNT(*) > 1)
    THROW 50154, 'An account holds the same role through more than one live grant. Deactivate the duplicates before adding the unique index; this migration will not choose which one to keep.', 1;
");

            // Both columns are dropped, and both are always null - but a database that somehow
            // has values in them is a database where something unknown has been writing to the
            // permissions table, and that is worth stopping for rather than discarding.
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM sys.columns
           WHERE object_id = OBJECT_ID('Authentication.UserRole') AND name = 'UserAccountId')
   AND EXISTS (SELECT 1 FROM [Authentication].[UserRole] WHERE [UserAccountId] IS NOT NULL)
    THROW 50155, 'UserRole.UserAccountId holds values. It is a shadow column nothing should ever have written; investigate before it is dropped.', 1;

IF EXISTS (SELECT 1 FROM sys.columns
           WHERE object_id = OBJECT_ID('Authentication.UserRole') AND name = 'UserId1')
   AND EXISTS (SELECT 1 FROM [Authentication].[UserRole] WHERE [UserId1] IS NOT NULL)
    THROW 50156, 'UserRole.UserId1 holds values. It is a shadow foreign key into the survey tables that nothing should ever have written; investigate before it is dropped.', 1;
");

            migrationBuilder.DropForeignKey(
                name: "FK_UserRole_UserAccount_UserAccountId",
                schema: "Authentication",
                table: "UserRole");

            migrationBuilder.DropForeignKey(
                name: "FK_UserRole_User_UserId1",
                schema: "Authentication",
                table: "UserRole");

            migrationBuilder.DropIndex(
                name: "IX_UserRole_UserAccountId",
                schema: "Authentication",
                table: "UserRole");

            migrationBuilder.DropIndex(
                name: "IX_UserRole_UserId1",
                schema: "Authentication",
                table: "UserRole");

            migrationBuilder.DropColumn(
                name: "UserAccountId",
                schema: "Authentication",
                table: "UserRole");

            migrationBuilder.DropColumn(
                name: "UserId1",
                schema: "Authentication",
                table: "UserRole");

            migrationBuilder.CreateIndex(
                name: "IX_UserRole_User_Role_Active",
                schema: "Authentication",
                table: "UserRole",
                columns: new[] { "UserId", "RoleId" },
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.AddForeignKey(
                name: "FK_UserRole_UserAccount_UserId",
                schema: "Authentication",
                table: "UserRole",
                column: "UserId",
                principalSchema: "Authentication",
                principalTable: "UserAccount",
                principalColumn: "Id");

            // Verification. A migration that half-applied is worse than one that failed, and
            // every piece of this one is a thing the table has never had - so each is checked
            // to exist, and the two dropped columns are checked to be gone.
            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys
               WHERE name = 'FK_UserRole_UserAccount_UserId'
                 AND parent_object_id = OBJECT_ID('Authentication.UserRole')
                 AND is_disabled = 0)
    THROW 50157, 'FK_UserRole_UserAccount_UserId is missing or disabled, so UserRole.UserId is still unconstrained.', 1;

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = 'IX_UserRole_User_Role_Active'
                 AND object_id = OBJECT_ID('Authentication.UserRole')
                 AND is_unique = 1
                 AND has_filter = 1)
    THROW 50158, 'IX_UserRole_User_Role_Active is missing, not unique, or not filtered.', 1;

IF EXISTS (SELECT 1 FROM sys.columns
           WHERE object_id = OBJECT_ID('Authentication.UserRole') AND name = 'UserAccountId')
    THROW 50159, 'UserRole.UserAccountId is still present.', 1;

IF EXISTS (SELECT 1 FROM sys.columns
           WHERE object_id = OBJECT_ID('Authentication.UserRole') AND name = 'UserId1')
    THROW 50160, 'UserRole.UserId1 is still present, so the permissions table still has a foreign key into the survey tables.', 1;

-- The survey tables are deliberately left alone. Removing the navigation that caused
-- UserId1 made them unreachable from the model, and EF first scaffolded dropping them
-- outright; they are mapped explicitly now instead. If this fails, that mapping was lost.
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'User' AND SCHEMA_NAME(schema_id) = 'dbo')
    THROW 50161, 'The legacy User table was dropped. This migration must not touch the survey tables.', 1;

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'SurveyResponse')
    THROW 50162, 'The SurveyResponse table was dropped. This migration must not touch the survey tables.', 1;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserRole_UserAccount_UserId",
                schema: "Authentication",
                table: "UserRole");

            migrationBuilder.DropIndex(
                name: "IX_UserRole_User_Role_Active",
                schema: "Authentication",
                table: "UserRole");

            migrationBuilder.AddColumn<Guid>(
                name: "UserAccountId",
                schema: "Authentication",
                table: "UserRole",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "UserId1",
                schema: "Authentication",
                table: "UserRole",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserRole_UserAccountId",
                schema: "Authentication",
                table: "UserRole",
                column: "UserAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_UserRole_UserId1",
                schema: "Authentication",
                table: "UserRole",
                column: "UserId1");

            migrationBuilder.AddForeignKey(
                name: "FK_UserRole_UserAccount_UserAccountId",
                schema: "Authentication",
                table: "UserRole",
                column: "UserAccountId",
                principalSchema: "Authentication",
                principalTable: "UserAccount",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_UserRole_User_UserId1",
                schema: "Authentication",
                table: "UserRole",
                column: "UserId1",
                principalTable: "User",
                principalColumn: "Id");
        }
    }
}
