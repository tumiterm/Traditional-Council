using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnrichVillageModel2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Coordinates",
                schema: "MasterData",
                table: "Villages",
                newName: "Province");

            migrationBuilder.AddColumn<double>(
                name: "Latitude",
                schema: "MasterData",
                table: "Villages",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "Longitude",
                schema: "MasterData",
                table: "Villages",
                type: "float",
                nullable: false,
                defaultValue: 0.0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Latitude",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.DropColumn(
                name: "Longitude",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.RenameColumn(
                name: "Province",
                schema: "MasterData",
                table: "Villages",
                newName: "Coordinates");
        }
    }
}
