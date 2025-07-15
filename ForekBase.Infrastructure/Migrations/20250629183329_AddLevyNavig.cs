using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddLevyNavig : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "LevyId",
                schema: "Finance",
                table: "Payment",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payment_LevyId",
                schema: "Finance",
                table: "Payment",
                column: "LevyId");

            migrationBuilder.AddForeignKey(
                name: "FK_Payment_Levy_LevyId",
                schema: "Finance",
                table: "Payment",
                column: "LevyId",
                principalSchema: "Finance",
                principalTable: "Levy",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Payment_Levy_LevyId",
                schema: "Finance",
                table: "Payment");

            migrationBuilder.DropIndex(
                name: "IX_Payment_LevyId",
                schema: "Finance",
                table: "Payment");

            migrationBuilder.DropColumn(
                name: "LevyId",
                schema: "Finance",
                table: "Payment");
        }
    }
}
