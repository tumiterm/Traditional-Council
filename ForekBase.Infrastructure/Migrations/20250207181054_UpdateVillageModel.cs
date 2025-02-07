using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateVillageModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Village_Chief_ChiefId",
                schema: "MasterData",
                table: "Village");

            migrationBuilder.AlterColumn<Guid>(
                name: "ChiefId",
                schema: "MasterData",
                table: "Village",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "HeadsmanId",
                schema: "MasterData",
                table: "Village",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<int>(
                name: "Title",
                schema: "MasterData",
                table: "Chief",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddForeignKey(
                name: "FK_Village_Chief_ChiefId",
                schema: "MasterData",
                table: "Village",
                column: "ChiefId",
                principalSchema: "MasterData",
                principalTable: "Chief",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Village_Chief_ChiefId",
                schema: "MasterData",
                table: "Village");

            migrationBuilder.DropColumn(
                name: "HeadsmanId",
                schema: "MasterData",
                table: "Village");

            migrationBuilder.DropColumn(
                name: "Title",
                schema: "MasterData",
                table: "Chief");

            migrationBuilder.AlterColumn<Guid>(
                name: "ChiefId",
                schema: "MasterData",
                table: "Village",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddForeignKey(
                name: "FK_Village_Chief_ChiefId",
                schema: "MasterData",
                table: "Village",
                column: "ChiefId",
                principalSchema: "MasterData",
                principalTable: "Chief",
                principalColumn: "Id");
        }
    }
}
