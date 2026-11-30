using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <summary>
    /// Gives a traditional council its own identity: a unique reference number, an
    /// alternative name, the reference of the instrument that recognised it, and an
    /// administrative standing with three states instead of a boolean flag.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Three things here can fail on data that is already in the table, so each is checked
    /// first and reported in words rather than left to surface as a truncation or a duplicate
    /// key error twenty operations later:
    /// </para>
    /// <list type="bullet">
    ///   <item>the text columns are being given lengths, and a longer value would be truncated;</item>
    ///   <item><c>Name</c> becomes unique per tenant, and two councils may share one today;</item>
    ///   <item><c>ChiefId</c> becomes unique, and the service's "one council per chief" rule
    ///   has never been backed by an index, so duplicates may exist.</item>
    /// </list>
    /// <para>
    /// The reference number is backfilled before its unique index is created - every existing
    /// row would otherwise hold the empty default and the index would fail on the second one.
    /// Numbering follows establishment date, so the oldest council is TC-0001.
    /// </para>
    /// </remarks>
    public partial class CouncilIdentityAndStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // --- Pre-flight. Stop with something readable rather than part-applying. ---
            migrationBuilder.Sql(@"
DECLARE @problem nvarchar(max);
DECLARE @message nvarchar(2048);

SELECT @problem = STRING_AGG(msg, CHAR(13) + CHAR(10))
FROM (
    SELECT 'Council ' + QUOTENAME(ISNULL([Name], '(no name)')) + ': '
         + CASE
             WHEN LEN(ISNULL([Name], ''))     > 200 THEN 'name is '     + CAST(LEN([Name])     AS varchar(10)) + ' characters, the limit is 200'
             WHEN LEN(ISNULL([Region], ''))   > 128 THEN 'region is '   + CAST(LEN([Region])   AS varchar(10)) + ' characters, the limit is 128'
             WHEN LEN(ISNULL([Area], ''))     > 200 THEN 'area is '     + CAST(LEN([Area])     AS varchar(10)) + ' characters, the limit is 200'
             WHEN LEN(ISNULL([District], '')) > 128 THEN 'district is ' + CAST(LEN([District]) AS varchar(10)) + ' characters, the limit is 128'
             ELSE 'logo path is ' + CAST(LEN([Logo]) AS varchar(10)) + ' characters, the limit is 256'
           END AS msg
    FROM [MasterData].[TraditionalCouncil]
    WHERE LEN(ISNULL([Name], ''))     > 200
       OR LEN(ISNULL([Region], ''))   > 128
       OR LEN(ISNULL([Area], ''))     > 200
       OR LEN(ISNULL([District], '')) > 128
       OR LEN(ISNULL([Logo], ''))     > 256
) AS tooLong;

IF @problem IS NOT NULL
BEGIN
    SET @message = N'Traditional council text is longer than the new column lengths. '
                 + N'Shorten these first, then migrate again:' + CHAR(13) + CHAR(10)
                 + LEFT(@problem, 1900);
    THROW 50001, @message, 1;
END

IF EXISTS (
    SELECT 1 FROM [MasterData].[TraditionalCouncil]
    GROUP BY [TenantId], [Name] HAVING COUNT(*) > 1)
    THROW 50002, 'Two or more traditional councils in the same tenant share a name. A council name is about to become unique per tenant - rename the duplicates first.', 1;

IF EXISTS (
    SELECT 1 FROM [MasterData].[TraditionalCouncil]
    GROUP BY [ChiefId] HAVING COUNT(*) > 1)
    THROW 50003, 'A chief leads more than one traditional council. One council per chief is about to be enforced by an index - reassign the duplicates first.', 1;
");

            migrationBuilder.DropIndex(
                name: "IX_TraditionalCouncil_ChiefId",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.AlterColumn<string>(
                name: "Region",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Logo",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "District",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Area",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AlternativeName",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RecognitionDate",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecognitionReference",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenceNumber",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "Status",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "StatusChangedOn",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StatusReason",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "nvarchar(512)",
                maxLength: 512,
                nullable: true);

            // --- Backfill, before the unique index on the reference number. ---
            //
            // Every existing row holds the empty string the AddColumn defaulted to, so the
            // unique index would fail on the second council. Numbered per tenant by
            // establishment date, with the primary key breaking ties so the numbering is
            // deterministic rather than whatever order the engine happens to read in.
            migrationBuilder.Sql(@"
WITH numbered AS (
    SELECT [Id],
           ROW_NUMBER() OVER (PARTITION BY [TenantId] ORDER BY [EstablishedDate], [Id]) AS seq
    FROM [MasterData].[TraditionalCouncil]
    WHERE [ReferenceNumber] IS NULL OR LTRIM(RTRIM([ReferenceNumber])) = ''
)
UPDATE c
SET [ReferenceNumber] = 'TC-' + RIGHT('0000' + CAST(n.seq AS varchar(10)), 4)
FROM [MasterData].[TraditionalCouncil] c
JOIN numbered n ON n.[Id] = c.[Id];
");

            // Status was added defaulting to Active (0). A council already flagged inactive
            // is Deactivated (2) - the flag is all the information there is, so no reason can
            // be recorded, and the timestamp is left null rather than invented.
            migrationBuilder.Sql(@"
UPDATE [MasterData].[TraditionalCouncil]
SET [Status] = 2
WHERE [IsActive] = 0;
");

            migrationBuilder.CreateIndex(
                name: "IX_TraditionalCouncil_ChiefId",
                schema: "MasterData",
                table: "TraditionalCouncil",
                column: "ChiefId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TraditionalCouncil_TenantId_Name",
                schema: "MasterData",
                table: "TraditionalCouncil",
                columns: new[] { "TenantId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TraditionalCouncil_TenantId_ReferenceNumber",
                schema: "MasterData",
                table: "TraditionalCouncil",
                columns: new[] { "TenantId", "ReferenceNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TraditionalCouncil_ChiefId",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.DropIndex(
                name: "IX_TraditionalCouncil_TenantId_Name",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.DropIndex(
                name: "IX_TraditionalCouncil_TenantId_ReferenceNumber",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.DropColumn(
                name: "AlternativeName",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.DropColumn(
                name: "RecognitionDate",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.DropColumn(
                name: "RecognitionReference",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.DropColumn(
                name: "ReferenceNumber",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.DropColumn(
                name: "Status",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.DropColumn(
                name: "StatusChangedOn",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.DropColumn(
                name: "StatusReason",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.AlterColumn<string>(
                name: "Region",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(128)",
                oldMaxLength: 128,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AlterColumn<string>(
                name: "Logo",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(256)",
                oldMaxLength: 256,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "District",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(128)",
                oldMaxLength: 128,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Area",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TraditionalCouncil_ChiefId",
                schema: "MasterData",
                table: "TraditionalCouncil",
                column: "ChiefId");
        }
    }
}
