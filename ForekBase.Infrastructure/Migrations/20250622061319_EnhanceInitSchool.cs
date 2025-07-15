using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnhanceInitSchool : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "MunicipalityId",
                schema: "Tribal",
                table: "InitiationSchool",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PracticeNumber",
                schema: "Tribal",
                table: "InitiationSchool",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "RegistrationFee",
                schema: "Tribal",
                table: "InitiationSchool",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateIndex(
                name: "IX_InitiationSchool_MunicipalityId",
                schema: "Tribal",
                table: "InitiationSchool",
                column: "MunicipalityId");

            migrationBuilder.AddForeignKey(
                name: "FK_InitiationSchool_Municipality_MunicipalityId",
                schema: "Tribal",
                table: "InitiationSchool",
                column: "MunicipalityId",
                principalSchema: "Location",
                principalTable: "Municipality",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InitiationSchool_Municipality_MunicipalityId",
                schema: "Tribal",
                table: "InitiationSchool");

            migrationBuilder.DropIndex(
                name: "IX_InitiationSchool_MunicipalityId",
                schema: "Tribal",
                table: "InitiationSchool");

            migrationBuilder.DropColumn(
                name: "MunicipalityId",
                schema: "Tribal",
                table: "InitiationSchool");

            migrationBuilder.DropColumn(
                name: "PracticeNumber",
                schema: "Tribal",
                table: "InitiationSchool");

            migrationBuilder.DropColumn(
                name: "RegistrationFee",
                schema: "Tribal",
                table: "InitiationSchool");
        }
    }
}
