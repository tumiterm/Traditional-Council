using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <summary>
    /// Gives cultural events, initiation schools and circumcision initiates the council they
    /// belong to, and makes an event's village required.
    /// </summary>
    /// <remarks>
    /// <para>
    /// None of the three was council-scoped, so every council read every other council's
    /// ceremonies, schools and initiates. Each gets a denormalised
    /// <c>TraditionalCouncilId</c> for the query filter to read, maintained afterwards by
    /// <c>ApplicationDbContext.StampCouncilFromOwner</c> and settable by no caller.
    /// </para>
    /// <para>
    /// An event's and a school's council is its village's. An initiate's is the resident's, not
    /// the school's: a young man may be initiated across a council boundary and remains his own
    /// council's concern while he is there, and <c>InitiationSchoolId</c> is optional in any
    /// case, so a school-derived council would be missing exactly when a man has been
    /// registered but not yet placed.
    /// </para>
    /// <para>
    /// The backfill is the whole risk here, so it is bracketed: refused outright if anything
    /// would be left on an empty council, and read back two ways afterwards. The scaffolded
    /// version of this migration did none of that - it added the three columns with
    /// <c>Guid.Empty</c> as the default and left them there, which for a register with rows in
    /// it means rows no confined user can ever read, and it turned an event with no village
    /// into one pointing at an empty identifier.
    /// </para>
    /// </remarks>
    public partial class CulturalLifeCouncilScoping : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // --- Preconditions. Everything this migration assumes, said out loud. ----------
            migrationBuilder.Sql(@"
IF OBJECT_ID('MasterData.Villages', 'U') IS NULL
    THROW 50220, 'MasterData.Villages is missing, so no council can be derived.', 1;

IF OBJECT_ID('MasterData.Members', 'U') IS NULL
    THROW 50221, 'MasterData.Members is missing, so no initiate can be given a council.', 1;

IF COL_LENGTH('MasterData.Members', 'TraditionalCouncilId') IS NULL
    THROW 50222, 'Members.TraditionalCouncilId is missing. Apply CouncilScopedPlacesAndResidents first - an initiate''s council is copied from the resident''s.', 1;

IF COL_LENGTH('Events.CulturalEvents', 'TraditionalCouncilId') IS NOT NULL
    THROW 50223, 'CulturalEvents.TraditionalCouncilId already exists. This migration has already been applied, or the column means something else.', 1;

IF COL_LENGTH('Tribal.InitiationSchool', 'TraditionalCouncilId') IS NOT NULL
    THROW 50224, 'InitiationSchool.TraditionalCouncilId already exists.', 1;

IF COL_LENGTH('Tribal.CircumcisionInitiate', 'TraditionalCouncilId') IS NOT NULL
    THROW 50225, 'CircumcisionInitiate.TraditionalCouncilId already exists.', 1;

-- An event with no village has no council to derive, and making the column NOT NULL would
-- point it at an empty identifier instead. Refused with the count, rather than discovered as
-- a foreign key violation three statements later.
DECLARE @VillagelessEvents int =
    (SELECT COUNT(*) FROM Events.CulturalEvents WHERE VillageId IS NULL);

IF @VillagelessEvents > 0
BEGIN
    DECLARE @villageless NVARCHAR(400) = CONCAT(
        'Refusing to require a village on CulturalEvents: ', @VillagelessEvents,
        ' event(s) name none, and an event with no village would belong to no council and be ',
        'invisible to every confined user. Give each one a village first.');
    THROW 50226, @villageless, 1;
END

-- The same failure by another route: a row naming a village or a resident that is not there.
DECLARE @OrphanEvents int =
    (SELECT COUNT(*) FROM Events.CulturalEvents e
      WHERE e.VillageId IS NOT NULL
        AND NOT EXISTS (SELECT 1 FROM MasterData.Villages v WHERE v.Id = e.VillageId));

IF @OrphanEvents > 0
    THROW 50227, 'Some cultural events name a village that does not exist. Fix the village references first.', 1;

DECLARE @OrphanSchools int =
    (SELECT COUNT(*) FROM Tribal.InitiationSchool s
      WHERE NOT EXISTS (SELECT 1 FROM MasterData.Villages v WHERE v.Id = s.VillageId));

IF @OrphanSchools > 0
    THROW 50228, 'Some initiation schools name a village that does not exist. Fix the village references first.', 1;

DECLARE @OrphanInitiates int =
    (SELECT COUNT(*) FROM Tribal.CircumcisionInitiate i
      WHERE NOT EXISTS (SELECT 1 FROM MasterData.Members m WHERE m.Id = i.CommunityMemberId));

IF @OrphanInitiates > 0
    THROW 50229, 'Some initiates name a resident who does not exist, so no council can be derived for them. Fix the resident references first.', 1;
");

            // --- The foreign keys come off while the columns are reshaped ------------------
            migrationBuilder.DropForeignKey(
                name: "FK_CircumcisionInitiate_InitiationSchool_InitiationSchoolId",
                schema: "Tribal",
                table: "CircumcisionInitiate");

            migrationBuilder.DropForeignKey(
                name: "FK_CircumcisionInitiate_Members_CommunityMemberId",
                schema: "Tribal",
                table: "CircumcisionInitiate");

            migrationBuilder.DropForeignKey(
                name: "FK_CulturalEvents_Villages_VillageId",
                schema: "Events",
                table: "CulturalEvents");

            migrationBuilder.DropForeignKey(
                name: "FK_CulturalEvents_Ward_WardId",
                schema: "Events",
                table: "CulturalEvents");

            migrationBuilder.DropForeignKey(
                name: "FK_InitiationSchool_Villages_VillageId",
                schema: "Tribal",
                table: "InitiationSchool");

            migrationBuilder.RenameIndex(
                name: "IX_InitiationSchool_VillageId",
                schema: "Tribal",
                table: "InitiationSchool",
                newName: "IX_InitiationSchool_Village");

            migrationBuilder.RenameIndex(
                name: "IX_CulturalEvents_VillageId",
                schema: "Events",
                table: "CulturalEvents",
                newName: "IX_CulturalEvent_Village");

            // An event is held somewhere. See CulturalEvent.VillageId for why that is a
            // statement about events rather than a convenience for the query filter.
            migrationBuilder.AlterColumn<Guid>(
                name: "VillageId",
                schema: "Events",
                table: "CulturalEvents",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TraditionalCouncilId",
                schema: "Events",
                table: "CulturalEvents",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TraditionalCouncilId",
                schema: "Tribal",
                table: "InitiationSchool",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TraditionalCouncilId",
                schema: "Tribal",
                table: "CircumcisionInitiate",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            // --- The backfill, from the row each one's council actually follows ------------
            migrationBuilder.Sql(@"
UPDATE e
   SET e.TraditionalCouncilId = v.TraditionalCouncilId
  FROM Events.CulturalEvents e
  JOIN MasterData.Villages v ON v.Id = e.VillageId;

UPDATE s
   SET s.TraditionalCouncilId = v.TraditionalCouncilId
  FROM Tribal.InitiationSchool s
  JOIN MasterData.Villages v ON v.Id = s.VillageId;

UPDATE i
   SET i.TraditionalCouncilId = m.TraditionalCouncilId
  FROM Tribal.CircumcisionInitiate i
  JOIN MasterData.Members m ON m.Id = i.CommunityMemberId;
");

            migrationBuilder.CreateIndex(
                name: "IX_CulturalEvent_Council",
                schema: "Events",
                table: "CulturalEvents",
                columns: new[] { "TenantId", "TraditionalCouncilId" });

            migrationBuilder.CreateIndex(
                name: "IX_InitiationSchool_Council",
                schema: "Tribal",
                table: "InitiationSchool",
                columns: new[] { "TenantId", "TraditionalCouncilId" });

            migrationBuilder.CreateIndex(
                name: "IX_CircumcisionInitiate_Council",
                schema: "Tribal",
                table: "CircumcisionInitiate",
                columns: new[] { "TenantId", "TraditionalCouncilId" });

            // --- Verification. Nothing left empty, and nothing disagreeing with its source --
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM Events.CulturalEvents
            WHERE TraditionalCouncilId = '00000000-0000-0000-0000-000000000000')
    THROW 50230, 'Cultural events were left on an empty council. They would be invisible to every confined user.', 1;

IF EXISTS (SELECT 1 FROM Tribal.InitiationSchool
            WHERE TraditionalCouncilId = '00000000-0000-0000-0000-000000000000')
    THROW 50231, 'Initiation schools were left on an empty council.', 1;

IF EXISTS (SELECT 1 FROM Tribal.CircumcisionInitiate
            WHERE TraditionalCouncilId = '00000000-0000-0000-0000-000000000000')
    THROW 50232, 'Initiates were left on an empty council.', 1;

IF EXISTS (SELECT 1 FROM Events.CulturalEvents e
            JOIN MasterData.Villages v ON v.Id = e.VillageId
           WHERE e.TraditionalCouncilId <> v.TraditionalCouncilId)
    THROW 50233, 'A cultural event disagrees with its village about which council it belongs to.', 1;

IF EXISTS (SELECT 1 FROM Tribal.InitiationSchool s
            JOIN MasterData.Villages v ON v.Id = s.VillageId
           WHERE s.TraditionalCouncilId <> v.TraditionalCouncilId)
    THROW 50234, 'An initiation school disagrees with its village about which council it operates under.', 1;

IF EXISTS (SELECT 1 FROM Tribal.CircumcisionInitiate i
            JOIN MasterData.Members m ON m.Id = i.CommunityMemberId
           WHERE i.TraditionalCouncilId <> m.TraditionalCouncilId)
    THROW 50235, 'An initiate disagrees with the resident he is registered against about which council he belongs to.', 1;
");

            // --- And back on, Restrict throughout -----------------------------------------
            //
            // CommunityMemberId was Cascade, which came out of the box rather than from a
            // decision: deleting a resident would have taken the record of his initiation with
            // him, a recorded fatality included.
            migrationBuilder.AddForeignKey(
                name: "FK_CircumcisionInitiate_InitiationSchool_InitiationSchoolId",
                schema: "Tribal",
                table: "CircumcisionInitiate",
                column: "InitiationSchoolId",
                principalSchema: "Tribal",
                principalTable: "InitiationSchool",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CircumcisionInitiate_Members_CommunityMemberId",
                schema: "Tribal",
                table: "CircumcisionInitiate",
                column: "CommunityMemberId",
                principalSchema: "MasterData",
                principalTable: "Members",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CulturalEvents_Villages_VillageId",
                schema: "Events",
                table: "CulturalEvents",
                column: "VillageId",
                principalSchema: "MasterData",
                principalTable: "Villages",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CulturalEvents_Ward_WardId",
                schema: "Events",
                table: "CulturalEvents",
                column: "WardId",
                principalSchema: "Location",
                principalTable: "Ward",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_InitiationSchool_Villages_VillageId",
                schema: "Tribal",
                table: "InitiationSchool",
                column: "VillageId",
                principalSchema: "MasterData",
                principalTable: "Villages",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CircumcisionInitiate_InitiationSchool_InitiationSchoolId",
                schema: "Tribal",
                table: "CircumcisionInitiate");

            migrationBuilder.DropForeignKey(
                name: "FK_CircumcisionInitiate_Members_CommunityMemberId",
                schema: "Tribal",
                table: "CircumcisionInitiate");

            migrationBuilder.DropForeignKey(
                name: "FK_CulturalEvents_Villages_VillageId",
                schema: "Events",
                table: "CulturalEvents");

            migrationBuilder.DropForeignKey(
                name: "FK_CulturalEvents_Ward_WardId",
                schema: "Events",
                table: "CulturalEvents");

            migrationBuilder.DropForeignKey(
                name: "FK_InitiationSchool_Villages_VillageId",
                schema: "Tribal",
                table: "InitiationSchool");

            migrationBuilder.DropIndex(
                name: "IX_CulturalEvent_Council",
                schema: "Events",
                table: "CulturalEvents");

            migrationBuilder.DropIndex(
                name: "IX_InitiationSchool_Council",
                schema: "Tribal",
                table: "InitiationSchool");

            migrationBuilder.DropIndex(
                name: "IX_CircumcisionInitiate_Council",
                schema: "Tribal",
                table: "CircumcisionInitiate");

            migrationBuilder.DropColumn(
                name: "TraditionalCouncilId",
                schema: "Events",
                table: "CulturalEvents");

            migrationBuilder.DropColumn(
                name: "TraditionalCouncilId",
                schema: "Tribal",
                table: "InitiationSchool");

            migrationBuilder.DropColumn(
                name: "TraditionalCouncilId",
                schema: "Tribal",
                table: "CircumcisionInitiate");

            migrationBuilder.RenameIndex(
                name: "IX_InitiationSchool_Village",
                schema: "Tribal",
                table: "InitiationSchool",
                newName: "IX_InitiationSchool_VillageId");

            migrationBuilder.RenameIndex(
                name: "IX_CulturalEvent_Village",
                schema: "Events",
                table: "CulturalEvents",
                newName: "IX_CulturalEvents_VillageId");

            migrationBuilder.AlterColumn<Guid>(
                name: "VillageId",
                schema: "Events",
                table: "CulturalEvents",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddForeignKey(
                name: "FK_CircumcisionInitiate_InitiationSchool_InitiationSchoolId",
                schema: "Tribal",
                table: "CircumcisionInitiate",
                column: "InitiationSchoolId",
                principalSchema: "Tribal",
                principalTable: "InitiationSchool",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CircumcisionInitiate_Members_CommunityMemberId",
                schema: "Tribal",
                table: "CircumcisionInitiate",
                column: "CommunityMemberId",
                principalSchema: "MasterData",
                principalTable: "Members",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CulturalEvents_Villages_VillageId",
                schema: "Events",
                table: "CulturalEvents",
                column: "VillageId",
                principalSchema: "MasterData",
                principalTable: "Villages",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CulturalEvents_Ward_WardId",
                schema: "Events",
                table: "CulturalEvents",
                column: "WardId",
                principalSchema: "Location",
                principalTable: "Ward",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_InitiationSchool_Villages_VillageId",
                schema: "Tribal",
                table: "InitiationSchool",
                column: "VillageId",
                principalSchema: "MasterData",
                principalTable: "Villages",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
