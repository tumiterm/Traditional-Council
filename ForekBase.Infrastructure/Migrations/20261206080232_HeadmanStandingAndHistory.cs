using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class HeadmanStandingAndHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ----------------------------------------------------------------------------
            // Guard. IX_Headsman_TenantId_IDNumber_Active is a NEW rule - one identification
            // number per serving headman per tenant - so existing data may already break it.
            // The index is filtered on IsActive, and the backfill below clears IsActive for
            // anyone whose standing has ended, so the check must run against the data as it
            // will be AFTER the backfill, not as it is now. Refusing here, by name, beats a
            // bare index-violation error from the index creation at the end.
            // ----------------------------------------------------------------------------
            migrationBuilder.Sql(@"
IF EXISTS (
    SELECT 1
    FROM (
        SELECT [TenantId], [IDNumber], COUNT(*) AS [Held]
        FROM [MasterData].[Headsman]
        WHERE [IDNumber] IS NOT NULL
          AND [AppointmentStatus] NOT IN (2, 3, 4, 5, 9)   -- serving once backfilled
        GROUP BY [TenantId], [IDNumber]
        HAVING COUNT(*) > 1
    ) AS [Clash]
)
BEGIN
    DECLARE @clashes nvarchar(max);

    SELECT @clashes = STRING_AGG(CONCAT('ID ', [IDNumber], ' x', [Held]), '; ')
    FROM (
        SELECT [IDNumber], COUNT(*) AS [Held]
        FROM [MasterData].[Headsman]
        WHERE [IDNumber] IS NOT NULL
          AND [AppointmentStatus] NOT IN (2, 3, 4, 5, 9)
        GROUP BY [TenantId], [IDNumber]
        HAVING COUNT(*) > 1
    ) AS [Clash];

    DECLARE @msg nvarchar(2048) = CONCAT(
        'Migration refused: more than one serving headman shares an identification number (',
        @clashes,
        '). Record the earlier tenure as ended before applying this migration.');

    THROW 50080, @msg, 1;
END;
");

            // ----------------------------------------------------------------------------
            // Guard. A headman whose standing has ended but who is still flagged active is
            // exactly the drift this migration repairs, and the repair is safe. But a headman
            // flagged INACTIVE whose standing says they are serving is the reverse, and it is
            // not safe to guess at: clearing IsActive would be wrong and setting it would put
            // someone back in office. Refuse and let a person decide.
            // ----------------------------------------------------------------------------
            migrationBuilder.Sql(@"
IF EXISTS (
    SELECT 1 FROM [MasterData].[Headsman]
    WHERE [IsActive] = 0 AND [AppointmentStatus] NOT IN (2, 3, 4, 5, 9)
)
BEGIN
    DECLARE @reverse int = (
        SELECT COUNT(*) FROM [MasterData].[Headsman]
        WHERE [IsActive] = 0 AND [AppointmentStatus] NOT IN (2, 3, 4, 5, 9));

    DECLARE @rmsg nvarchar(1024) = CONCAT(
        'Migration refused: ', @reverse,
        ' headman record(s) are inactive but carry a standing that says they are serving. ',
        'This migration will not guess which column is right. Correct the standing, or ',
        'record the tenure as ended, then apply it again.');

    THROW 50081, @rmsg, 1;
END;
");

            migrationBuilder.CreateTable(
                name: "HeadsmanChange",
                schema: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HeadsmanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChangeType = table.Column<int>(type: "int", nullable: false),
                    PreviousValue = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    NewValue = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    Authority = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EffectiveOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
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
                    table.PrimaryKey("PK_HeadsmanChange", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HeadsmanChange_Headsman_HeadsmanId",
                        column: x => x.HeadsmanId,
                        principalSchema: "MasterData",
                        principalTable: "Headsman",
                        principalColumn: "Id");
                });

            // ----------------------------------------------------------------------------
            // Backfill. Three things, in order, all of which the module should have been
            // doing since the headman record was first written.
            //
            // 1. IsActive follows the standing. `tms_local` held two retired headmen still
            //    flagged active, both still holding live jurisdictions between them.
            // 2. Every headman gets an Appointment row, so the register has a first line for
            //    every tenure rather than starting blank.
            // 3. Every headman whose standing has ended gets a Status row. The reason says
            //    plainly that the cause was never captured, because it was not - inventing a
            //    resignation nobody recorded would be worse than admitting the gap.
            // 4. Jurisdictions held by a departed headman are released, each with its own
            //    row, because a retired headman does not still administer a village.
            // ----------------------------------------------------------------------------
            migrationBuilder.Sql(@"
DECLARE @actor nvarchar(100) = 'Migration (Headman Standing and History)';
DECLARE @now datetime2 = SYSUTCDATETIME();

/* NOTE ON ORDER. The IsActive update comes LAST, not first, and that is deliberate.
   ModifiedOn is the only evidence this database holds of when a tenure ended - a poor
   proxy, but the only one - and setting it to the migration's own timestamp first would
   overwrite it before the history rows below could read it. Verification caught exactly
   that: a tenure last touched in October was recorded as having ended today. The history
   is written from the data as it stands, and only then is the data corrected. */

/* 1. One Appointment row per headman. The standing is rendered by name, not as an ordinal,
   because the history is read by people. */
INSERT INTO [MasterData].[HeadsmanChange]
    ([Id], [HeadsmanId], [ChangeType], [PreviousValue], [NewValue], [Reason], [Authority],
     [EffectiveOn], [Name], [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn], [IsActive],
     [Version], [TenantId])
SELECT NEWID(), h.[Id], 1, NULL,
       CASE h.[AppointmentStatus]
            WHEN 0 THEN 'Active'      WHEN 1 THEN 'Suspended'
            WHEN 2 THEN 'Retired'     WHEN 3 THEN 'Deceased'
            WHEN 4 THEN 'Dismissed'   WHEN 5 THEN 'Resigned'
            WHEN 6 THEN 'Awaiting Approval' WHEN 7 THEN 'Acting'
            WHEN 8 THEN 'Disputed'    WHEN 9 THEN 'Term Expired'
            WHEN 10 THEN 'Pending Recognition'
            ELSE CONCAT('Status ', h.[AppointmentStatus])
       END,
       'Recorded before headman history was kept. The appointment is taken from the record itself.',
       NULL,
       CAST(h.[AppointedDate] AS date),
       'Appointment', @actor, @now, @actor, @now, 1, '1.0.0', h.[TenantId]
FROM [MasterData].[Headsman] h;

/* 2. One Status row per headman whose tenure has ended. */
INSERT INTO [MasterData].[HeadsmanChange]
    ([Id], [HeadsmanId], [ChangeType], [PreviousValue], [NewValue], [Reason], [Authority],
     [EffectiveOn], [Name], [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn], [IsActive],
     [Version], [TenantId])
SELECT NEWID(), h.[Id], 0, 'Active',
       CASE h.[AppointmentStatus]
            WHEN 2 THEN 'Retired'   WHEN 3 THEN 'Deceased'
            WHEN 4 THEN 'Dismissed' WHEN 5 THEN 'Resigned'
            WHEN 9 THEN 'Term Expired'
            ELSE CONCAT('Status ', h.[AppointmentStatus])
       END,
       'Recorded as no longer serving before headman history was kept. The reason was not captured and cannot be recovered.',
       NULL,
       CAST(h.[ModifiedOn] AS date),
       'Tenure ended', @actor, @now, @actor, @now, 1, '1.0.0', h.[TenantId]
FROM [MasterData].[Headsman] h
WHERE h.[AppointmentStatus] IN (2, 3, 4, 5, 9);

/* 3. Release jurisdictions a departed headman still holds, recording each. */
INSERT INTO [MasterData].[HeadsmanChange]
    ([Id], [HeadsmanId], [ChangeType], [PreviousValue], [NewValue], [Reason], [Authority],
     [EffectiveOn], [Name], [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn], [IsActive],
     [Version], [TenantId])
SELECT NEWID(), j.[HeadsmanId], 2, j.[Name], NULL,
       'Released because the tenure had already ended. Held open until headman history was introduced.',
       NULL,
       CAST(h.[ModifiedOn] AS date),
       'Jurisdiction released', @actor, @now, @actor, @now, 1, '1.0.0', h.[TenantId]
FROM [MasterData].[HeadmanJurisdiction] j
JOIN [MasterData].[Headsman] h ON h.[Id] = j.[HeadsmanId]
WHERE j.[IsActive] = 1
  AND h.[AppointmentStatus] IN (2, 3, 4, 5, 9);

UPDATE j
SET j.[IsActive] = 0,
    j.[ModifiedBy] = @actor,
    j.[ModifiedOn] = @now
FROM [MasterData].[HeadmanJurisdiction] j
JOIN [MasterData].[Headsman] h ON h.[Id] = j.[HeadsmanId]
WHERE j.[IsActive] = 1
  AND h.[AppointmentStatus] IN (2, 3, 4, 5, 9);

/* 4. Last: IsActive follows the standing. See the note on order above - this runs after the
   history rows so that it cannot overwrite the dates they are built from. */
UPDATE [MasterData].[Headsman]
SET [IsActive] = 0,
    [ModifiedBy] = @actor,
    [ModifiedOn] = @now
WHERE [IsActive] = 1
  AND [AppointmentStatus] IN (2, 3, 4, 5, 9);
");

            migrationBuilder.CreateIndex(
                name: "IX_Headsman_TenantId_IDNumber_Active",
                schema: "MasterData",
                table: "Headsman",
                columns: new[] { "TenantId", "IDNumber" },
                unique: true,
                filter: "[IsActive] = 1 AND [IDNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_HeadsmanChange_HeadsmanId_EffectiveOn",
                schema: "MasterData",
                table: "HeadsmanChange",
                columns: new[] { "HeadsmanId", "EffectiveOn" });

            migrationBuilder.CreateIndex(
                name: "IX_HeadsmanChange_TenantId",
                schema: "MasterData",
                table: "HeadsmanChange",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Going back drops HeadsmanChange, and with it every record of how a tenure
            // ended. Once a real change has been recorded that is not reversible, so the
            // down migration refuses rather than discarding it quietly. The rows this
            // migration wrote itself do not count - they carry its own actor.
            migrationBuilder.Sql(@"
IF EXISTS (
    SELECT 1 FROM [MasterData].[HeadsmanChange]
    WHERE [CreatedBy] <> 'Migration (Headman Standing and History)'
)
BEGIN
    DECLARE @kept int = (
        SELECT COUNT(*) FROM [MasterData].[HeadsmanChange]
        WHERE [CreatedBy] <> 'Migration (Headman Standing and History)');

    DECLARE @dmsg nvarchar(1024) = CONCAT(
        'Down migration refused: ', @kept,
        ' recorded headman change(s) would be destroyed. Export them first if they are ',
        'genuinely no longer wanted, then remove this guard deliberately.');

    THROW 50082, @dmsg, 1;
END;
");

            migrationBuilder.DropTable(
                name: "HeadsmanChange",
                schema: "MasterData");

            migrationBuilder.DropIndex(
                name: "IX_Headsman_TenantId_IDNumber_Active",
                schema: "MasterData",
                table: "Headsman");
        }
    }
}
