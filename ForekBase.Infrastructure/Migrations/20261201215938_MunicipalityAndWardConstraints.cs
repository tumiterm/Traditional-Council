using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MunicipalityAndWardConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Four things here can fail on data that is already in these tables, so each is
            // checked first and reported in words rather than left to surface as a
            // duplicate-key or truncation error partway through.
            //
            // The municipal code is the one most likely to bite: the registration form never
            // collected it, so on an installation that has registered municipalities through
            // the screen, every row holds an empty code and they collide the moment the code
            // becomes unique.
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM [Location].[Municipality] WHERE [Code] IS NULL OR LTRIM(RTRIM([Code])) = '')
    THROW 50020, 'One or more municipalities have no municipal code. The code is about to become required and unique - fill them in (FS194, NW383 and so on) first.', 1;

IF EXISTS (SELECT 1 FROM [Location].[Municipality] GROUP BY [Code] HAVING COUNT(*) > 1)
    THROW 50021, 'Two or more municipalities share a municipal code. It is about to become unique - correct the duplicates first.', 1;

IF EXISTS (SELECT 1 FROM [Location].[Municipality] WHERE [Name] IS NULL OR LTRIM(RTRIM([Name])) = '')
    THROW 50022, 'One or more municipalities have no name. Name is about to become required.', 1;

IF EXISTS (SELECT 1 FROM [Location].[Municipality] GROUP BY [Name] HAVING COUNT(*) > 1)
    THROW 50023, 'Two or more municipalities share a name. It is about to become unique - correct the duplicates first.', 1;

IF EXISTS (SELECT 1 FROM [Location].[Ward] GROUP BY [MunicipalityId], [Number] HAVING COUNT(*) > 1)
    THROW 50024, 'A municipality has two wards with the same number. The number is about to become unique within a municipality - correct the duplicates first.', 1;
");

            migrationBuilder.DropIndex(
                name: "IX_Ward_MunicipalityId",
                schema: "Location",
                table: "Ward");

            migrationBuilder.DropColumn(
                name: "NumberOfWards",
                schema: "Location",
                table: "Municipality");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "Location",
                table: "Ward",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Region",
                schema: "Location",
                table: "Municipality",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "Location",
                table: "Municipality",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Mayor",
                schema: "Location",
                table: "Municipality",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Logo",
                schema: "Location",
                table: "Municipality",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "DistrictName",
                schema: "Location",
                table: "Municipality",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "Location",
                table: "Municipality",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "Location",
                table: "Municipality",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ward_MunicipalityId_Number",
                schema: "Location",
                table: "Ward",
                columns: new[] { "MunicipalityId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Municipality_Code",
                schema: "Location",
                table: "Municipality",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Municipality_Name",
                schema: "Location",
                table: "Municipality",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Ward_MunicipalityId_Number",
                schema: "Location",
                table: "Ward");

            migrationBuilder.DropIndex(
                name: "IX_Municipality_Code",
                schema: "Location",
                table: "Municipality");

            migrationBuilder.DropIndex(
                name: "IX_Municipality_Name",
                schema: "Location",
                table: "Municipality");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "Location",
                table: "Ward",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(250)",
                oldMaxLength: 250,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Region",
                schema: "Location",
                table: "Municipality",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "Location",
                table: "Municipality",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150);

            migrationBuilder.AlterColumn<string>(
                name: "Mayor",
                schema: "Location",
                table: "Municipality",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Logo",
                schema: "Location",
                table: "Municipality",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(256)",
                oldMaxLength: 256,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "DistrictName",
                schema: "Location",
                table: "Municipality",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "Location",
                table: "Municipality",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "Location",
                table: "Municipality",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AddColumn<int>(
                name: "NumberOfWards",
                schema: "Location",
                table: "Municipality",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Ward_MunicipalityId",
                schema: "Location",
                table: "Ward",
                column: "MunicipalityId");
        }
    }
}
