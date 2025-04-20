using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddColumnsToTradCounciles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AddressId",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<DateTime>(
                name: "EstablishedDate",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "Region",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TraditionalCouncil_AddressId",
                schema: "MasterData",
                table: "TraditionalCouncil",
                column: "AddressId");

            migrationBuilder.AddForeignKey(
                name: "FK_TraditionalCouncil_addresses_AddressId",
                schema: "MasterData",
                table: "TraditionalCouncil",
                column: "AddressId",
                principalTable: "addresses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TraditionalCouncil_addresses_AddressId",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.DropIndex(
                name: "IX_TraditionalCouncil_AddressId",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.DropColumn(
                name: "AddressId",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.DropColumn(
                name: "EstablishedDate",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.DropColumn(
                name: "Region",
                schema: "MasterData",
                table: "TraditionalCouncil");
        }
    }
}
