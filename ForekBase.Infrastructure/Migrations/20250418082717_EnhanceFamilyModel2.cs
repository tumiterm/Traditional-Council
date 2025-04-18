using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnhanceFamilyModel2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AncestralRoot",
                schema: "MasterData",
                table: "Families",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ClanName",
                schema: "MasterData",
                table: "Families",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsHeadOfFamily",
                schema: "MasterData",
                table: "Families",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "TraditionalTitle",
                schema: "MasterData",
                table: "Families",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AncestralRoot",
                schema: "MasterData",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "ClanName",
                schema: "MasterData",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "IsHeadOfFamily",
                schema: "MasterData",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "TraditionalTitle",
                schema: "MasterData",
                table: "Families");
        }
    }
}
