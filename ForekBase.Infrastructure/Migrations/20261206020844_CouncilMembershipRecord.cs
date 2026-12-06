using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <summary>
    /// Makes a council membership a record of an appointment rather than a row of loose
    /// fields: its own identity, its standing, and a history of how it got there.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Module 03 Phases A and B. Four things here are not plain DDL and are the reason this
    /// migration is hand-written:
    /// </para>
    /// <para>
    /// <b>1. It refuses to truncate.</b> <c>Name</c> and <c>Notes</c> were
    /// <c>nvarchar(max)</c>. If any row holds more than the new limit the migration throws
    /// instead of silently cutting a council's notes in half.
    /// </para>
    /// <para>
    /// <b>2. It refuses to run against data the new rules forbid.</b> Nothing has ever
    /// stopped two chairpersons on one council, or the same resident being recorded twice, so
    /// existing rows may break the uniqueness the indexes are about to impose. Creating the
    /// index first would fail with an opaque duplicate-key error naming nothing; this reports
    /// what clashes and leaves the database as it was.
    /// </para>
    /// <para>
    /// <b>3. It backfills honestly.</b> A row that was already <c>IsActive = 0</c> was taken
    /// off the register by the old edit path, which recorded no reason - there was nowhere to
    /// put one. Those become <c>Dismissed</c>, which is the specification's "Removed", and
    /// each gets a history entry saying in as many words that the reason was not captured.
    /// Guessing at a resignation or a retirement would put a fact in the register that nobody
    /// ever recorded.
    /// </para>
    /// <para>
    /// <b>4. Its Down refuses to discard history.</b> Reversing this drops
    /// <c>CouncilMembershipChange</c>, and requirement 72 forbids losing historical
    /// membership records. If any exist the rollback throws rather than taking them with it.
    /// </para>
    /// </remarks>
    public partial class CouncilMembershipRecord : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ---------------------------------------------------------------- guards -----
            // Everything below runs before a single column changes, so a database that would
            // lose data or break a new rule is left exactly as it was.

            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM [MasterData].[CouncilMembers] WHERE LEN([Name]) > 200)
BEGIN
    THROW 50070, 'Migration stopped: a council member name is longer than 200 characters and would be truncated. Shorten it, then migrate again.', 1;
END;

IF EXISTS (SELECT 1 FROM [MasterData].[CouncilMembers] WHERE LEN([Notes]) > 1000)
BEGIN
    THROW 50071, 'Migration stopped: council member notes are longer than 1000 characters and would be truncated. Shorten them, then migrate again.', 1;
END;");

            // Requirement 20's rule, applied to data that has never been held to it. The
            // position ordinals are the single-occupant ones: Chairperson, Deputy
            // Chairperson, Secretary, Treasurer and Deputy Secretary.
            migrationBuilder.Sql(@"
IF EXISTS (
    SELECT 1
    FROM [MasterData].[CouncilMembers]
    WHERE [IsActive] = 1 AND [Position] IN (1, 2, 3, 4, 6)
    GROUP BY [TenantId], [TraditionalCouncilId], [Position]
    HAVING COUNT(*) > 1)
BEGIN
    -- Grouped first and aggregated afterwards: STRING_AGG cannot wrap a COUNT.
    DECLARE @clashes nvarchar(max) = (
        SELECT STRING_AGG(g.[Detail], '; ')
        FROM (
            SELECT CONCAT('council ', CONVERT(nvarchar(36), [TraditionalCouncilId]),
                          ' position ', [Position], ' x', COUNT(*)) AS [Detail]
            FROM [MasterData].[CouncilMembers]
            WHERE [IsActive] = 1 AND [Position] IN (1, 2, 3, 4, 6)
            GROUP BY [TenantId], [TraditionalCouncilId], [Position]
            HAVING COUNT(*) > 1) g);

    DECLARE @positionMessage nvarchar(2048) = CONCAT(
        'Migration stopped: a council position that only one member may hold is held by several. Resolve these first: ', @clashes);

    THROW 50072, @positionMessage, 1;
END;");

            // Requirement 21's rule, likewise.
            migrationBuilder.Sql(@"
IF EXISTS (
    SELECT 1
    FROM [MasterData].[CouncilMembers]
    WHERE [IsActive] = 1 AND [CommunityMemberId] IS NOT NULL
    GROUP BY [TenantId], [TraditionalCouncilId], [CommunityMemberId]
    HAVING COUNT(*) > 1)
BEGIN
    DECLARE @duplicates nvarchar(max) = (
        SELECT STRING_AGG(g.[Detail], '; ')
        FROM (
            SELECT CONCAT('council ', CONVERT(nvarchar(36), [TraditionalCouncilId]),
                          ' member ', CONVERT(nvarchar(36), [CommunityMemberId]),
                          ' x', COUNT(*)) AS [Detail]
            FROM [MasterData].[CouncilMembers]
            WHERE [IsActive] = 1 AND [CommunityMemberId] IS NOT NULL
            GROUP BY [TenantId], [TraditionalCouncilId], [CommunityMemberId]
            HAVING COUNT(*) > 1) g);

    DECLARE @duplicateMessage nvarchar(2048) = CONCAT(
        'Migration stopped: the same community member holds more than one current membership of a council. Resolve these first: ', @duplicates);

    THROW 50073, @duplicateMessage, 1;
END;");

            // ------------------------------------------------------------------ ddl -----

            migrationBuilder.DropIndex(
                name: "IX_CouncilMembers_TraditionalCouncilId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AppointingAuthority",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AppointmentReference",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FullName",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IDNumber",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LastName",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MembershipReference",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MembershipStatus",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "CouncilMembershipChange",
                schema: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TraditionalCouncilMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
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
                    table.PrimaryKey("PK_CouncilMembershipChange", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CouncilMembershipChange_CouncilMembers_TraditionalCouncilMemberId",
                        column: x => x.TraditionalCouncilMemberId,
                        principalSchema: "MasterData",
                        principalTable: "CouncilMembers",
                        principalColumn: "Id");
                });

            // -------------------------------------------------------------- backfill -----

            // The standing follows the flag that has been carrying it. A row already off the
            // register becomes Dismissed - the specification's "Removed" - because that is
            // the one thing that is certainly true of it: somebody took it off. Why is
            // recorded as unknown a few statements below rather than guessed at here.
            migrationBuilder.Sql(@"
UPDATE [MasterData].[CouncilMembers]
SET [MembershipStatus] = CASE WHEN [IsActive] = 1 THEN 0 ELSE 4 END;");

            // Every membership needs its own reference: it is one of the three keys
            // requirement 62 searches on, and what a letter or a membership card quotes.
            // Numbered per tenant in the order the memberships were recorded.
            migrationBuilder.Sql(@"
WITH numbered AS (
    SELECT
        [Id],
        CONCAT('TCM-', FORMAT(ROW_NUMBER() OVER (PARTITION BY [TenantId] ORDER BY [CreatedOn], [Id]), '00000')) AS [Reference]
    FROM [MasterData].[CouncilMembers]
    WHERE [MembershipReference] IS NULL
)
UPDATE m
SET m.[MembershipReference] = n.[Reference]
FROM [MasterData].[CouncilMembers] m
INNER JOIN numbered n ON n.[Id] = m.[Id];");

            // Name is the resolved display name now. Where a membership is linked to a
            // resident and the name was left blank, it can be resolved from the resident;
            // where it was typed in, it is kept as it stands.
            migrationBuilder.Sql(@"
UPDATE m
SET m.[Name] = LEFT(LTRIM(RTRIM(CONCAT(c.[FullName], ' ', c.[LastName]))), 200)
FROM [MasterData].[CouncilMembers] m
INNER JOIN [MasterData].[Members] c ON c.[Id] = m.[CommunityMemberId]
WHERE (m.[Name] IS NULL OR LTRIM(RTRIM(m.[Name])) = '')
  AND LTRIM(RTRIM(CONCAT(c.[FullName], ' ', c.[LastName]))) <> '';");

            // Requirement 65 asks for the complete appointment history, and these memberships
            // predate there being anywhere to keep one. Each gets the one entry that can be
            // written truthfully: that it was recorded, and when.
            migrationBuilder.Sql(@"
INSERT INTO [MasterData].[CouncilMembershipChange]
    ([Id], [TraditionalCouncilMemberId], [ChangeType], [PreviousValue], [NewValue], [Reason],
     [Authority], [EffectiveOn], [Name], [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn],
     [IsActive], [Version], [TenantId])
SELECT
    NEWID(),
    m.[Id],
    3,
    NULL,
    CASE m.[Position]
        WHEN 0 THEN 'Ordinary Council Member'
        WHEN 1 THEN 'Chairperson'
        WHEN 2 THEN 'Deputy Chairperson'
        WHEN 3 THEN 'Secretary'
        WHEN 4 THEN 'Treasurer'
        WHEN 5 THEN 'Elder'
        WHEN 6 THEN 'Deputy Secretary'
        ELSE CONCAT('Position ', m.[Position])
    END,
    'Recorded before council membership history was kept; the appointing authority and reference were not captured.',
    NULL,
    CAST(m.[AppointmentDate] AS date),
    'Appointment recorded',
    'Migration (Council Members Phase A/B)',
    SYSUTCDATETIME(),
    'Migration (Council Members Phase A/B)',
    SYSUTCDATETIME(),
    1,
    '1.0.0',
    m.[TenantId]
FROM [MasterData].[CouncilMembers] m;");

            // And for the ones already off the register, the fact that they left and that
            // nobody wrote down why. Said plainly, so that a council reading the history
            // knows the gap is in the old system rather than in their own records.
            migrationBuilder.Sql(@"
INSERT INTO [MasterData].[CouncilMembershipChange]
    ([Id], [TraditionalCouncilMemberId], [ChangeType], [PreviousValue], [NewValue], [Reason],
     [Authority], [EffectiveOn], [Name], [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn],
     [IsActive], [Version], [TenantId])
SELECT
    NEWID(),
    m.[Id],
    0,
    'Active',
    'Dismissed',
    'Recorded as no longer a member before membership statuses existed. The reason was not captured and cannot be recovered.',
    NULL,
    CAST(m.[ModifiedOn] AS date),
    'Active to Dismissed',
    'Migration (Council Members Phase A/B)',
    SYSUTCDATETIME(),
    'Migration (Council Members Phase A/B)',
    SYSUTCDATETIME(),
    1,
    '1.0.0',
    m.[TenantId]
FROM [MasterData].[CouncilMembers] m
WHERE m.[IsActive] = 0;");

            // --------------------------------------------------------------- indexes -----

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembers_Council_IDNumber_Active",
                schema: "MasterData",
                table: "CouncilMembers",
                columns: new[] { "TenantId", "TraditionalCouncilId", "IDNumber" },
                unique: true,
                filter: "[IsActive] = 1 AND [IDNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembers_Council_Position_Occupied",
                schema: "MasterData",
                table: "CouncilMembers",
                columns: new[] { "TenantId", "TraditionalCouncilId", "Position" },
                unique: true,
                filter: "[IsActive] = 1 AND [Position] IN (1, 2, 3, 4, 6)");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembers_Council_Resident_Active",
                schema: "MasterData",
                table: "CouncilMembers",
                columns: new[] { "TenantId", "TraditionalCouncilId", "CommunityMemberId" },
                unique: true,
                filter: "[IsActive] = 1 AND [CommunityMemberId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembers_TenantId_MembershipReference",
                schema: "MasterData",
                table: "CouncilMembers",
                columns: new[] { "TenantId", "MembershipReference" },
                unique: true,
                filter: "[MembershipReference] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembers_TraditionalCouncilId_MembershipStatus",
                schema: "MasterData",
                table: "CouncilMembers",
                columns: new[] { "TraditionalCouncilId", "MembershipStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembershipChange_TenantId",
                schema: "MasterData",
                table: "CouncilMembershipChange",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembershipChange_TraditionalCouncilMemberId_EffectiveOn",
                schema: "MasterData",
                table: "CouncilMembershipChange",
                columns: new[] { "TraditionalCouncilMemberId", "EffectiveOn" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Requirement 72: historical membership records are not to be lost. Rolling this
            // back drops the table that holds them, so it refuses while any are there. The
            // migration this one replaced wrote a row for every existing membership, so a
            // rollback immediately after applying it will stop here - delete those rows
            // deliberately if that is really what is wanted.
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM [MasterData].[CouncilMembershipChange])
BEGIN
    THROW 50074, 'Rollback stopped: council membership history exists and would be destroyed. Export or delete [MasterData].[CouncilMembershipChange] deliberately before reversing this migration.', 1;
END;");

            migrationBuilder.DropTable(
                name: "CouncilMembershipChange",
                schema: "MasterData");

            migrationBuilder.DropIndex(
                name: "IX_CouncilMembers_Council_IDNumber_Active",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropIndex(
                name: "IX_CouncilMembers_Council_Position_Occupied",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropIndex(
                name: "IX_CouncilMembers_Council_Resident_Active",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropIndex(
                name: "IX_CouncilMembers_TenantId_MembershipReference",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropIndex(
                name: "IX_CouncilMembers_TraditionalCouncilId_MembershipStatus",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropColumn(
                name: "AppointingAuthority",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropColumn(
                name: "AppointmentReference",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropColumn(
                name: "FullName",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropColumn(
                name: "IDNumber",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropColumn(
                name: "LastName",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropColumn(
                name: "MembershipReference",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropColumn(
                name: "MembershipStatus",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembers_TraditionalCouncilId",
                schema: "MasterData",
                table: "CouncilMembers",
                column: "TraditionalCouncilId");
        }
    }
}
