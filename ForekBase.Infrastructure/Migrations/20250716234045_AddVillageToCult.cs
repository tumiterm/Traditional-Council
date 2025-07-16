using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddVillageToCult : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "VillageId",
                schema: "Events",
                table: "CulturalEvents",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CulturalEvents_VillageId",
                schema: "Events",
                table: "CulturalEvents",
                column: "VillageId");

            migrationBuilder.AddForeignKey(
                name: "FK_CulturalEvents_Villages_VillageId",
                schema: "Events",
                table: "CulturalEvents",
                column: "VillageId",
                principalSchema: "MasterData",
                principalTable: "Villages",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CulturalEvents_Villages_VillageId",
                schema: "Events",
                table: "CulturalEvents");

            migrationBuilder.DropIndex(
                name: "IX_CulturalEvents_VillageId",
                schema: "Events",
                table: "CulturalEvents");

            migrationBuilder.DropColumn(
                name: "VillageId",
                schema: "Events",
                table: "CulturalEvents");
        }
    }
}
