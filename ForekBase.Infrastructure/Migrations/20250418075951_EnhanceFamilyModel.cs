using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnhanceFamilyModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CreatedBy",
                schema: "MasterData",
                table: "Families",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedOn",
                schema: "MasterData",
                table: "Families",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                schema: "MasterData",
                table: "Families",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ModifiedBy",
                schema: "MasterData",
                table: "Families",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ModifiedOn",
                schema: "MasterData",
                table: "Families",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "Name",
                schema: "MasterData",
                table: "Families",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Version",
                schema: "MasterData",
                table: "Families",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreatedBy",
                schema: "MasterData",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "CreatedOn",
                schema: "MasterData",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "IsActive",
                schema: "MasterData",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "ModifiedBy",
                schema: "MasterData",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "ModifiedOn",
                schema: "MasterData",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "Name",
                schema: "MasterData",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "Version",
                schema: "MasterData",
                table: "Families");
        }
    }
}
