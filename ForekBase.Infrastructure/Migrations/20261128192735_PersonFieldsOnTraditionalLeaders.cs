using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PersonFieldsOnTraditionalLeaders : Migration
    {
        /// <inheritdoc />
        /// <summary>
        /// Gives Chief a real given-name column, gives Headsman an ID number, and sizes the
        /// person text columns across Chief, Headsman and Councillor.
        /// </summary>
        /// <remarks>
        /// Chief was the only person record with no given-name field; it stored the given name
        /// in IEntity.Name, which every other entity uses as the record label. The backfill
        /// below copies it across and then rebuilds Name as a display label, so existing
        /// chiefs keep their names.
        /// </remarks>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "LastName",
                schema: "MasterData",
                table: "Headsman",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "FullName",
                schema: "MasterData",
                table: "Headsman",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IDNumber",
                schema: "MasterData",
                table: "Headsman",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "IdNumber",
                schema: "MasterData",
                table: "Councillor",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "FullName",
                schema: "MasterData",
                table: "Councillor",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LastName",
                schema: "MasterData",
                table: "Chief",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "IDNumber",
                schema: "MasterData",
                table: "Chief",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ClanName",
                schema: "MasterData",
                table: "Chief",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FullName",
                schema: "MasterData",
                table: "Chief",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Chief_IDNumber",
                schema: "MasterData",
                table: "Chief",
                column: "IDNumber");

            // Chief.FullName is new and empty. The given name currently lives in Name, so
            // move it across, then rebuild Name as the display label it is meant to be.
            // Without this every existing chief would lose their given name on screen.
            migrationBuilder.Sql(@"
                UPDATE [MasterData].[Chief]
                SET    [FullName] = LEFT(LTRIM(RTRIM([Name])), 100)
                WHERE  ([FullName] IS NULL OR LTRIM(RTRIM([FullName])) = '')
                  AND  [Name] IS NOT NULL;");

            migrationBuilder.Sql(@"
                UPDATE [MasterData].[Chief]
                SET    [Name] = LTRIM(RTRIM(ISNULL([FullName], '') + ' ' + ISNULL([LastName], '')))
                WHERE  [FullName] IS NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Chief_IDNumber",
                schema: "MasterData",
                table: "Chief");

            migrationBuilder.DropColumn(
                name: "IDNumber",
                schema: "MasterData",
                table: "Headsman");

            migrationBuilder.DropColumn(
                name: "FullName",
                schema: "MasterData",
                table: "Chief");

            migrationBuilder.AlterColumn<string>(
                name: "LastName",
                schema: "MasterData",
                table: "Headsman",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "FullName",
                schema: "MasterData",
                table: "Headsman",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "IdNumber",
                schema: "MasterData",
                table: "Councillor",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(32)",
                oldMaxLength: 32,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "FullName",
                schema: "MasterData",
                table: "Councillor",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LastName",
                schema: "MasterData",
                table: "Chief",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "IDNumber",
                schema: "MasterData",
                table: "Chief",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(32)",
                oldMaxLength: 32,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ClanName",
                schema: "MasterData",
                table: "Chief",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);
        }
    }
}
