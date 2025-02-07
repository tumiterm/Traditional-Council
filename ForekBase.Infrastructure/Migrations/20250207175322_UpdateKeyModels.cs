using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateKeyModels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "CreateBy",
                schema: "MasterData",
                table: "Village",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "VillageId",
                schema: "MasterData",
                table: "Village",
                newName: "Id");

            migrationBuilder.RenameColumn(
                name: "CreateBy",
                schema: "MasterData",
                table: "TraditionalCouncilOffice",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "CreateBy",
                schema: "Test",
                table: "Survey",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "CreateBy",
                schema: "Test",
                table: "Question",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "CreateBy",
                schema: "MasterData",
                table: "Household",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "CreateBy",
                schema: "MasterData",
                table: "Headsman",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "CreateBy",
                schema: "MasterData",
                table: "CommunityMember",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "CreateBy",
                schema: "MasterData",
                table: "Chief",
                newName: "CreatedBy");

            migrationBuilder.RenameColumn(
                name: "CreateBy",
                table: "Answer",
                newName: "CreatedBy");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                schema: "MasterData",
                table: "Village",
                newName: "CreateBy");

            migrationBuilder.RenameColumn(
                name: "Id",
                schema: "MasterData",
                table: "Village",
                newName: "VillageId");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                schema: "MasterData",
                table: "TraditionalCouncilOffice",
                newName: "CreateBy");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                schema: "Test",
                table: "Survey",
                newName: "CreateBy");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                schema: "Test",
                table: "Question",
                newName: "CreateBy");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                schema: "MasterData",
                table: "Household",
                newName: "CreateBy");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                schema: "MasterData",
                table: "Headsman",
                newName: "CreateBy");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                schema: "MasterData",
                table: "CommunityMember",
                newName: "CreateBy");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                schema: "MasterData",
                table: "Chief",
                newName: "CreateBy");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                table: "Answer",
                newName: "CreateBy");
        }
    }
}
