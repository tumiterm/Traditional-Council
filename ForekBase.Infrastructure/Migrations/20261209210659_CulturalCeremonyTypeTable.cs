using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <summary>
    /// Moves a cultural event's kind of ceremony off an enum and onto a configurable row, and
    /// removes two flags that were stored and read by nothing.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Rewritten by hand. The scaffold dropped <c>CeremonyType</c> first, added
    /// <c>CeremonyTypeId</c> with a <c>Guid.Empty</c> default and <b>no backfill</b>, and then
    /// added a Restrict foreign key - so on a populated database it would either fail at the
    /// foreign key or leave every event pointing at a ceremony that does not exist, having
    /// already thrown away the column that said what each event was. It also dropped
    /// <c>NotifyParticipants</c> and <c>RequiresAttendanceTracking</c> with nothing recorded
    /// about what had been in them.
    /// </para>
    /// <para>
    /// What runs instead: preconditions, the table, the standard list seeded per tenant, a
    /// nullable column, the backfill by ordinal, two verifications, the column made NOT NULL,
    /// and only then the old columns dropped and the foreign key added. The two flags are
    /// counted before they go, so the migration's own output says how many rows had them set -
    /// which is the only record anybody will have afterwards.
    /// </para>
    /// <para>
    /// The ordinals in the seed below are <c>eCulturalCeremonyType</c>'s, and they pair with
    /// <c>CulturalCeremonyRules.SeededCeremonies</c>. The two lists have to agree: the names
    /// here are what a database already in use will hold, and the names there are what a new
    /// tenant gets from the startup seeder.
    /// </para>
    /// </remarks>
    public partial class CulturalCeremonyTypeTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ---------------------------------------------------------------- preconditions
            //
            // Each of these is something the rest of this migration assumes. Stated as a
            // refusal rather than left to fail halfway through with the events table already
            // altered.
            migrationBuilder.Sql(@"
IF OBJECT_ID('Events.CulturalEvents', 'U') IS NULL
    THROW 50240, 'Migration refused: Events.CulturalEvents does not exist.', 1;

IF COL_LENGTH('Events.CulturalEvents', 'CeremonyType') IS NULL
    THROW 50241, 'Migration refused: Events.CulturalEvents has no CeremonyType column, so there is nothing to move off.', 1;

IF COL_LENGTH('Events.CulturalEvents', 'TenantId') IS NULL
    THROW 50242, 'Migration refused: Events.CulturalEvents has no TenantId column. Apply the tenant isolation migration first.', 1;

IF COL_LENGTH('Events.CulturalEvents', 'CeremonyTypeId') IS NOT NULL
    THROW 50243, 'Migration refused: Events.CulturalEvents already has a CeremonyTypeId column.', 1;

IF OBJECT_ID('Events.CulturalCeremonyType', 'U') IS NOT NULL
    THROW 50244, 'Migration refused: Events.CulturalCeremonyType already exists.', 1;

-- Every stored ordinal has to have a row to point at. The enum had sixteen members, 0-15;
-- anything outside that range was never a valid ceremony and cannot be mapped, so it is
-- reported rather than quietly turned into 'Other'.
IF EXISTS (SELECT 1 FROM [Events].[CulturalEvents] WHERE [CeremonyType] NOT BETWEEN 0 AND 15)
    THROW 50245, 'Migration refused: an event has a CeremonyType outside the range the enum defined (0-15), so it cannot be mapped to a ceremony.', 1;
");

            // What is about to be lost, said out loud. Neither flag was read anywhere - there
            // is no attendance register in the application and nothing queues a notification -
            // but a clerk did tick them, and the count is the last trace of that.
            migrationBuilder.Sql(@"
DECLARE @notify INT = (SELECT COUNT(*) FROM [Events].[CulturalEvents] WHERE [NotifyParticipants] = 1);
DECLARE @attendance INT = (SELECT COUNT(*) FROM [Events].[CulturalEvents] WHERE [RequiresAttendanceTracking] = 1);

PRINT CONCAT('CulturalCeremonyTypeTable: dropping NotifyParticipants (set on ', @notify,
             ' event(s)) and RequiresAttendanceTracking (set on ', @attendance,
             ' event(s)). Neither was read by any code path.');
");

            // ----------------------------------------------------------------- the new table
            migrationBuilder.CreateTable(
                name: "CulturalCeremonyType",
                schema: "Events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsSystem = table.Column<bool>(type: "bit", nullable: false),
                    LegacyOrdinal = table.Column<int>(type: "int", nullable: true),
                    TraditionalCouncilId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CulturalCeremonyType", x => x.Id);
                });

            // ------------------------------------------------------------------- the seeding
            //
            // The standard list, into every tenant, shared with every council in it - a null
            // TraditionalCouncilId, which the council query filter reads as "everybody's"
            // rather than "nobody's". Tenants created after this runs are seeded at startup
            // from CulturalCeremonyRules instead, which is the same list.
            //
            // The seven rows with a NULL ordinal are the ceremonies the enum never had. They
            // cannot be the target of a backfill, and nothing is wrong with that: no stored
            // event can have been one of them.
            //
            // Tenants are taken from the tenant table and from the events themselves, because
            // a row carrying a tenant that has no tenant record would otherwise be left with
            // no ceremony to point at, and the verification below would refuse the migration.
            migrationBuilder.Sql(@"
DECLARE @now DATETIME2 = SYSUTCDATETIME();

;WITH [Seeded]([Ordinal], [Name], [Sort], [Descr]) AS
(
    SELECT    0, N'Initiation (Ulwaluko / Lebollo)',    10, N'The initiation of young men. The school, the initiates and the outcome of a season are kept in the initiation register, not here.' UNION ALL
    SELECT NULL, N'Umgidi (Welcome Home After Initiation)', 20, N'The feast at which a young man is welcomed home from initiation and received as a man.' UNION ALL
    SELECT NULL, N'Intonjane (Girls'' Initiation)',     30, N'The initiation and seclusion of a young woman.' UNION ALL
    SELECT    3, N'Umhlanga (Reed Dance)',              40, N'The reed dance, at which maidens present reeds to the king or the chief.' UNION ALL
    SELECT    4, N'uMemulo (Coming of Age)',            50, N'The coming of age of a young woman, held when she turns twenty-one.' UNION ALL
    SELECT NULL, N'Imbeleko (Introducing a Newborn)',   60, N'The ceremony at which a newborn child is introduced to the ancestors and given a name.' UNION ALL
    SELECT NULL, N'Lobola Negotiations',                70, N'The negotiation between two families before a marriage.' UNION ALL
    SELECT    1, N'Traditional Wedding',                80, N'A marriage conducted under customary law.' UNION ALL
    SELECT NULL, N'Ukubuyisa (Bringing the Spirit Home)', 90, N'The ceremony at which the spirit of somebody who has died is brought home, held a year or more after the burial.' UNION ALL
    SELECT   14, N'Memorial (Unveiling of a Tombstone)', 100, N'A memorial gathering, commonly the unveiling of a tombstone.' UNION ALL
    SELECT    2, N'Umkhosi Wokweshwama (First Fruits)', 110, N'The first-fruits ceremony, at which the king tastes the new harvest before the nation may.' UNION ALL
    SELECT    7, N'Incwala (First Fruits, Eswatini)',   120, N'The Eswatini first-fruits ceremony. Kept because events already name it; it is the same occasion as Umkhosi Wokweshwama under another nation''s name.' UNION ALL
    SELECT   10, N'Harvest Celebration',                130, N'A celebration held when the harvest is in.' UNION ALL
    SELECT NULL, N'Letsema (Communal Work Party)',      140, N'The communal work party, at which a village works one family''s fields or builds together.' UNION ALL
    SELECT NULL, N'Mokete wa Pula (Rainmaking)',        150, N'The ceremony held to ask for rain.' UNION ALL
    SELECT    5, N'Domba (Python Dance)',               160, N'The python dance that closes the Venda initiation of young women.' UNION ALL
    SELECT    6, N'Xigubu / Xibelani Dance',            170, N'A dance rather than a ceremony in itself, and kept because events already name it. Retire it if your council records the occasion instead.' UNION ALL
    SELECT    9, N'San and Khoi Ceremony',              180, N'A catch-all the enum carried for two peoples'' ceremonies rather than a ceremony. Kept because events already name it; add the particular ceremony your council holds and retire this.' UNION ALL
    SELECT    8, N'Moshoeshoe Day',                     190, N'A commemoration rather than a customary ceremony, and kept because events already name it.' UNION ALL
    SELECT   11, N'Royal Installation',                 200, N'The installation of a chief or a king.' UNION ALL
    SELECT   12, N'Clan Meeting (Imbizo / Pitso)',      210, N'A called gathering of the clan or the community.' UNION ALL
    SELECT   13, N'Conflict Resolution Hearing',        220, N'A hearing held to settle a dispute under customary law.' UNION ALL
    SELECT   15, N'Other',                              999, N'Anything the list does not name. If your council uses this often, add the ceremony itself instead - that is what the list is for.'
),
[Tenants]([TenantId]) AS
(
    SELECT [Id] FROM [Authentication].[Tenant]
    UNION
    SELECT DISTINCT [TenantId] FROM [Events].[CulturalEvents]
)
INSERT INTO [Events].[CulturalCeremonyType]
    ([Id], [Name], [Description], [DisplayOrder], [IsSystem], [LegacyOrdinal],
     [TraditionalCouncilId], [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn],
     [IsActive], [Version], [TenantId])
SELECT
    NEWID(), s.[Name], s.[Descr], s.[Sort], 1, s.[Ordinal],
    NULL, N'Migration', @now, N'Migration', @now, 1, N'1.0.0', t.[TenantId]
FROM [Seeded] s
CROSS JOIN [Tenants] t;
");

            // ------------------------------------------------------------------ the backfill
            //
            // Nullable first, so the backfill has somewhere to write before the column is
            // required. The scaffold's Guid.Empty default is the thing being avoided: it would
            // have left every event pointing at a ceremony that does not exist and called the
            // column populated.
            migrationBuilder.AddColumn<Guid>(
                name: "CeremonyTypeId",
                schema: "Events",
                table: "CulturalEvents",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.Sql(@"
UPDATE e
SET e.[CeremonyTypeId] = c.[Id]
FROM [Events].[CulturalEvents] e
INNER JOIN [Events].[CulturalCeremonyType] c
        ON c.[TenantId] = e.[TenantId]
       AND c.[LegacyOrdinal] = e.[CeremonyType];
");

            // Two verifications, in the same spirit as the preconditions: an event left with
            // no ceremony, and an event pointing at a ceremony belonging to a different
            // tenant. Either would be a silent cross-tenant join, which is the one class of
            // defect this model exists to prevent.
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM [Events].[CulturalEvents] WHERE [CeremonyTypeId] IS NULL)
    THROW 50250, 'Migration refused: an event was left with no ceremony after the backfill. The seeded list and the stored ordinals disagree.', 1;

IF EXISTS (
    SELECT 1
    FROM [Events].[CulturalEvents] e
    INNER JOIN [Events].[CulturalCeremonyType] c ON c.[Id] = e.[CeremonyTypeId]
    WHERE c.[TenantId] <> e.[TenantId])
    THROW 50251, 'Migration refused: an event points at a ceremony belonging to another tenant.', 1;
");

            migrationBuilder.AlterColumn<Guid>(
                name: "CeremonyTypeId",
                schema: "Events",
                table: "CulturalEvents",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            // -------------------------------------------------------- and only now, the drops
            migrationBuilder.DropColumn(
                name: "CeremonyType",
                schema: "Events",
                table: "CulturalEvents");

            migrationBuilder.DropColumn(
                name: "NotifyParticipants",
                schema: "Events",
                table: "CulturalEvents");

            migrationBuilder.DropColumn(
                name: "RequiresAttendanceTracking",
                schema: "Events",
                table: "CulturalEvents");

            // --------------------------------------------------------- indexes and the key
            migrationBuilder.CreateIndex(
                name: "IX_CulturalEvents_CeremonyTypeId",
                schema: "Events",
                table: "CulturalEvents",
                column: "CeremonyTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_CulturalCeremonyType_Council",
                schema: "Events",
                table: "CulturalCeremonyType",
                columns: new[] { "TenantId", "TraditionalCouncilId" });

            migrationBuilder.CreateIndex(
                name: "IX_CulturalCeremonyType_DisplayOrder",
                schema: "Events",
                table: "CulturalCeremonyType",
                column: "DisplayOrder");

            migrationBuilder.CreateIndex(
                name: "IX_CulturalCeremonyType_TenantId",
                schema: "Events",
                table: "CulturalCeremonyType",
                column: "TenantId");

            // Filtered on IsActive so a council can add back a ceremony it once retired. Note
            // that SQL Server treats NULLs as equal for uniqueness, so this also stops two
            // shared ceremonies of one name in a tenant - which is wanted, and is why the
            // seeded names above are distinct.
            migrationBuilder.CreateIndex(
                name: "UX_CulturalCeremonyType_Council_Name",
                schema: "Events",
                table: "CulturalCeremonyType",
                columns: new[] { "TenantId", "TraditionalCouncilId", "Name" },
                unique: true,
                filter: "[IsActive] = 1");

            // Restrict, like the rest of the model. A ceremony an event names cannot be
            // removed, and the service refuses it before the database has to.
            migrationBuilder.AddForeignKey(
                name: "FK_CulturalEvents_CulturalCeremonyType_CeremonyTypeId",
                schema: "Events",
                table: "CulturalEvents",
                column: "CeremonyTypeId",
                principalSchema: "Events",
                principalTable: "CulturalCeremonyType",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        /// <remarks>
        /// Genuinely reversible for the ceremony: the ordinal each event had is read back out
        /// of <c>LegacyOrdinal</c> before the table goes. An event registered under a ceremony
        /// a council added itself has no ordinal to go back to and becomes <c>Other</c> (15),
        /// which is the honest answer - the enum had no member for it, and that is why the
        /// table exists.
        /// <para>
        /// The two flags come back as columns of <c>0</c>. What was in them is gone, and the
        /// <c>Up</c> printed the counts rather than pretending otherwise.
        /// </para>
        /// </remarks>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CeremonyType",
                schema: "Events",
                table: "CulturalEvents",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(@"
UPDATE e
SET e.[CeremonyType] = COALESCE(c.[LegacyOrdinal], 15)
FROM [Events].[CulturalEvents] e
INNER JOIN [Events].[CulturalCeremonyType] c ON c.[Id] = e.[CeremonyTypeId];
");

            migrationBuilder.AddColumn<bool>(
                name: "NotifyParticipants",
                schema: "Events",
                table: "CulturalEvents",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "RequiresAttendanceTracking",
                schema: "Events",
                table: "CulturalEvents",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.DropForeignKey(
                name: "FK_CulturalEvents_CulturalCeremonyType_CeremonyTypeId",
                schema: "Events",
                table: "CulturalEvents");

            migrationBuilder.DropIndex(
                name: "IX_CulturalEvents_CeremonyTypeId",
                schema: "Events",
                table: "CulturalEvents");

            migrationBuilder.DropColumn(
                name: "CeremonyTypeId",
                schema: "Events",
                table: "CulturalEvents");

            migrationBuilder.DropTable(
                name: "CulturalCeremonyType",
                schema: "Events");
        }
    }
}
