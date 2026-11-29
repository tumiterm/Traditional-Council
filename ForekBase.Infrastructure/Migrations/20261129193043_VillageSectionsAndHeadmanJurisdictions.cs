using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class VillageSectionsAndHeadmanJurisdictions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "VillageSection",
                schema: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VillageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SectionType = table.Column<int>(type: "int", nullable: false),
                    SectionName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VillageSection", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VillageSection_Villages_VillageId",
                        column: x => x.VillageId,
                        principalSchema: "MasterData",
                        principalTable: "Villages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HeadmanJurisdiction",
                schema: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HeadsmanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VillageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VillageSectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AssignedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HeadmanJurisdiction", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HeadmanJurisdiction_Headsman_HeadsmanId",
                        column: x => x.HeadsmanId,
                        principalSchema: "MasterData",
                        principalTable: "Headsman",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_HeadmanJurisdiction_VillageSection_VillageSectionId",
                        column: x => x.VillageSectionId,
                        principalSchema: "MasterData",
                        principalTable: "VillageSection",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_HeadmanJurisdiction_Villages_VillageId",
                        column: x => x.VillageId,
                        principalSchema: "MasterData",
                        principalTable: "Villages",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_HeadmanJurisdiction_HeadsmanId_VillageId_VillageSectionId",
                schema: "MasterData",
                table: "HeadmanJurisdiction",
                columns: new[] { "HeadsmanId", "VillageId", "VillageSectionId" },
                unique: true,
                filter: "[VillageSectionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_HeadmanJurisdiction_TenantId",
                schema: "MasterData",
                table: "HeadmanJurisdiction",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_HeadmanJurisdiction_VillageId_VillageSectionId",
                schema: "MasterData",
                table: "HeadmanJurisdiction",
                columns: new[] { "VillageId", "VillageSectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_HeadmanJurisdiction_VillageSectionId",
                schema: "MasterData",
                table: "HeadmanJurisdiction",
                column: "VillageSectionId");

            migrationBuilder.CreateIndex(
                name: "IX_VillageSection_TenantId",
                schema: "MasterData",
                table: "VillageSection",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_VillageSection_VillageId_Name",
                schema: "MasterData",
                table: "VillageSection",
                columns: new[] { "VillageId", "Name" },
                unique: true,
                filter: "[Name] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HeadmanJurisdiction",
                schema: "MasterData");

            migrationBuilder.DropTable(
                name: "VillageSection",
                schema: "MasterData");
        }
    }
}
