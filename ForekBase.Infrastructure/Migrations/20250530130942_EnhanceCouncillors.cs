using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnhanceCouncillors : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AppointmentStatus",
                schema: "MasterData",
                table: "Councillor",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CouncillorType",
                schema: "MasterData",
                table: "Councillor",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Gender",
                schema: "MasterData",
                table: "Councillor",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "IdNumber",
                schema: "MasterData",
                table: "Councillor",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Race",
                schema: "MasterData",
                table: "Councillor",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "TermEndDate",
                schema: "MasterData",
                table: "Councillor",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "TermStartDate",
                schema: "MasterData",
                table: "Councillor",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AppointmentStatus",
                schema: "MasterData",
                table: "Councillor");

            migrationBuilder.DropColumn(
                name: "CouncillorType",
                schema: "MasterData",
                table: "Councillor");

            migrationBuilder.DropColumn(
                name: "Gender",
                schema: "MasterData",
                table: "Councillor");

            migrationBuilder.DropColumn(
                name: "IdNumber",
                schema: "MasterData",
                table: "Councillor");

            migrationBuilder.DropColumn(
                name: "Race",
                schema: "MasterData",
                table: "Councillor");

            migrationBuilder.DropColumn(
                name: "TermEndDate",
                schema: "MasterData",
                table: "Councillor");

            migrationBuilder.DropColumn(
                name: "TermStartDate",
                schema: "MasterData",
                table: "Councillor");
        }
    }
}
