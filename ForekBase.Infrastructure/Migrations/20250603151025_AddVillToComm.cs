using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddVillToComm : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "VillageId",
                schema: "MasterData",
                table: "Members",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_Members_VillageId",
                schema: "MasterData",
                table: "Members",
                column: "VillageId");

            migrationBuilder.AddForeignKey(
                name: "FK_Members_Villages_VillageId",
                schema: "MasterData",
                table: "Members",
                column: "VillageId",
                principalSchema: "MasterData",
                principalTable: "Villages",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Members_Villages_VillageId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropIndex(
                name: "IX_Members_VillageId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "VillageId",
                schema: "MasterData",
                table: "Members");
        }
    }
}
