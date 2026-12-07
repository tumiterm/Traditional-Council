using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <summary>
    /// Joins a council membership to a system user account, and records why a role was granted.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Module 03 Phase G: requirement 29 (a member may have a login), requirement 30 (roles may
    /// be granted to a member), requirement 31 (and nothing is granted by the membership
    /// itself) and requirement 52 (what the seat earned goes when the seat goes).
    /// </para>
    /// <para>
    /// Three columns and two guarantees the service cannot give on its own. One account serves
    /// at most one current membership, which a filtered unique index says; and the withdrawal
    /// flag means something only on a revoked, membership-earned grant, which a check
    /// constraint says. Both are checked after the fact below rather than taken on trust.
    /// </para>
    /// </remarks>
    public partial class CouncilMemberSystemAccess : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Preconditions. This migration adds a foreign key in each direction between the
            // permission tables and the council register, so both ends have to be where it
            // thinks they are, and neither column may already exist under another meaning.
            migrationBuilder.Sql(@"
IF OBJECT_ID('MasterData.CouncilMembers', 'U') IS NULL
    THROW 50170, 'MasterData.CouncilMembers is missing. Run the council member migrations first.', 1;

IF OBJECT_ID('Authentication.UserAccount', 'U') IS NULL
    THROW 50171, 'Authentication.UserAccount is missing.', 1;

IF OBJECT_ID('Authentication.UserRole', 'U') IS NULL
    THROW 50172, 'Authentication.UserRole is missing.', 1;

IF COL_LENGTH('MasterData.CouncilMembers', 'UserAccountId') IS NOT NULL
    THROW 50173, 'CouncilMembers.UserAccountId already exists. This migration has already been applied, or the column means something else.', 1;

IF COL_LENGTH('Authentication.UserRole', 'TraditionalCouncilMemberId') IS NOT NULL
    THROW 50174, 'UserRole.TraditionalCouncilMemberId already exists.', 1;

-- Phase G's own foreign key has to be in place: this migration's grant provenance is only
-- meaningful if a grant already points at a real account.
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_UserRole_UserAccount_UserId')
    THROW 50175, 'FK_UserRole_UserAccount_UserId is missing. Apply UserRoleAccountForeignKey first.', 1;
");

            migrationBuilder.AddColumn<Guid>(
                name: "TraditionalCouncilMemberId",
                schema: "Authentication",
                table: "UserRole",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "WithdrawnWithMembership",
                schema: "Authentication",
                table: "UserRole",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "UserAccountId",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserRole_TraditionalCouncilMember",
                schema: "Authentication",
                table: "UserRole",
                column: "TraditionalCouncilMemberId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_UserRole_WithdrawnWithMembership",
                schema: "Authentication",
                table: "UserRole",
                sql: "[WithdrawnWithMembership] = 0 OR ([IsActive] = 0 AND [TraditionalCouncilMemberId] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembers_UserAccount_Active",
                schema: "MasterData",
                table: "CouncilMembers",
                columns: new[] { "TenantId", "UserAccountId" },
                unique: true,
                filter: "[IsActive] = 1 AND [UserAccountId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembers_UserAccountId",
                schema: "MasterData",
                table: "CouncilMembers",
                column: "UserAccountId");

            migrationBuilder.AddForeignKey(
                name: "FK_CouncilMembers_UserAccount_UserAccountId",
                schema: "MasterData",
                table: "CouncilMembers",
                column: "UserAccountId",
                principalSchema: "Authentication",
                principalTable: "UserAccount",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_UserRole_CouncilMembers_TraditionalCouncilMemberId",
                schema: "Authentication",
                table: "UserRole",
                column: "TraditionalCouncilMemberId",
                principalSchema: "MasterData",
                principalTable: "CouncilMembers",
                principalColumn: "Id");

            // Verification. Each of these is a guarantee something above is relied upon for,
            // so each is read back from the catalogue rather than assumed.
            migrationBuilder.Sql(@"
IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE name = 'FK_CouncilMembers_UserAccount_UserAccountId' AND is_disabled = 0)
    THROW 50180, 'FK_CouncilMembers_UserAccount_UserAccountId was not created, or is disabled.', 1;

IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE name = 'FK_UserRole_CouncilMembers_TraditionalCouncilMemberId' AND is_disabled = 0)
    THROW 50181, 'FK_UserRole_CouncilMembers_TraditionalCouncilMemberId was not created, or is disabled.', 1;

-- Unique AND filtered. Unique but unfiltered would stop a person ever being re-appointed
-- with the account they had; filtered but not unique would guarantee nothing at all.
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'IX_CouncilMembers_UserAccount_Active'
      AND object_id = OBJECT_ID('MasterData.CouncilMembers')
      AND is_unique = 1
      AND has_filter = 1)
    THROW 50182, 'IX_CouncilMembers_UserAccount_Active is missing, not unique, or not filtered.', 1;

IF NOT EXISTS (
    SELECT 1 FROM sys.check_constraints
    WHERE name = 'CK_UserRole_WithdrawnWithMembership' AND is_disabled = 0 AND is_not_trusted = 0)
    THROW 50183, 'CK_UserRole_WithdrawnWithMembership is missing, disabled or untrusted.', 1;

-- Phase G's own work must still be standing: the two shadow columns gone and the one live
-- grant per account per role index intact. A migration that quietly undid either of those
-- would take the permission table back to where it was.
IF COL_LENGTH('Authentication.UserRole', 'UserAccountId') IS NOT NULL
    THROW 50184, 'The shadow column UserRole.UserAccountId has come back.', 1;

IF COL_LENGTH('Authentication.UserRole', 'UserId1') IS NOT NULL
    THROW 50185, 'The shadow column UserRole.UserId1 has come back.', 1;

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'IX_UserRole_User_Role_Active'
      AND object_id = OBJECT_ID('Authentication.UserRole')
      AND is_unique = 1
      AND has_filter = 1)
    THROW 50186, 'IX_UserRole_User_Role_Active is missing, not unique, or not filtered.', 1;

-- Nothing may have been granted on the strength of a membership yet: this migration only
-- created the column. A row here would mean the column was already in use under another name.
IF EXISTS (SELECT 1 FROM Authentication.UserRole WHERE TraditionalCouncilMemberId IS NOT NULL)
    THROW 50187, 'A grant already carries a council membership. The column was in use before this migration.', 1;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Guarded, because dropping these columns throws away who had access through which
            // seat - and on a database where the account link is in use, the membership records
            // would lose their logins silently.
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM MasterData.CouncilMembers WHERE UserAccountId IS NOT NULL)
    THROW 50188, 'Council memberships are linked to system accounts. Reverting would discard those links.', 1;

IF EXISTS (SELECT 1 FROM Authentication.UserRole WHERE TraditionalCouncilMemberId IS NOT NULL)
    THROW 50189, 'Role grants are recorded against council memberships. Reverting would discard why they were granted.', 1;
");

            migrationBuilder.DropForeignKey(
                name: "FK_CouncilMembers_UserAccount_UserAccountId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropForeignKey(
                name: "FK_UserRole_CouncilMembers_TraditionalCouncilMemberId",
                schema: "Authentication",
                table: "UserRole");

            migrationBuilder.DropIndex(
                name: "IX_UserRole_TraditionalCouncilMember",
                schema: "Authentication",
                table: "UserRole");

            migrationBuilder.DropCheckConstraint(
                name: "CK_UserRole_WithdrawnWithMembership",
                schema: "Authentication",
                table: "UserRole");

            migrationBuilder.DropIndex(
                name: "IX_CouncilMembers_UserAccount_Active",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropIndex(
                name: "IX_CouncilMembers_UserAccountId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropColumn(
                name: "TraditionalCouncilMemberId",
                schema: "Authentication",
                table: "UserRole");

            migrationBuilder.DropColumn(
                name: "WithdrawnWithMembership",
                schema: "Authentication",
                table: "UserRole");

            migrationBuilder.DropColumn(
                name: "UserAccountId",
                schema: "MasterData",
                table: "CouncilMembers");
        }
    }
}
