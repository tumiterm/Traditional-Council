using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FixIss : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DeathReport_ServiceProviders_ServiceProvidersId",
                schema: "VillageBurial",
                table: "DeathReport");

            migrationBuilder.DropIndex(
                name: "IX_DeathReport_ServiceProvidersId",
                schema: "VillageBurial",
                table: "DeathReport");

            migrationBuilder.DropColumn(
                name: "BurialPreference",
                schema: "VillageBurial",
                table: "DeathReport");

            migrationBuilder.DropColumn(
                name: "ServiceProvidersId",
                schema: "VillageBurial",
                table: "DeathReport");

            migrationBuilder.AddColumn<int>(
                name: "BurialPreference",
                schema: "VillageBurial",
                table: "BurialRecord",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "ServiceProvidersId",
                schema: "VillageBurial",
                table: "BurialRecord",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_BurialRecord_ServiceProvidersId",
                schema: "VillageBurial",
                table: "BurialRecord",
                column: "ServiceProvidersId");

            migrationBuilder.AddForeignKey(
                name: "FK_BurialRecord_ServiceProviders_ServiceProvidersId",
                schema: "VillageBurial",
                table: "BurialRecord",
                column: "ServiceProvidersId",
                principalTable: "ServiceProviders",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BurialRecord_ServiceProviders_ServiceProvidersId",
                schema: "VillageBurial",
                table: "BurialRecord");

            migrationBuilder.DropIndex(
                name: "IX_BurialRecord_ServiceProvidersId",
                schema: "VillageBurial",
                table: "BurialRecord");

            migrationBuilder.DropColumn(
                name: "BurialPreference",
                schema: "VillageBurial",
                table: "BurialRecord");

            migrationBuilder.DropColumn(
                name: "ServiceProvidersId",
                schema: "VillageBurial",
                table: "BurialRecord");

            migrationBuilder.AddColumn<int>(
                name: "BurialPreference",
                schema: "VillageBurial",
                table: "DeathReport",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "ServiceProvidersId",
                schema: "VillageBurial",
                table: "DeathReport",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_DeathReport_ServiceProvidersId",
                schema: "VillageBurial",
                table: "DeathReport",
                column: "ServiceProvidersId");

            migrationBuilder.AddForeignKey(
                name: "FK_DeathReport_ServiceProviders_ServiceProvidersId",
                schema: "VillageBurial",
                table: "DeathReport",
                column: "ServiceProvidersId",
                principalTable: "ServiceProviders",
                principalColumn: "Id");
        }
    }
}
