using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnrichBeneficiary2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Address",
                schema: "MasterData",
                table: "Beneficiaries");

            migrationBuilder.DropColumn(
                name: "ContactNumber",
                schema: "MasterData",
                table: "Beneficiaries");

            migrationBuilder.DropColumn(
                name: "Email",
                schema: "MasterData",
                table: "Beneficiaries");

            migrationBuilder.AddColumn<Guid>(
                name: "AddressId",
                schema: "MasterData",
                table: "Beneficiaries",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ContactId",
                schema: "MasterData",
                table: "Beneficiaries",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Beneficiaries_AddressId",
                schema: "MasterData",
                table: "Beneficiaries",
                column: "AddressId");

            migrationBuilder.CreateIndex(
                name: "IX_Beneficiaries_ContactId",
                schema: "MasterData",
                table: "Beneficiaries",
                column: "ContactId");

            migrationBuilder.AddForeignKey(
                name: "FK_Beneficiaries_Addresses_AddressId",
                schema: "MasterData",
                table: "Beneficiaries",
                column: "AddressId",
                principalSchema: "Location",
                principalTable: "Addresses",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Beneficiaries_Contacts_ContactId",
                schema: "MasterData",
                table: "Beneficiaries",
                column: "ContactId",
                principalSchema: "Correspondence",
                principalTable: "Contacts",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Beneficiaries_Addresses_AddressId",
                schema: "MasterData",
                table: "Beneficiaries");

            migrationBuilder.DropForeignKey(
                name: "FK_Beneficiaries_Contacts_ContactId",
                schema: "MasterData",
                table: "Beneficiaries");

            migrationBuilder.DropIndex(
                name: "IX_Beneficiaries_AddressId",
                schema: "MasterData",
                table: "Beneficiaries");

            migrationBuilder.DropIndex(
                name: "IX_Beneficiaries_ContactId",
                schema: "MasterData",
                table: "Beneficiaries");

            migrationBuilder.DropColumn(
                name: "AddressId",
                schema: "MasterData",
                table: "Beneficiaries");

            migrationBuilder.DropColumn(
                name: "ContactId",
                schema: "MasterData",
                table: "Beneficiaries");

            migrationBuilder.AddColumn<string>(
                name: "Address",
                schema: "MasterData",
                table: "Beneficiaries",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactNumber",
                schema: "MasterData",
                table: "Beneficiaries",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Email",
                schema: "MasterData",
                table: "Beneficiaries",
                type: "nvarchar(254)",
                maxLength: 254,
                nullable: true);
        }
    }
}
