using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CouncilMemberPlacesAndLeaders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Refuse rather than half-apply. The six columns are new, and the two filtered
            // unique indexes below will not build unless the tables they point at are the
            // ones this migration was written against.
            migrationBuilder.Sql(@"
IF OBJECT_ID(N'[MasterData].[CouncilMembers]', N'U') IS NULL
    OR COL_LENGTH('MasterData.CouncilMembers', 'TenantId') IS NULL
    OR COL_LENGTH('MasterData.CouncilMembers', 'IsActive') IS NULL
    OR COL_LENGTH('MasterData.CouncilMembers', 'CommunityMemberId') IS NULL
BEGIN
    ;THROW 50100, 'Migration refused: MasterData.CouncilMembers is missing, or has no TenantId, IsActive or CommunityMemberId column, so the identity-source rule and the per-council leader indexes cannot be built.', 1;
END;

IF COL_LENGTH('MasterData.CouncilMembers', 'VillageId') IS NOT NULL
    OR COL_LENGTH('MasterData.CouncilMembers', 'VillageSectionId') IS NOT NULL
    OR COL_LENGTH('MasterData.CouncilMembers', 'WardId') IS NOT NULL
    OR COL_LENGTH('MasterData.CouncilMembers', 'TraditionalCouncilOfficeId') IS NOT NULL
    OR COL_LENGTH('MasterData.CouncilMembers', 'ChiefId') IS NOT NULL
    OR COL_LENGTH('MasterData.CouncilMembers', 'HeadsmanId') IS NOT NULL
BEGIN
    ;THROW 50101, 'Migration refused: MasterData.CouncilMembers already carries one of the place or leader columns. Reconcile the schema by hand before applying this migration.', 1;
END;

IF OBJECT_ID(N'[MasterData].[Villages]', N'U') IS NULL
    OR OBJECT_ID(N'[MasterData].[VillageSection]', N'U') IS NULL
    OR OBJECT_ID(N'[Location].[Ward]', N'U') IS NULL
    OR OBJECT_ID(N'[MasterData].[Offices]', N'U') IS NULL
    OR OBJECT_ID(N'[MasterData].[Chief]', N'U') IS NULL
    OR OBJECT_ID(N'[MasterData].[Headsman]', N'U') IS NULL
BEGIN
    ;THROW 50102, 'Migration refused: one of Villages, VillageSection, Ward, Offices, Chief or Headsman is missing, so the new foreign keys cannot be created.', 1;
END;
");

            // No backfill. The village, section and ward on a membership are the area the
            // member answers for ON THE COUNCIL, which is not the same fact as where they
            // live - a resident of Ga-Mphahlele may well be the council's member for
            // Ga-Molepo. Copying their residence across would put a claim in every row that
            // nobody at the council ever made, and it would be indistinguishable afterwards
            // from one that was captured deliberately. The columns start empty and the
            // councils fill them in.

            migrationBuilder.AddColumn<Guid>(
                name: "ChiefId",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "HeadsmanId",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TraditionalCouncilOfficeId",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "VillageId",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "VillageSectionId",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WardId",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembers_ChiefId",
                schema: "MasterData",
                table: "CouncilMembers",
                column: "ChiefId");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembers_Council_Chief_Active",
                schema: "MasterData",
                table: "CouncilMembers",
                columns: new[] { "TenantId", "TraditionalCouncilId", "ChiefId" },
                unique: true,
                filter: "[IsActive] = 1 AND [ChiefId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembers_Council_Headsman_Active",
                schema: "MasterData",
                table: "CouncilMembers",
                columns: new[] { "TenantId", "TraditionalCouncilId", "HeadsmanId" },
                unique: true,
                filter: "[IsActive] = 1 AND [HeadsmanId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembers_HeadsmanId",
                schema: "MasterData",
                table: "CouncilMembers",
                column: "HeadsmanId");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembers_TraditionalCouncilId_VillageId",
                schema: "MasterData",
                table: "CouncilMembers",
                columns: new[] { "TraditionalCouncilId", "VillageId" });

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembers_TraditionalCouncilOfficeId",
                schema: "MasterData",
                table: "CouncilMembers",
                column: "TraditionalCouncilOfficeId");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembers_VillageId",
                schema: "MasterData",
                table: "CouncilMembers",
                column: "VillageId");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembers_VillageSectionId",
                schema: "MasterData",
                table: "CouncilMembers",
                column: "VillageSectionId");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembers_WardId",
                schema: "MasterData",
                table: "CouncilMembers",
                column: "WardId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CouncilMembers_OneIdentitySource",
                schema: "MasterData",
                table: "CouncilMembers",
                sql: "(CASE WHEN [CommunityMemberId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [ChiefId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [HeadsmanId] IS NULL THEN 0 ELSE 1 END) <= 1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CouncilMembers_SectionNeedsVillage",
                schema: "MasterData",
                table: "CouncilMembers",
                sql: "[VillageSectionId] IS NULL OR [VillageId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_CouncilMembers_Chief_ChiefId",
                schema: "MasterData",
                table: "CouncilMembers",
                column: "ChiefId",
                principalSchema: "MasterData",
                principalTable: "Chief",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CouncilMembers_Headsman_HeadsmanId",
                schema: "MasterData",
                table: "CouncilMembers",
                column: "HeadsmanId",
                principalSchema: "MasterData",
                principalTable: "Headsman",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CouncilMembers_Offices_TraditionalCouncilOfficeId",
                schema: "MasterData",
                table: "CouncilMembers",
                column: "TraditionalCouncilOfficeId",
                principalSchema: "MasterData",
                principalTable: "Offices",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CouncilMembers_VillageSection_VillageSectionId",
                schema: "MasterData",
                table: "CouncilMembers",
                column: "VillageSectionId",
                principalSchema: "MasterData",
                principalTable: "VillageSection",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CouncilMembers_Villages_VillageId",
                schema: "MasterData",
                table: "CouncilMembers",
                column: "VillageId",
                principalSchema: "MasterData",
                principalTable: "Villages",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CouncilMembers_Ward_WardId",
                schema: "MasterData",
                table: "CouncilMembers",
                column: "WardId",
                principalSchema: "Location",
                principalTable: "Ward",
                principalColumn: "Id");

            // Prove what was built. The two check constraints would have failed outright if
            // any existing row broke them, so what is left to confirm is that the guarantees
            // requirements 25 and 28 lean on are actually in the database and not merely in
            // the model: one serving membership per leader per council, and a section never
            // recorded without the village it sits in.
            migrationBuilder.Sql(@"
IF NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE [name] = N'IX_CouncilMembers_Council_Chief_Active'
          AND [object_id] = OBJECT_ID(N'[MasterData].[CouncilMembers]')
          AND [is_unique] = 1 AND [has_filter] = 1)
    OR NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE [name] = N'IX_CouncilMembers_Council_Headsman_Active'
          AND [object_id] = OBJECT_ID(N'[MasterData].[CouncilMembers]')
          AND [is_unique] = 1 AND [has_filter] = 1)
BEGIN
    ;THROW 50103, 'Migration failed verification: a traditional leader could hold two current memberships of the same council, because one of the filtered unique leader indexes was not created.', 1;
END;

IF NOT EXISTS (
        SELECT 1 FROM sys.check_constraints
        WHERE [name] = N'CK_CouncilMembers_OneIdentitySource'
          AND [parent_object_id] = OBJECT_ID(N'[MasterData].[CouncilMembers]')
          AND [is_disabled] = 0)
    OR NOT EXISTS (
        SELECT 1 FROM sys.check_constraints
        WHERE [name] = N'CK_CouncilMembers_SectionNeedsVillage'
          AND [parent_object_id] = OBJECT_ID(N'[MasterData].[CouncilMembers]')
          AND [is_disabled] = 0)
BEGIN
    ;THROW 50104, 'Migration failed verification: one of the CouncilMembers check constraints is missing or disabled, so a membership could name two people at once or a section with no village.', 1;
END;

IF COL_LENGTH('MasterData.CouncilMembers', 'VillageId') IS NULL
    OR COL_LENGTH('MasterData.CouncilMembers', 'VillageSectionId') IS NULL
    OR COL_LENGTH('MasterData.CouncilMembers', 'WardId') IS NULL
    OR COL_LENGTH('MasterData.CouncilMembers', 'TraditionalCouncilOfficeId') IS NULL
    OR COL_LENGTH('MasterData.CouncilMembers', 'ChiefId') IS NULL
    OR COL_LENGTH('MasterData.CouncilMembers', 'HeadsmanId') IS NULL
BEGIN
    ;THROW 50105, 'Migration failed verification: one of the six place or leader columns is missing from MasterData.CouncilMembers.', 1;
END;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CouncilMembers_Chief_ChiefId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropForeignKey(
                name: "FK_CouncilMembers_Headsman_HeadsmanId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropForeignKey(
                name: "FK_CouncilMembers_Offices_TraditionalCouncilOfficeId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropForeignKey(
                name: "FK_CouncilMembers_VillageSection_VillageSectionId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropForeignKey(
                name: "FK_CouncilMembers_Villages_VillageId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropForeignKey(
                name: "FK_CouncilMembers_Ward_WardId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropIndex(
                name: "IX_CouncilMembers_ChiefId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropIndex(
                name: "IX_CouncilMembers_Council_Chief_Active",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropIndex(
                name: "IX_CouncilMembers_Council_Headsman_Active",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropIndex(
                name: "IX_CouncilMembers_HeadsmanId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropIndex(
                name: "IX_CouncilMembers_TraditionalCouncilId_VillageId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropIndex(
                name: "IX_CouncilMembers_TraditionalCouncilOfficeId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropIndex(
                name: "IX_CouncilMembers_VillageId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropIndex(
                name: "IX_CouncilMembers_VillageSectionId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropIndex(
                name: "IX_CouncilMembers_WardId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CouncilMembers_OneIdentitySource",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CouncilMembers_SectionNeedsVillage",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropColumn(
                name: "ChiefId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropColumn(
                name: "HeadsmanId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropColumn(
                name: "TraditionalCouncilOfficeId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropColumn(
                name: "VillageId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropColumn(
                name: "VillageSectionId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropColumn(
                name: "WardId",
                schema: "MasterData",
                table: "CouncilMembers");
        }
    }
}
