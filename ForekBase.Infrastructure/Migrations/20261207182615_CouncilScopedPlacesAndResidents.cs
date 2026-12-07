using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <summary>
    /// Gives a resident and a village section the council of the village they belong to, so the
    /// council query filter has a column on the row to read.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Phase H, the places and the people in them. Module 03's requirements 73 and 75: nothing
    /// in <c>CommunityMembersService</c> mentioned a council at all, so a clerk confined to one
    /// council saw every resident the installation held.
    /// </para>
    /// <para>
    /// Both columns are <b>derived</b>, not asserted — the council of a resident is a fact
    /// about the village they live in. They are therefore backfilled from the village here and
    /// maintained by <c>ApplicationDbContext.StampCouncilFromVillage</c> afterwards, and the
    /// backfill is <b>verified row by row</b> rather than assumed: a row left on an empty
    /// council would be invisible to every confined user, which is the worst outcome available
    /// — a silent, partial register that looks complete.
    /// </para>
    /// </remarks>
    public partial class CouncilScopedPlacesAndResidents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Preconditions. Both tables and the village they derive from have to be where this
            // thinks they are, and neither column may already exist under another meaning.
            migrationBuilder.Sql(@"
IF OBJECT_ID('MasterData.Villages', 'U') IS NULL
    THROW 50200, 'MasterData.Villages is missing, so no council can be derived.', 1;

IF OBJECT_ID('MasterData.Members', 'U') IS NULL
    THROW 50201, 'MasterData.Members is missing.', 1;

IF OBJECT_ID('MasterData.VillageSection', 'U') IS NULL
    THROW 50202, 'MasterData.VillageSection is missing.', 1;

IF COL_LENGTH('MasterData.Members', 'TraditionalCouncilId') IS NOT NULL
    THROW 50203, 'Members.TraditionalCouncilId already exists. This migration has already been applied, or the column means something else.', 1;

IF COL_LENGTH('MasterData.VillageSection', 'TraditionalCouncilId') IS NOT NULL
    THROW 50204, 'VillageSection.TraditionalCouncilId already exists.', 1;

-- A resident or a section whose village does not exist cannot be given a council, and would
-- be left invisible to everyone. Refused here, with the count, rather than discovered later.
DECLARE @OrphanMembers int =
    (SELECT COUNT(*) FROM MasterData.Members m
      WHERE NOT EXISTS (SELECT 1 FROM MasterData.Villages v WHERE v.Id = m.VillageId));

IF @OrphanMembers > 0
    THROW 50205, 'Some residents name a village that does not exist, so no council can be derived for them. Fix the village references first.', 1;

DECLARE @OrphanSections int =
    (SELECT COUNT(*) FROM MasterData.VillageSection s
      WHERE NOT EXISTS (SELECT 1 FROM MasterData.Villages v WHERE v.Id = s.VillageId));

IF @OrphanSections > 0
    THROW 50206, 'Some village sections name a village that does not exist.', 1;

-- And a village with no council of its own would propagate an empty council to everybody
-- living in it.
IF EXISTS (SELECT 1 FROM MasterData.Villages
            WHERE TraditionalCouncilId IS NULL
               OR TraditionalCouncilId = '00000000-0000-0000-0000-000000000000')
    THROW 50207, 'Some villages belong to no traditional council, so the residents of them could not be scoped.', 1;
");

            migrationBuilder.AddColumn<Guid>(
                name: "TraditionalCouncilId",
                schema: "MasterData",
                table: "VillageSection",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TraditionalCouncilId",
                schema: "MasterData",
                table: "Members",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            // The backfill. Every existing row takes the council of its village, which is the
            // only answer there is: the column records a fact that was always true and merely
            // had nowhere to be written.
            migrationBuilder.Sql(@"
UPDATE m
   SET m.TraditionalCouncilId = v.TraditionalCouncilId
  FROM MasterData.Members m
  JOIN MasterData.Villages v ON v.Id = m.VillageId;

UPDATE s
   SET s.TraditionalCouncilId = v.TraditionalCouncilId
  FROM MasterData.VillageSection s
  JOIN MasterData.Villages v ON v.Id = s.VillageId;
");

            migrationBuilder.CreateIndex(
                name: "IX_VillageSection_Council",
                schema: "MasterData",
                table: "VillageSection",
                columns: new[] { "TenantId", "TraditionalCouncilId" });

            migrationBuilder.CreateIndex(
                name: "IX_CommunityMember_Council",
                schema: "MasterData",
                table: "Members",
                columns: new[] { "TenantId", "TraditionalCouncilId" });

            // Verification. The backfill is the whole risk in this migration, so it is read
            // back two ways: nothing left empty, and nothing disagreeing with its village.
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM MasterData.Members
            WHERE TraditionalCouncilId = '00000000-0000-0000-0000-000000000000')
    THROW 50210, 'Residents were left on an empty council. They would be invisible to every confined user.', 1;

IF EXISTS (SELECT 1 FROM MasterData.VillageSection
            WHERE TraditionalCouncilId = '00000000-0000-0000-0000-000000000000')
    THROW 50211, 'Village sections were left on an empty council.', 1;

IF EXISTS (SELECT 1 FROM MasterData.Members m
            JOIN MasterData.Villages v ON v.Id = m.VillageId
           WHERE m.TraditionalCouncilId <> v.TraditionalCouncilId)
    THROW 50212, 'A resident''s council does not match the council of the village they live in.', 1;

IF EXISTS (SELECT 1 FROM MasterData.VillageSection s
            JOIN MasterData.Villages v ON v.Id = s.VillageId
           WHERE s.TraditionalCouncilId <> v.TraditionalCouncilId)
    THROW 50213, 'A section''s council does not match the council of its village.', 1;

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'IX_CommunityMember_Council' AND object_id = OBJECT_ID('MasterData.Members'))
    THROW 50214, 'IX_CommunityMember_Council was not created. Every read of the residents'' register now carries this predicate.', 1;

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'IX_VillageSection_Council' AND object_id = OBJECT_ID('MasterData.VillageSection'))
    THROW 50215, 'IX_VillageSection_Council was not created.', 1;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Unguarded on purpose, unlike the Phase G migrations. These columns hold nothing
            // that is not also derivable from the village, so dropping them loses no fact —
            // only the scoping, which is what reverting this migration means to undo.
            migrationBuilder.DropIndex(
                name: "IX_VillageSection_Council",
                schema: "MasterData",
                table: "VillageSection");

            migrationBuilder.DropIndex(
                name: "IX_CommunityMember_Council",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "TraditionalCouncilId",
                schema: "MasterData",
                table: "VillageSection");

            migrationBuilder.DropColumn(
                name: "TraditionalCouncilId",
                schema: "MasterData",
                table: "Members");
        }
    }
}
