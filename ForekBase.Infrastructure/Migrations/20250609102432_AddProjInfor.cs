using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProjInfor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_opportunities_Project_ProjectId",
                table: "opportunities");

            migrationBuilder.AddColumn<Guid>(
                name: "ProjectId1",
                table: "opportunities",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProjectSubcontractorId",
                table: "opportunities",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ProjectSubcontractors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceProviderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceProvidersId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TypeOfWork = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NumberOfPeopleToHire = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectSubcontractors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectSubcontractors_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Project",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProjectSubcontractors_ServiceProviders_ServiceProvidersId",
                        column: x => x.ServiceProvidersId,
                        principalTable: "ServiceProviders",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_opportunities_ProjectId1",
                table: "opportunities",
                column: "ProjectId1");

            migrationBuilder.CreateIndex(
                name: "IX_opportunities_ProjectSubcontractorId",
                table: "opportunities",
                column: "ProjectSubcontractorId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectSubcontractors_ProjectId",
                table: "ProjectSubcontractors",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectSubcontractors_ServiceProvidersId",
                table: "ProjectSubcontractors",
                column: "ServiceProvidersId");

            migrationBuilder.AddForeignKey(
                name: "FK_opportunities_ProjectSubcontractors_ProjectSubcontractorId",
                table: "opportunities",
                column: "ProjectSubcontractorId",
                principalTable: "ProjectSubcontractors",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_opportunities_Project_ProjectId",
                table: "opportunities",
                column: "ProjectId",
                principalTable: "Project",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_opportunities_Project_ProjectId1",
                table: "opportunities",
                column: "ProjectId1",
                principalTable: "Project",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_opportunities_ProjectSubcontractors_ProjectSubcontractorId",
                table: "opportunities");

            migrationBuilder.DropForeignKey(
                name: "FK_opportunities_Project_ProjectId",
                table: "opportunities");

            migrationBuilder.DropForeignKey(
                name: "FK_opportunities_Project_ProjectId1",
                table: "opportunities");

            migrationBuilder.DropTable(
                name: "ProjectSubcontractors");

            migrationBuilder.DropIndex(
                name: "IX_opportunities_ProjectId1",
                table: "opportunities");

            migrationBuilder.DropIndex(
                name: "IX_opportunities_ProjectSubcontractorId",
                table: "opportunities");

            migrationBuilder.DropColumn(
                name: "ProjectId1",
                table: "opportunities");

            migrationBuilder.DropColumn(
                name: "ProjectSubcontractorId",
                table: "opportunities");

            migrationBuilder.AddForeignKey(
                name: "FK_opportunities_Project_ProjectId",
                table: "opportunities",
                column: "ProjectId",
                principalTable: "Project",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
