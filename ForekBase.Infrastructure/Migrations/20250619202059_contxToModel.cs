using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class contxToModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ContactId",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Name",
                schema: "Correspondence",
                table: "Contacts",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TraditionalCouncil_ContactId",
                schema: "MasterData",
                table: "TraditionalCouncil",
                column: "ContactId");

            migrationBuilder.AddForeignKey(
                name: "FK_TraditionalCouncil_Contacts_ContactId",
                schema: "MasterData",
                table: "TraditionalCouncil",
                column: "ContactId",
                principalSchema: "Correspondence",
                principalTable: "Contacts",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TraditionalCouncil_Contacts_ContactId",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.DropIndex(
                name: "IX_TraditionalCouncil_ContactId",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.DropColumn(
                name: "ContactId",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.DropColumn(
                name: "Name",
                schema: "Correspondence",
                table: "Contacts");
        }
    }
}
