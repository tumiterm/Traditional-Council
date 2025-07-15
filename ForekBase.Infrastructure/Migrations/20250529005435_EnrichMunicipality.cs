using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnrichMunicipality : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "AreaSquareMeter",
                schema: "Location",
                table: "Municipality",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                schema: "Location",
                table: "Municipality",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Mayor",
                schema: "Location",
                table: "Municipality",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AreaSquareMeter",
                schema: "Location",
                table: "Municipality");

            migrationBuilder.DropColumn(
                name: "Description",
                schema: "Location",
                table: "Municipality");

            migrationBuilder.DropColumn(
                name: "Mayor",
                schema: "Location",
                table: "Municipality");
        }
    }
}
