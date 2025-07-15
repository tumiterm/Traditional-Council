using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnhanceModel2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Area",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WardId",
                schema: "MasterData",
                table: "Members",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_Members_WardId",
                schema: "MasterData",
                table: "Members",
                column: "WardId");

            migrationBuilder.AddForeignKey(
                name: "FK_Members_Ward_WardId",
                schema: "MasterData",
                table: "Members",
                column: "WardId",
                principalSchema: "Location",
                principalTable: "Ward",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Members_Ward_WardId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropIndex(
                name: "IX_Members_WardId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "Area",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.DropColumn(
                name: "WardId",
                schema: "MasterData",
                table: "Members");
        }
    }
}
