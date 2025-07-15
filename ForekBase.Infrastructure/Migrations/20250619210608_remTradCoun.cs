using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class remTradCoun : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TraditionalCouncil_ChiefId",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.DropColumn(
                name: "TribalAuthorityId",
                schema: "MasterData",
                table: "Chief");

            migrationBuilder.CreateIndex(
                name: "IX_TraditionalCouncil_ChiefId",
                schema: "MasterData",
                table: "TraditionalCouncil",
                column: "ChiefId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TraditionalCouncil_ChiefId",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.AddColumn<Guid>(
                name: "TribalAuthorityId",
                schema: "MasterData",
                table: "Chief",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_TraditionalCouncil_ChiefId",
                schema: "MasterData",
                table: "TraditionalCouncil",
                column: "ChiefId",
                unique: true);
        }
    }
}
