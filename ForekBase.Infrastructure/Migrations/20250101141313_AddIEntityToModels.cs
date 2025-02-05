using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddIEntityToModels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CreateBy",
                schema: "MasterData",
                table: "Village",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedOn",
                schema: "MasterData",
                table: "Village",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                schema: "MasterData",
                table: "Village",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ModifiedBy",
                schema: "MasterData",
                table: "Village",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ModifiedOn",
                schema: "MasterData",
                table: "Village",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "Version",
                schema: "MasterData",
                table: "Village",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CreateBy",
                schema: "MasterData",
                table: "TraditionalCouncilOffice",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedOn",
                schema: "MasterData",
                table: "TraditionalCouncilOffice",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                schema: "MasterData",
                table: "TraditionalCouncilOffice",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ModifiedBy",
                schema: "MasterData",
                table: "TraditionalCouncilOffice",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ModifiedOn",
                schema: "MasterData",
                table: "TraditionalCouncilOffice",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "Version",
                schema: "MasterData",
                table: "TraditionalCouncilOffice",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CreateBy",
                schema: "MasterData",
                table: "Household",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedOn",
                schema: "MasterData",
                table: "Household",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                schema: "MasterData",
                table: "Household",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ModifiedBy",
                schema: "MasterData",
                table: "Household",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ModifiedOn",
                schema: "MasterData",
                table: "Household",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "Version",
                schema: "MasterData",
                table: "Household",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CreateBy",
                schema: "MasterData",
                table: "Headsman",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedOn",
                schema: "MasterData",
                table: "Headsman",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                schema: "MasterData",
                table: "Headsman",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ModifiedBy",
                schema: "MasterData",
                table: "Headsman",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ModifiedOn",
                schema: "MasterData",
                table: "Headsman",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "Version",
                schema: "MasterData",
                table: "Headsman",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CreateBy",
                schema: "MasterData",
                table: "CommunityMember",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedOn",
                schema: "MasterData",
                table: "CommunityMember",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                schema: "MasterData",
                table: "CommunityMember",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ModifiedBy",
                schema: "MasterData",
                table: "CommunityMember",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ModifiedOn",
                schema: "MasterData",
                table: "CommunityMember",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "Version",
                schema: "MasterData",
                table: "CommunityMember",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CreateBy",
                schema: "MasterData",
                table: "Chief",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedOn",
                schema: "MasterData",
                table: "Chief",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                schema: "MasterData",
                table: "Chief",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "ModifiedBy",
                schema: "MasterData",
                table: "Chief",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ModifiedOn",
                schema: "MasterData",
                table: "Chief",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "Version",
                schema: "MasterData",
                table: "Chief",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreateBy",
                schema: "MasterData",
                table: "Village");

            migrationBuilder.DropColumn(
                name: "CreatedOn",
                schema: "MasterData",
                table: "Village");

            migrationBuilder.DropColumn(
                name: "IsActive",
                schema: "MasterData",
                table: "Village");

            migrationBuilder.DropColumn(
                name: "ModifiedBy",
                schema: "MasterData",
                table: "Village");

            migrationBuilder.DropColumn(
                name: "ModifiedOn",
                schema: "MasterData",
                table: "Village");

            migrationBuilder.DropColumn(
                name: "Version",
                schema: "MasterData",
                table: "Village");

            migrationBuilder.DropColumn(
                name: "CreateBy",
                schema: "MasterData",
                table: "TraditionalCouncilOffice");

            migrationBuilder.DropColumn(
                name: "CreatedOn",
                schema: "MasterData",
                table: "TraditionalCouncilOffice");

            migrationBuilder.DropColumn(
                name: "IsActive",
                schema: "MasterData",
                table: "TraditionalCouncilOffice");

            migrationBuilder.DropColumn(
                name: "ModifiedBy",
                schema: "MasterData",
                table: "TraditionalCouncilOffice");

            migrationBuilder.DropColumn(
                name: "ModifiedOn",
                schema: "MasterData",
                table: "TraditionalCouncilOffice");

            migrationBuilder.DropColumn(
                name: "Version",
                schema: "MasterData",
                table: "TraditionalCouncilOffice");

            migrationBuilder.DropColumn(
                name: "CreateBy",
                schema: "MasterData",
                table: "Household");

            migrationBuilder.DropColumn(
                name: "CreatedOn",
                schema: "MasterData",
                table: "Household");

            migrationBuilder.DropColumn(
                name: "IsActive",
                schema: "MasterData",
                table: "Household");

            migrationBuilder.DropColumn(
                name: "ModifiedBy",
                schema: "MasterData",
                table: "Household");

            migrationBuilder.DropColumn(
                name: "ModifiedOn",
                schema: "MasterData",
                table: "Household");

            migrationBuilder.DropColumn(
                name: "Version",
                schema: "MasterData",
                table: "Household");

            migrationBuilder.DropColumn(
                name: "CreateBy",
                schema: "MasterData",
                table: "Headsman");

            migrationBuilder.DropColumn(
                name: "CreatedOn",
                schema: "MasterData",
                table: "Headsman");

            migrationBuilder.DropColumn(
                name: "IsActive",
                schema: "MasterData",
                table: "Headsman");

            migrationBuilder.DropColumn(
                name: "ModifiedBy",
                schema: "MasterData",
                table: "Headsman");

            migrationBuilder.DropColumn(
                name: "ModifiedOn",
                schema: "MasterData",
                table: "Headsman");

            migrationBuilder.DropColumn(
                name: "Version",
                schema: "MasterData",
                table: "Headsman");

            migrationBuilder.DropColumn(
                name: "CreateBy",
                schema: "MasterData",
                table: "CommunityMember");

            migrationBuilder.DropColumn(
                name: "CreatedOn",
                schema: "MasterData",
                table: "CommunityMember");

            migrationBuilder.DropColumn(
                name: "IsActive",
                schema: "MasterData",
                table: "CommunityMember");

            migrationBuilder.DropColumn(
                name: "ModifiedBy",
                schema: "MasterData",
                table: "CommunityMember");

            migrationBuilder.DropColumn(
                name: "ModifiedOn",
                schema: "MasterData",
                table: "CommunityMember");

            migrationBuilder.DropColumn(
                name: "Version",
                schema: "MasterData",
                table: "CommunityMember");

            migrationBuilder.DropColumn(
                name: "CreateBy",
                schema: "MasterData",
                table: "Chief");

            migrationBuilder.DropColumn(
                name: "CreatedOn",
                schema: "MasterData",
                table: "Chief");

            migrationBuilder.DropColumn(
                name: "IsActive",
                schema: "MasterData",
                table: "Chief");

            migrationBuilder.DropColumn(
                name: "ModifiedBy",
                schema: "MasterData",
                table: "Chief");

            migrationBuilder.DropColumn(
                name: "ModifiedOn",
                schema: "MasterData",
                table: "Chief");

            migrationBuilder.DropColumn(
                name: "Version",
                schema: "MasterData",
                table: "Chief");
        }
    }
}
