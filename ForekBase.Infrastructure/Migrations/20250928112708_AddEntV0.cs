using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddEntV0 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "Authentication",
                table: "UserAccount",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxAllowedUsers",
                schema: "Authentication",
                table: "ProductKey",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_UserAccount_TenantId",
                schema: "Authentication",
                table: "UserAccount",
                column: "TenantId");

            migrationBuilder.AddForeignKey(
                name: "FK_UserAccount_Tenant_TenantId",
                schema: "Authentication",
                table: "UserAccount",
                column: "TenantId",
                principalSchema: "Authentication",
                principalTable: "Tenant",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserAccount_Tenant_TenantId",
                schema: "Authentication",
                table: "UserAccount");

            migrationBuilder.DropIndex(
                name: "IX_UserAccount_TenantId",
                schema: "Authentication",
                table: "UserAccount");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "Authentication",
                table: "UserAccount");

            migrationBuilder.DropColumn(
                name: "MaxAllowedUsers",
                schema: "Authentication",
                table: "ProductKey");
        }
    }
}
