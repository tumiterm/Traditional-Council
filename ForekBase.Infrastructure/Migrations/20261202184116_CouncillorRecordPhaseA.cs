using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CouncillorRecordPhaseA : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Two things can fail on data already in the table: text longer than the new
            // column lengths, and two active councillors sharing an ID number. Each is
            // reported in words rather than left to surface as a truncation or a duplicate
            // key error partway through.
            //
            // The duplicate index is filtered on IsActive, so it only ever constrains current
            // councillors - the same person may appear again for a later term.
            migrationBuilder.Sql(@"
DECLARE @problem nvarchar(max);
DECLARE @message nvarchar(2048);

SELECT @problem = STRING_AGG(msg, CHAR(13) + CHAR(10))
FROM (
    SELECT 'Councillor ' + QUOTENAME(ISNULL([FullName], '') + ' ' + ISNULL([LastName], '')) + ': '
         + CASE
             WHEN LEN(ISNULL([LastName], ''))         > 100 THEN 'surname is '  + CAST(LEN([LastName])         AS varchar(10)) + ' characters, the limit is 100'
             WHEN LEN(ISNULL([PartyAffiliation], '')) > 150 THEN 'party is '    + CAST(LEN([PartyAffiliation]) AS varchar(10)) + ' characters, the limit is 150'
             WHEN LEN(ISNULL([ContactNumber], ''))    >  30 THEN 'contact is '  + CAST(LEN([ContactNumber])    AS varchar(10)) + ' characters, the limit is 30'
             ELSE 'email is ' + CAST(LEN([Email]) AS varchar(10)) + ' characters, the limit is 256'
           END AS msg
    FROM [MasterData].[Councillor]
    WHERE LEN(ISNULL([LastName], ''))         > 100
       OR LEN(ISNULL([PartyAffiliation], '')) > 150
       OR LEN(ISNULL([ContactNumber], ''))    >  30
       OR LEN(ISNULL([Email], ''))            > 256
) AS tooLong;

IF @problem IS NOT NULL
BEGIN
    SET @message = N'Councillor text is longer than the new column lengths. Shorten these first, then migrate again:'
                 + CHAR(13) + CHAR(10) + LEFT(@problem, 1900);
    THROW 50030, @message, 1;
END

IF EXISTS (
    SELECT 1 FROM [MasterData].[Councillor]
    WHERE [IsActive] = 1 AND [IdNumber] IS NOT NULL
    GROUP BY [TenantId], [IdNumber] HAVING COUNT(*) > 1)
    THROW 50031, 'Two or more ACTIVE councillors share an ID number. That is about to be refused - retire or correct the duplicates first. A councillor serving a later term is fine; only concurrent active records collide.', 1;
");

            migrationBuilder.AlterColumn<string>(
                name: "PartyAffiliation",
                schema: "MasterData",
                table: "Councillor",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LastName",
                schema: "MasterData",
                table: "Councillor",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                schema: "MasterData",
                table: "Councillor",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ContactNumber",
                schema: "MasterData",
                table: "Councillor",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Councillor_TenantId_IdNumber_Active",
                schema: "MasterData",
                table: "Councillor",
                columns: new[] { "TenantId", "IdNumber" },
                unique: true,
                filter: "[IsActive] = 1 AND [IdNumber] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Councillor_TenantId_IdNumber_Active",
                schema: "MasterData",
                table: "Councillor");

            migrationBuilder.AlterColumn<string>(
                name: "PartyAffiliation",
                schema: "MasterData",
                table: "Councillor",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LastName",
                schema: "MasterData",
                table: "Councillor",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                schema: "MasterData",
                table: "Councillor",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(256)",
                oldMaxLength: 256,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ContactNumber",
                schema: "MasterData",
                table: "Councillor",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30,
                oldNullable: true);
        }
    }
}
