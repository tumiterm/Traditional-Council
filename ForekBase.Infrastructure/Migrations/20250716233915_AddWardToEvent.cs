using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddWardToEvent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "WardId",
                schema: "Events",
                table: "CulturalEvents",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CulturalEvents_WardId",
                schema: "Events",
                table: "CulturalEvents",
                column: "WardId");

            migrationBuilder.AddForeignKey(
                name: "FK_CulturalEvents_Ward_WardId",
                schema: "Events",
                table: "CulturalEvents",
                column: "WardId",
                principalSchema: "Location",
                principalTable: "Ward",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CulturalEvents_Ward_WardId",
                schema: "Events",
                table: "CulturalEvents");

            migrationBuilder.DropIndex(
                name: "IX_CulturalEvents_WardId",
                schema: "Events",
                table: "CulturalEvents");

            migrationBuilder.DropColumn(
                name: "WardId",
                schema: "Events",
                table: "CulturalEvents");
        }
    }
}
