using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class VillageNameUniquePerTenant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Two villages in one tenant may share a name today: the service refused a
            // duplicate on create but nothing in the database enforced it, and the update
            // path did not check at all, so a village could simply be renamed onto another.
            // Reported in words rather than left to surface as a duplicate-key error.
            migrationBuilder.Sql(@"
IF EXISTS (
    SELECT 1 FROM [MasterData].[Villages]
    GROUP BY [TenantId], [Name] HAVING COUNT(*) > 1)
    THROW 50010, 'Two or more villages in the same tenant share a name. A village name is about to become unique per tenant - rename the duplicates first.', 1;

IF EXISTS (SELECT 1 FROM [MasterData].[Villages] WHERE [Name] IS NULL OR LTRIM(RTRIM([Name])) = '')
    THROW 50011, 'One or more villages have no name. Name is about to become required - give them names first.', 1;
");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "MasterData",
                table: "Villages",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Villages_TenantId_Name",
                schema: "MasterData",
                table: "Villages",
                columns: new[] { "TenantId", "Name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Villages_TenantId_Name",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "MasterData",
                table: "Villages",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150);
        }
    }
}
