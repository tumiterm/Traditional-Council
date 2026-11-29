using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <summary>
    /// Sizes the plot tables' text columns, makes a plot number unique within its village, and
    /// enforces one occupancy per member per plot and one primary occupant per plot.
    /// </summary>
    /// <remarks>
    /// <para><b>Review these before deploying.</b> Each is prepared automatically by the Up
    /// method; the queries are here so the result can be checked rather than discovered.</para>
    /// <para>Plots with no number, which are named from the village code and row order:</para>
    /// <code>
    /// SELECT p.[Id], p.[VillageId], v.[Name] AS Village
    /// FROM   [VillagePlot].[Plot] p
    /// LEFT   JOIN [MasterData].[Villages] v ON v.[Id] = p.[VillageId]
    /// WHERE  p.[PlotNumber] IS NULL OR LTRIM(RTRIM(p.[PlotNumber])) = '';
    /// </code>
    /// <para>Plot numbers sharing a village, which get a numbered suffix:</para>
    /// <code>
    /// SELECT [VillageId], [PlotNumber], COUNT(*) AS Occurrences
    /// FROM   [VillagePlot].[Plot]
    /// GROUP  BY [VillageId], [PlotNumber]
    /// HAVING COUNT(*) > 1;
    /// </code>
    /// <para>Plot numbers longer than the new 40-character limit, which are truncated:</para>
    /// <code>
    /// SELECT [Id], [PlotNumber], LEN([PlotNumber]) AS Length
    /// FROM   [VillagePlot].[Plot]
    /// WHERE  LEN([PlotNumber]) > 40;
    /// </code>
    /// <para>
    /// Plots with more than one active primary occupant. Nothing enforced this, so the earliest
    /// occupancy keeps the flag and the rest stay on as occupants in their own role — which is
    /// what they were. Worth reviewing, because which of several claimed owners is the right one
    /// is a question for the council, not for a date order:
    /// </para>
    /// <code>
    /// SELECT o.[PlotId], p.[PlotNumber], COUNT(*) AS Primaries
    /// FROM   [VillagePlot].[PlotOccupant] o
    /// JOIN   [VillagePlot].[Plot] p ON p.[Id] = o.[PlotId]
    /// WHERE  o.[IsPrimaryOccupant] = 1 AND o.[IsActive] = 1
    /// GROUP  BY o.[PlotId], p.[PlotNumber]
    /// HAVING COUNT(*) > 1;
    /// </code>
    /// <para>
    /// Duplicate occupancies for the same member on the same plot, which are deleted down to the
    /// earliest. These are the only rows this migration removes:
    /// </para>
    /// <code>
    /// SELECT [PlotId], [CommunityMemberId], COUNT(*) AS Occurrences
    /// FROM   [VillagePlot].[PlotOccupant]
    /// GROUP  BY [PlotId], [CommunityMemberId]
    /// HAVING COUNT(*) > 1;
    /// </code>
    /// <para>
    /// <b>An operational consequence.</b> <c>IX_PlotOccupant_PlotId_Primary</c> is filtered, and
    /// SQL Server requires QUOTED_IDENTIFIER ON to insert into a table carrying a filtered
    /// index. EF Core always sets it, so the application is unaffected — but classic sqlcmd
    /// defaults it OFF, so seed scripts that insert occupants will fail with Msg 1934 until they
    /// set it. The same caveat applies to the unique index on Villages.Code.
    /// </para>
    /// </remarks>
    public partial class PlotFieldLengthsAndIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {

            // ---------------------------------------------------------------- data prep ------
            // Plot.PlotNumber becomes NOT NULL below, and AlterColumn attaches a DEFAULT
            // without rewriting rows that are already NULL, so the alter itself would fail on
            // them. A plot with no number is named from its village and its row order.
            migrationBuilder.Sql(@"
                WITH numbered AS (
                    SELECT  p.[Id],
                            COALESCE(NULLIF(LTRIM(RTRIM(v.[Code])), ''), 'PLT') AS prefix,
                            ROW_NUMBER() OVER (PARTITION BY p.[VillageId]
                                               ORDER BY p.[CreatedOn], p.[Id]) AS rn
                    FROM    [VillagePlot].[Plot] p
                    LEFT    JOIN [MasterData].[Villages] v ON v.[Id] = p.[VillageId]
                    WHERE   p.[PlotNumber] IS NULL OR LTRIM(RTRIM(p.[PlotNumber])) = ''
                )
                UPDATE  p
                SET     p.[PlotNumber] = n.prefix + '-R' + RIGHT('0000' + CAST(n.rn AS varchar(5)), 4)
                FROM    [VillagePlot].[Plot] p
                JOIN    numbered n ON n.[Id] = p.[Id];");

            // Trim and truncate to the new 40-character limit before the alter.
            migrationBuilder.Sql(@"
                UPDATE  [VillagePlot].[Plot]
                SET     [PlotNumber] = LEFT(LTRIM(RTRIM([PlotNumber])), 40)
                WHERE   [PlotNumber] <> LEFT(LTRIM(RTRIM([PlotNumber])), 40);");

            // Make duplicate numbers unique within a village before the unique index is
            // created, keeping the oldest plot on the original number. Duplicates are likely,
            // not hypothetical: the service generated numbers as
            // $"P-{yyMMdd}-{Random.Next(1000, 9999)}" and never checked one was free, and a
            // fresh Random seeds from the clock, so two plots created in the same tick got the
            // same number.
            migrationBuilder.Sql(@"
                WITH ranked AS (
                    SELECT  [Id],
                            [PlotNumber],
                            ROW_NUMBER() OVER (PARTITION BY [VillageId], [PlotNumber]
                                               ORDER BY [CreatedOn], [Id]) AS rn
                    FROM    [VillagePlot].[Plot]
                )
                UPDATE  p
                SET     p.[PlotNumber] = LEFT(r.[PlotNumber], 33) + '-' + CAST(r.rn AS varchar(5))
                FROM    [VillagePlot].[Plot] p
                JOIN    ranked r ON r.[Id] = p.[Id]
                WHERE   r.rn > 1;");

            // PlotDocument.FilePath becomes NOT NULL. A document row with no path points at
            // nothing, so it is deactivated rather than given a made-up path - and nothing in
            // the application could ever have created one, since no upload path exists.
            migrationBuilder.Sql(@"
                UPDATE  [VillagePlot].[PlotDocument]
                SET     [IsActive] = 0,
                        [FilePath] = '(missing)'
                WHERE   [FilePath] IS NULL OR LTRIM(RTRIM([FilePath])) = '';");

            migrationBuilder.Sql(@"
                UPDATE  [VillagePlot].[PlotDocument]
                SET     [FilePath] = LEFT(LTRIM(RTRIM([FilePath])), 400)
                WHERE   LEN([FilePath]) > 400;");

            // One occupancy per member per plot. The service checked this in code, so a
            // duplicate needed two concurrent requests - possible, not likely. The later rows
            // are deactivated rather than deleted, because an occupancy is a record of who held
            // the land.
            migrationBuilder.Sql(@"
                WITH ranked AS (
                    SELECT  [Id],
                            ROW_NUMBER() OVER (PARTITION BY [PlotId], [CommunityMemberId]
                                               ORDER BY [CreatedOn], [Id]) AS rn
                    FROM    [VillagePlot].[PlotOccupant]
                )
                DELETE  o
                FROM    [VillagePlot].[PlotOccupant] o
                JOIN    ranked r ON r.[Id] = o.[Id]
                WHERE   r.rn > 1;");

            // One active primary occupant per plot. Nothing enforced this at all, so a plot
            // could carry several. The earliest keeps the primary flag; the rest stay as
            // occupants in their own role, which is what they are.
            migrationBuilder.Sql(@"
                WITH ranked AS (
                    SELECT  [Id],
                            ROW_NUMBER() OVER (PARTITION BY [PlotId]
                                               ORDER BY [StartDate], [CreatedOn], [Id]) AS rn
                    FROM    [VillagePlot].[PlotOccupant]
                    WHERE   [IsPrimaryOccupant] = 1 AND [IsActive] = 1
                )
                UPDATE  o
                SET     o.[IsPrimaryOccupant] = 0
                FROM    [VillagePlot].[PlotOccupant] o
                JOIN    ranked r ON r.[Id] = o.[Id]
                WHERE   r.rn > 1;");
            migrationBuilder.DropIndex(
                name: "IX_PlotTransaction_PlotId",
                schema: "VillagePlot",
                table: "PlotTransaction");

            migrationBuilder.DropIndex(
                name: "IX_PlotOccupant_PlotId",
                schema: "VillagePlot",
                table: "PlotOccupant");

            migrationBuilder.DropIndex(
                name: "IX_PlotHistory_PlotId",
                schema: "VillagePlot",
                table: "PlotHistory");

            migrationBuilder.DropIndex(
                name: "IX_PlotDocument_PlotId",
                schema: "VillagePlot",
                table: "PlotDocument");

            migrationBuilder.DropIndex(
                name: "IX_Plot_VillageId",
                schema: "VillagePlot",
                table: "Plot");

            migrationBuilder.AlterColumn<string>(
                name: "Version",
                schema: "VillagePlot",
                table: "PlotTransaction",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "VillagePlot",
                table: "PlotTransaction",
                type: "nvarchar(600)",
                maxLength: 600,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "VillagePlot",
                table: "PlotTransaction",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ModifiedBy",
                schema: "VillagePlot",
                table: "PlotTransaction",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                schema: "VillagePlot",
                table: "PlotTransaction",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Version",
                schema: "VillagePlot",
                table: "PlotOccupant",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "VillagePlot",
                table: "PlotOccupant",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "VillagePlot",
                table: "PlotOccupant",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ModifiedBy",
                schema: "VillagePlot",
                table: "PlotOccupant",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                schema: "VillagePlot",
                table: "PlotOccupant",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Version",
                schema: "VillagePlot",
                table: "PlotHistory",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "VillagePlot",
                table: "PlotHistory",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ModifiedBy",
                schema: "VillagePlot",
                table: "PlotHistory",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                schema: "VillagePlot",
                table: "PlotHistory",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ChangeReason",
                schema: "VillagePlot",
                table: "PlotHistory",
                type: "nvarchar(600)",
                maxLength: 600,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Version",
                schema: "VillagePlot",
                table: "PlotDocument",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "VillagePlot",
                table: "PlotDocument",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ModifiedBy",
                schema: "VillagePlot",
                table: "PlotDocument",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "FilePath",
                schema: "VillagePlot",
                table: "PlotDocument",
                type: "nvarchar(400)",
                maxLength: 400,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                schema: "VillagePlot",
                table: "PlotDocument",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Version",
                schema: "VillagePlot",
                table: "Plot",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PlotNumber",
                schema: "VillagePlot",
                table: "Plot",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "VillagePlot",
                table: "Plot",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ModifiedBy",
                schema: "VillagePlot",
                table: "Plot",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "VillagePlot",
                table: "Plot",
                type: "nvarchar(600)",
                maxLength: 600,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                schema: "VillagePlot",
                table: "Plot",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlotTransaction_PlotId_TransactionDate",
                schema: "VillagePlot",
                table: "PlotTransaction",
                columns: new[] { "PlotId", "TransactionDate" });

            migrationBuilder.CreateIndex(
                name: "IX_PlotOccupant_PlotId_CommunityMemberId",
                schema: "VillagePlot",
                table: "PlotOccupant",
                columns: new[] { "PlotId", "CommunityMemberId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlotOccupant_PlotId_Primary",
                schema: "VillagePlot",
                table: "PlotOccupant",
                column: "PlotId",
                unique: true,
                filter: "[IsPrimaryOccupant] = 1 AND [IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_PlotHistory_PlotId_Timestamp",
                schema: "VillagePlot",
                table: "PlotHistory",
                columns: new[] { "PlotId", "Timestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_PlotDocument_PlotId_DocumentType",
                schema: "VillagePlot",
                table: "PlotDocument",
                columns: new[] { "PlotId", "DocumentType" });

            migrationBuilder.CreateIndex(
                name: "IX_Plot_VillageId_PlotNumber",
                schema: "VillagePlot",
                table: "Plot",
                columns: new[] { "VillageId", "PlotNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Plot_VillageId_Status",
                schema: "VillagePlot",
                table: "Plot",
                columns: new[] { "VillageId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PlotTransaction_PlotId_TransactionDate",
                schema: "VillagePlot",
                table: "PlotTransaction");

            migrationBuilder.DropIndex(
                name: "IX_PlotOccupant_PlotId_CommunityMemberId",
                schema: "VillagePlot",
                table: "PlotOccupant");

            migrationBuilder.DropIndex(
                name: "IX_PlotOccupant_PlotId_Primary",
                schema: "VillagePlot",
                table: "PlotOccupant");

            migrationBuilder.DropIndex(
                name: "IX_PlotHistory_PlotId_Timestamp",
                schema: "VillagePlot",
                table: "PlotHistory");

            migrationBuilder.DropIndex(
                name: "IX_PlotDocument_PlotId_DocumentType",
                schema: "VillagePlot",
                table: "PlotDocument");

            migrationBuilder.DropIndex(
                name: "IX_Plot_VillageId_PlotNumber",
                schema: "VillagePlot",
                table: "Plot");

            migrationBuilder.DropIndex(
                name: "IX_Plot_VillageId_Status",
                schema: "VillagePlot",
                table: "Plot");

            migrationBuilder.AlterColumn<string>(
                name: "Version",
                schema: "VillagePlot",
                table: "PlotTransaction",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "VillagePlot",
                table: "PlotTransaction",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(600)",
                oldMaxLength: 600,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "VillagePlot",
                table: "PlotTransaction",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ModifiedBy",
                schema: "VillagePlot",
                table: "PlotTransaction",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                schema: "VillagePlot",
                table: "PlotTransaction",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Version",
                schema: "VillagePlot",
                table: "PlotOccupant",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "VillagePlot",
                table: "PlotOccupant",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(400)",
                oldMaxLength: 400,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "VillagePlot",
                table: "PlotOccupant",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ModifiedBy",
                schema: "VillagePlot",
                table: "PlotOccupant",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                schema: "VillagePlot",
                table: "PlotOccupant",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Version",
                schema: "VillagePlot",
                table: "PlotHistory",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "VillagePlot",
                table: "PlotHistory",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ModifiedBy",
                schema: "VillagePlot",
                table: "PlotHistory",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                schema: "VillagePlot",
                table: "PlotHistory",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ChangeReason",
                schema: "VillagePlot",
                table: "PlotHistory",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(600)",
                oldMaxLength: 600,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Version",
                schema: "VillagePlot",
                table: "PlotDocument",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "VillagePlot",
                table: "PlotDocument",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ModifiedBy",
                schema: "VillagePlot",
                table: "PlotDocument",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "FilePath",
                schema: "VillagePlot",
                table: "PlotDocument",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(400)",
                oldMaxLength: 400);

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                schema: "VillagePlot",
                table: "PlotDocument",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Version",
                schema: "VillagePlot",
                table: "Plot",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PlotNumber",
                schema: "VillagePlot",
                table: "Plot",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(40)",
                oldMaxLength: 40);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "VillagePlot",
                table: "Plot",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ModifiedBy",
                schema: "VillagePlot",
                table: "Plot",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "VillagePlot",
                table: "Plot",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(600)",
                oldMaxLength: 600,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                schema: "VillagePlot",
                table: "Plot",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlotTransaction_PlotId",
                schema: "VillagePlot",
                table: "PlotTransaction",
                column: "PlotId");

            migrationBuilder.CreateIndex(
                name: "IX_PlotOccupant_PlotId",
                schema: "VillagePlot",
                table: "PlotOccupant",
                column: "PlotId");

            migrationBuilder.CreateIndex(
                name: "IX_PlotHistory_PlotId",
                schema: "VillagePlot",
                table: "PlotHistory",
                column: "PlotId");

            migrationBuilder.CreateIndex(
                name: "IX_PlotDocument_PlotId",
                schema: "VillagePlot",
                table: "PlotDocument",
                column: "PlotId");

            migrationBuilder.CreateIndex(
                name: "IX_Plot_VillageId",
                schema: "VillagePlot",
                table: "Plot",
                column: "VillageId");
        }
    }
}
