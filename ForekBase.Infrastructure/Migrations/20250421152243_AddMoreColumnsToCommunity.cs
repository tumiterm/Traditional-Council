using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMoreColumnsToCommunity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IDNumber",
                schema: "MasterData",
                table: "Members",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDisabled",
                schema: "MasterData",
                table: "Members",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsEmployed",
                schema: "MasterData",
                table: "Members",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Occupation",
                schema: "MasterData",
                table: "Members",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "QualificationId",
                schema: "MasterData",
                table: "Members",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<int>(
                name: "Title",
                schema: "MasterData",
                table: "Members",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Members_QualificationId",
                schema: "MasterData",
                table: "Members",
                column: "QualificationId");

            migrationBuilder.AddForeignKey(
                name: "FK_Members_Qualifications_QualificationId",
                schema: "MasterData",
                table: "Members",
                column: "QualificationId",
                principalSchema: "MasterData",
                principalTable: "Qualifications",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Members_Qualifications_QualificationId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropIndex(
                name: "IX_Members_QualificationId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "IDNumber",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "IsDisabled",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "IsEmployed",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "Occupation",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "QualificationId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "Title",
                schema: "MasterData",
                table: "Members");
        }
    }
}
