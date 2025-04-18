using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnhanceChiefAndTraditionalMember : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AddressId",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "AppointmentDate",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<Guid>(
                name: "ContactDetailsId",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Position",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Biography",
                schema: "MasterData",
                table: "Chief",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembers_AddressId",
                schema: "MasterData",
                table: "CouncilMembers",
                column: "AddressId");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembers_ContactDetailsId",
                schema: "MasterData",
                table: "CouncilMembers",
                column: "ContactDetailsId");

            migrationBuilder.AddForeignKey(
                name: "FK_CouncilMembers_Contacts_ContactDetailsId",
                schema: "MasterData",
                table: "CouncilMembers",
                column: "ContactDetailsId",
                principalSchema: "MasterData",
                principalTable: "Contacts",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CouncilMembers_addresses_AddressId",
                schema: "MasterData",
                table: "CouncilMembers",
                column: "AddressId",
                principalTable: "addresses",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CouncilMembers_Contacts_ContactDetailsId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropForeignKey(
                name: "FK_CouncilMembers_addresses_AddressId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropIndex(
                name: "IX_CouncilMembers_AddressId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropIndex(
                name: "IX_CouncilMembers_ContactDetailsId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropColumn(
                name: "AddressId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropColumn(
                name: "AppointmentDate",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropColumn(
                name: "ContactDetailsId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropColumn(
                name: "Notes",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropColumn(
                name: "Position",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropColumn(
                name: "Biography",
                schema: "MasterData",
                table: "Chief");
        }
    }
}
