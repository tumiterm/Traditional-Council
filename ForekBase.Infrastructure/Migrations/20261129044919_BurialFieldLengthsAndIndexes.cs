using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <summary>
    /// Sizes the burial tables' text columns, makes a cemetery name unique within its village,
    /// makes a yard-burial approval one per death, and indexes the dates the lists sort on.
    /// </summary>
    /// <remarks>
    /// <para><b>Review these before deploying.</b></para>
    /// <para>Cemeteries whose name is missing, which the Up method fills from the village:</para>
    /// <code>
    /// SELECT c.[Id], c.[VillageId], v.[Name] AS Village
    /// FROM   [VillageBurial].[Cemetery] c
    /// LEFT   JOIN [MasterData].[Villages] v ON v.[Id] = c.[VillageId]
    /// WHERE  c.[Name] IS NULL OR LTRIM(RTRIM(c.[Name])) = '';
    /// </code>
    /// <para>Cemeteries sharing a name within one village, which get a numbered suffix:</para>
    /// <code>
    /// SELECT [VillageId], [Name], COUNT(*) AS Occurrences
    /// FROM   [VillageBurial].[Cemetery]
    /// GROUP  BY [VillageId], [Name]
    /// HAVING COUNT(*) > 1;
    /// </code>
    /// <para>Plot numbers longer than the new 40-character limit, which are truncated:</para>
    /// <code>
    /// SELECT [Id], [CemeteryId], [PlotNumber], LEN([PlotNumber]) AS Length
    /// FROM   [VillageBurial].[BurialSite]
    /// WHERE  LEN([PlotNumber]) > 40;
    /// </code>
    /// <para>
    /// Yard-burial approvals, whose foreign key becomes uniquely indexed. The table should be
    /// empty - nothing in the application ever wrote to it - but a duplicate would stop the
    /// index being created, and there is no safe automatic answer to two contradictory
    /// decisions on one death:
    /// </para>
    /// <code>
    /// SELECT [DeathReportId], COUNT(*) AS Occurrences
    /// FROM   [VillageBurial].[YardBurialApproval]
    /// GROUP  BY [DeathReportId]
    /// HAVING COUNT(*) > 1;
    /// </code>
    /// <para>
    /// Cemeteries that are inactive. Cemetery.IsActive had no default while every sibling
    /// entity defaulted to true, so any cemetery created by a path that did not set the flag
    /// was born inactive and invisible. The default is fixed in the entity, but nothing is
    /// backfilled here: whether a given cemetery is closed is a question for the council, not
    /// for a migration.
    /// </para>
    /// <code>
    /// SELECT [Id], [Name], [VillageId], [CreatedOn]
    /// FROM   [VillageBurial].[Cemetery]
    /// WHERE  [IsActive] = 0;
    /// </code>
    /// </remarks>
    public partial class BurialFieldLengthsAndIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_YardBurialApproval_DeathReportId",
                schema: "VillageBurial",
                table: "YardBurialApproval");

            migrationBuilder.DropIndex(
                name: "IX_Cemetery_VillageId",
                schema: "VillageBurial",
                table: "Cemetery");

            // SQL Server refuses to alter a column that an index depends on, and
            // BurialSite.PlotNumber is the second column of IX_BurialSite_CemeteryId_PlotNumber.
            // EF did not scaffold this drop, because the index definition itself is unchanged,
            // so the migration would have failed on the PlotNumber alter below with
            // "The index 'IX_BurialSite_CemeteryId_PlotNumber' is dependent on column
            // 'PlotNumber'". Dropped here and recreated once the column is resized.
            migrationBuilder.DropIndex(
                name: "IX_BurialSite_CemeteryId_PlotNumber",
                schema: "VillageBurial",
                table: "BurialSite");

            // ---------------------------------------------------------------- data prep ------
            // Cemetery.Name becomes NOT NULL below. AlterColumn attaches a DEFAULT but does not
            // rewrite rows that are already NULL, so the alter itself would fail on them.
            // A cemetery with no name is named after its village, which is the only thing
            // identifying it; the review query is in the remarks on this class.
            migrationBuilder.Sql(@"
                UPDATE  c
                SET     c.[Name] = LEFT(
                            COALESCE(NULLIF(LTRIM(RTRIM(v.[Name])), ''), 'Cemetery')
                            + ' Cemetery', 200)
                FROM    [VillageBurial].[Cemetery] c
                LEFT    JOIN [MasterData].[Villages] v ON v.[Id] = c.[VillageId]
                WHERE   c.[Name] IS NULL OR LTRIM(RTRIM(c.[Name])) = '';");

            // Trim trailing and leading whitespace so the new unique index does not treat
            // "Mahlakeng " and "Mahlakeng" as two cemeteries.
            migrationBuilder.Sql(@"
                UPDATE  [VillageBurial].[Cemetery]
                SET     [Name] = LTRIM(RTRIM([Name]))
                WHERE   [Name] <> LTRIM(RTRIM([Name]));");

            // Make duplicate names unique within a village before the unique index is created,
            // keeping the oldest cemetery on the original name. The old service rejected a name
            // across every village, so same-village duplicates are unlikely but not impossible:
            // the update path never checked at all.
            migrationBuilder.Sql(@"
                WITH ranked AS (
                    SELECT  [Id],
                            [Name],
                            ROW_NUMBER() OVER (PARTITION BY [VillageId], [Name]
                                               ORDER BY [CreatedOn], [Id]) AS rn
                    FROM    [VillageBurial].[Cemetery]
                )
                UPDATE  c
                SET     c.[Name] = LEFT(r.[Name], 190) + ' (' + CAST(r.rn AS varchar(5)) + ')'
                FROM    [VillageBurial].[Cemetery] c
                JOIN    ranked r ON r.[Id] = c.[Id]
                WHERE   r.rn > 1;");

            // PlotNumber drops from nvarchar(450) to nvarchar(40), so anything longer would
            // make the alter fail. Truncated first, then de-duplicated within the cemetery,
            // because two plots truncated to the same 40 characters would collide on the unique
            // index that is recreated afterwards.
            migrationBuilder.Sql(@"
                UPDATE  [VillageBurial].[BurialSite]
                SET     [PlotNumber] = LEFT(LTRIM(RTRIM([PlotNumber])), 40)
                WHERE   [PlotNumber] IS NOT NULL
                  AND   ([PlotNumber] <> LTRIM(RTRIM([PlotNumber])) OR LEN([PlotNumber]) > 40);");

            migrationBuilder.Sql(@"
                WITH ranked AS (
                    SELECT  [Id],
                            [PlotNumber],
                            ROW_NUMBER() OVER (PARTITION BY [CemeteryId], [PlotNumber]
                                               ORDER BY [CreatedOn], [Id]) AS rn
                    FROM    [VillageBurial].[BurialSite]
                )
                UPDATE  b
                SET     b.[PlotNumber] = LEFT(r.[PlotNumber], 33) + '-' + CAST(r.rn AS varchar(5))
                FROM    [VillageBurial].[BurialSite] b
                JOIN    ranked r ON r.[Id] = b.[Id]
                WHERE   r.rn > 1;");

            migrationBuilder.AlterColumn<string>(
                name: "Version",
                schema: "VillageBurial",
                table: "YardBurialApproval",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "VillageBurial",
                table: "YardBurialApproval",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ModifiedBy",
                schema: "VillageBurial",
                table: "YardBurialApproval",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                schema: "VillageBurial",
                table: "YardBurialApproval",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Comments",
                schema: "VillageBurial",
                table: "YardBurialApproval",
                type: "nvarchar(800)",
                maxLength: 800,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Version",
                schema: "VillageBurial",
                table: "DeathReport",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "VillageBurial",
                table: "DeathReport",
                type: "nvarchar(600)",
                maxLength: 600,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "VillageBurial",
                table: "DeathReport",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ModifiedBy",
                schema: "VillageBurial",
                table: "DeathReport",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                schema: "VillageBurial",
                table: "DeathReport",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Version",
                schema: "VillageBurial",
                table: "Cemetery",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Remarks",
                schema: "VillageBurial",
                table: "Cemetery",
                type: "nvarchar(800)",
                maxLength: 800,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "VillageBurial",
                table: "Cemetery",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ModifiedBy",
                schema: "VillageBurial",
                table: "Cemetery",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LocationDescription",
                schema: "VillageBurial",
                table: "Cemetery",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                schema: "VillageBurial",
                table: "Cemetery",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ContactPerson",
                schema: "VillageBurial",
                table: "Cemetery",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ContactNumber",
                schema: "VillageBurial",
                table: "Cemetery",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Version",
                schema: "VillageBurial",
                table: "BurialSite",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "PlotNumber",
                schema: "VillageBurial",
                table: "BurialSite",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            // Recreated now that PlotNumber is nvarchar(40): the key is 56 bytes rather than the
            // 916 it took while the column was the nvarchar(450) SQL Server falls back to for an
            // unsized indexed column.
            migrationBuilder.CreateIndex(
                name: "IX_BurialSite_CemeteryId_PlotNumber",
                schema: "VillageBurial",
                table: "BurialSite",
                columns: new[] { "CemeteryId", "PlotNumber" },
                unique: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "VillageBurial",
                table: "BurialSite",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ModifiedBy",
                schema: "VillageBurial",
                table: "BurialSite",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                schema: "VillageBurial",
                table: "BurialSite",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Version",
                schema: "VillageBurial",
                table: "BurialRecord",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "VillageBurial",
                table: "BurialRecord",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ModifiedBy",
                schema: "VillageBurial",
                table: "BurialRecord",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                schema: "VillageBurial",
                table: "BurialRecord",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CeremonyDetails",
                schema: "VillageBurial",
                table: "BurialRecord",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_YardBurialApproval_DeathReportId",
                schema: "VillageBurial",
                table: "YardBurialApproval",
                column: "DeathReportId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DeathReport_DateOfDeath",
                schema: "VillageBurial",
                table: "DeathReport",
                column: "DateOfDeath");

            migrationBuilder.CreateIndex(
                name: "IX_Cemetery_VillageId_Name",
                schema: "VillageBurial",
                table: "Cemetery",
                columns: new[] { "VillageId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BurialSite_CemeteryId_BurialPlotStatus",
                schema: "VillageBurial",
                table: "BurialSite",
                columns: new[] { "CemeteryId", "BurialPlotStatus" });

            migrationBuilder.CreateIndex(
                name: "IX_BurialRecord_BurialDate",
                schema: "VillageBurial",
                table: "BurialRecord",
                column: "BurialDate");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_YardBurialApproval_DeathReportId",
                schema: "VillageBurial",
                table: "YardBurialApproval");

            migrationBuilder.DropIndex(
                name: "IX_DeathReport_DateOfDeath",
                schema: "VillageBurial",
                table: "DeathReport");

            migrationBuilder.DropIndex(
                name: "IX_Cemetery_VillageId_Name",
                schema: "VillageBurial",
                table: "Cemetery");

            migrationBuilder.DropIndex(
                name: "IX_BurialSite_CemeteryId_BurialPlotStatus",
                schema: "VillageBurial",
                table: "BurialSite");

            migrationBuilder.DropIndex(
                name: "IX_BurialRecord_BurialDate",
                schema: "VillageBurial",
                table: "BurialRecord");

            migrationBuilder.AlterColumn<string>(
                name: "Version",
                schema: "VillageBurial",
                table: "YardBurialApproval",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "VillageBurial",
                table: "YardBurialApproval",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ModifiedBy",
                schema: "VillageBurial",
                table: "YardBurialApproval",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                schema: "VillageBurial",
                table: "YardBurialApproval",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Comments",
                schema: "VillageBurial",
                table: "YardBurialApproval",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(800)",
                oldMaxLength: 800,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Version",
                schema: "VillageBurial",
                table: "DeathReport",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "VillageBurial",
                table: "DeathReport",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(600)",
                oldMaxLength: 600,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "VillageBurial",
                table: "DeathReport",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ModifiedBy",
                schema: "VillageBurial",
                table: "DeathReport",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                schema: "VillageBurial",
                table: "DeathReport",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Version",
                schema: "VillageBurial",
                table: "Cemetery",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Remarks",
                schema: "VillageBurial",
                table: "Cemetery",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(800)",
                oldMaxLength: 800,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "VillageBurial",
                table: "Cemetery",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AlterColumn<string>(
                name: "ModifiedBy",
                schema: "VillageBurial",
                table: "Cemetery",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LocationDescription",
                schema: "VillageBurial",
                table: "Cemetery",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                schema: "VillageBurial",
                table: "Cemetery",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ContactPerson",
                schema: "VillageBurial",
                table: "Cemetery",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ContactNumber",
                schema: "VillageBurial",
                table: "Cemetery",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Version",
                schema: "VillageBurial",
                table: "BurialSite",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);

            // Same dependency the Up method has to work around: the column cannot be altered
            // while the unique index covers it.
            migrationBuilder.DropIndex(
                name: "IX_BurialSite_CemeteryId_PlotNumber",
                schema: "VillageBurial",
                table: "BurialSite");

            migrationBuilder.AlterColumn<string>(
                name: "PlotNumber",
                schema: "VillageBurial",
                table: "BurialSite",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(40)",
                oldMaxLength: 40);

            migrationBuilder.CreateIndex(
                name: "IX_BurialSite_CemeteryId_PlotNumber",
                schema: "VillageBurial",
                table: "BurialSite",
                columns: new[] { "CemeteryId", "PlotNumber" },
                unique: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "VillageBurial",
                table: "BurialSite",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ModifiedBy",
                schema: "VillageBurial",
                table: "BurialSite",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                schema: "VillageBurial",
                table: "BurialSite",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Version",
                schema: "VillageBurial",
                table: "BurialRecord",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "VillageBurial",
                table: "BurialRecord",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ModifiedBy",
                schema: "VillageBurial",
                table: "BurialRecord",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CreatedBy",
                schema: "VillageBurial",
                table: "BurialRecord",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CeremonyDetails",
                schema: "VillageBurial",
                table: "BurialRecord",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_YardBurialApproval_DeathReportId",
                schema: "VillageBurial",
                table: "YardBurialApproval",
                column: "DeathReportId");

            migrationBuilder.CreateIndex(
                name: "IX_Cemetery_VillageId",
                schema: "VillageBurial",
                table: "Cemetery",
                column: "VillageId");
        }
    }
}
