using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnhanceSH : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BankingConfirmationLetter",
                schema: "Trading",
                table: "SpazaHawker",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CIPCDocument",
                schema: "Trading",
                table: "SpazaHawker",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LeaseAgreementOrDeed",
                schema: "Trading",
                table: "SpazaHawker",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StandErfNumber",
                schema: "Trading",
                table: "SpazaHawker",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                schema: "Trading",
                table: "SpazaHawker",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "TaxClearance",
                schema: "Trading",
                table: "SpazaHawker",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WardId",
                schema: "Trading",
                table: "SpazaHawker",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SpazaHawker_WardId",
                schema: "Trading",
                table: "SpazaHawker",
                column: "WardId");

            migrationBuilder.AddForeignKey(
                name: "FK_SpazaHawker_Ward_WardId",
                schema: "Trading",
                table: "SpazaHawker",
                column: "WardId",
                principalSchema: "Location",
                principalTable: "Ward",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SpazaHawker_Ward_WardId",
                schema: "Trading",
                table: "SpazaHawker");

            migrationBuilder.DropIndex(
                name: "IX_SpazaHawker_WardId",
                schema: "Trading",
                table: "SpazaHawker");

            migrationBuilder.DropColumn(
                name: "BankingConfirmationLetter",
                schema: "Trading",
                table: "SpazaHawker");

            migrationBuilder.DropColumn(
                name: "CIPCDocument",
                schema: "Trading",
                table: "SpazaHawker");

            migrationBuilder.DropColumn(
                name: "LeaseAgreementOrDeed",
                schema: "Trading",
                table: "SpazaHawker");

            migrationBuilder.DropColumn(
                name: "StandErfNumber",
                schema: "Trading",
                table: "SpazaHawker");

            migrationBuilder.DropColumn(
                name: "Status",
                schema: "Trading",
                table: "SpazaHawker");

            migrationBuilder.DropColumn(
                name: "TaxClearance",
                schema: "Trading",
                table: "SpazaHawker");

            migrationBuilder.DropColumn(
                name: "WardId",
                schema: "Trading",
                table: "SpazaHawker");
        }
    }
}
