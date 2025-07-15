using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class VillSC : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProjectSubcontractors_ServiceProviders_ServiceProvidersId",
                table: "ProjectSubcontractors");

            migrationBuilder.DropForeignKey(
                name: "FK_Villages_Headsman_HeadsmanId",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.DropIndex(
                name: "IX_Villages_HeadsmanId",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.DropIndex(
                name: "IX_ProjectSubcontractors_ServiceProvidersId",
                table: "ProjectSubcontractors");

            migrationBuilder.DropColumn(
                name: "HeadsmanId",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.DropColumn(
                name: "ServiceProvidersId",
                table: "ProjectSubcontractors");

            migrationBuilder.CreateIndex(
                name: "IX_Villages_HeadsmenId",
                schema: "MasterData",
                table: "Villages",
                column: "HeadsmenId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectSubcontractors_ServiceProviderId",
                table: "ProjectSubcontractors",
                column: "ServiceProviderId");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectSubcontractors_ServiceProviders_ServiceProviderId",
                table: "ProjectSubcontractors",
                column: "ServiceProviderId",
                principalTable: "ServiceProviders",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Villages_Headsman_HeadsmenId",
                schema: "MasterData",
                table: "Villages",
                column: "HeadsmenId",
                principalSchema: "MasterData",
                principalTable: "Headsman",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProjectSubcontractors_ServiceProviders_ServiceProviderId",
                table: "ProjectSubcontractors");

            migrationBuilder.DropForeignKey(
                name: "FK_Villages_Headsman_HeadsmenId",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.DropIndex(
                name: "IX_Villages_HeadsmenId",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.DropIndex(
                name: "IX_ProjectSubcontractors_ServiceProviderId",
                table: "ProjectSubcontractors");

            migrationBuilder.AddColumn<Guid>(
                name: "HeadsmanId",
                schema: "MasterData",
                table: "Villages",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ServiceProvidersId",
                table: "ProjectSubcontractors",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Villages_HeadsmanId",
                schema: "MasterData",
                table: "Villages",
                column: "HeadsmanId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectSubcontractors_ServiceProvidersId",
                table: "ProjectSubcontractors",
                column: "ServiceProvidersId");

            migrationBuilder.AddForeignKey(
                name: "FK_ProjectSubcontractors_ServiceProviders_ServiceProvidersId",
                table: "ProjectSubcontractors",
                column: "ServiceProvidersId",
                principalTable: "ServiceProviders",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Villages_Headsman_HeadsmanId",
                schema: "MasterData",
                table: "Villages",
                column: "HeadsmanId",
                principalSchema: "MasterData",
                principalTable: "Headsman",
                principalColumn: "Id");
        }
    }
}
