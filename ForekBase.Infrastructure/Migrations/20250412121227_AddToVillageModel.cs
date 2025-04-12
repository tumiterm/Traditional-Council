using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddToVillageModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {

            migrationBuilder.DropColumn(
                name: "HouseholdId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.AddColumn<string>(
                name: "Code",
                schema: "MasterData",
                table: "Villages",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Coordinates",
                schema: "MasterData",
                table: "Villages",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Culture",
                schema: "MasterData",
                table: "Villages",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                schema: "MasterData",
                table: "Villages",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FoundedDate",
                schema: "MasterData",
                table: "Villages",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<int>(
                name: "Language",
                schema: "MasterData",
                table: "Villages",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Region",
                schema: "MasterData",
                table: "Villages",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Tribe",
                schema: "MasterData",
                table: "Villages",
                type: "int",
                nullable: false,
                defaultValue: 0);


        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {


            migrationBuilder.DropColumn(
                name: "Code",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.DropColumn(
                name: "Coordinates",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.DropColumn(
                name: "Culture",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.DropColumn(
                name: "Description",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.DropColumn(
                name: "FoundedDate",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.DropColumn(
                name: "Language",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.DropColumn(
                name: "Region",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.DropColumn(
                name: "Tribe",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.AddColumn<Guid>(
                name: "HouseholdId",
                schema: "MasterData",
                table: "Members",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));


        }
    }
}
