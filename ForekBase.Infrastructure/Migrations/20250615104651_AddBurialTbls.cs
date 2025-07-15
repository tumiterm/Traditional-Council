using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBurialTbls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "VillageBurial");

            migrationBuilder.AddColumn<bool>(
                name: "IsDeceased",
                schema: "MasterData",
                table: "Members",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "Cemetery",
                schema: "VillageBurial",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LocationDescription = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SizeSqMeters = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PlotsAllocated = table.Column<int>(type: "int", nullable: false),
                    CemeteryType = table.Column<int>(type: "int", nullable: false),
                    EstablishedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsRegisteredWithMunicipality = table.Column<bool>(type: "bit", nullable: false),
                    ContactPerson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ContactNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    BurialFee = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Remarks = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    TotalCapacity = table.Column<int>(type: "int", nullable: false),
                    VillageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Version = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cemetery", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Cemetery_Villages_VillageId",
                        column: x => x.VillageId,
                        principalSchema: "MasterData",
                        principalTable: "Villages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DeathReport",
                schema: "VillageBurial",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CommunityMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DateOfDeath = table.Column<DateTime>(type: "datetime2", nullable: false),
                    BurialPreference = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeathReport", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DeathReport_Members_CommunityMemberId",
                        column: x => x.CommunityMemberId,
                        principalSchema: "MasterData",
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BurialSite",
                schema: "VillageBurial",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CemeteryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlotNumber = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    BurialPlotStatus = table.Column<int>(type: "int", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Section = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Version = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BurialSite", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BurialSite_Cemetery_CemeteryId",
                        column: x => x.CemeteryId,
                        principalSchema: "VillageBurial",
                        principalTable: "Cemetery",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "YardBurialApproval",
                schema: "VillageBurial",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DeathReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApprovalStatus = table.Column<int>(type: "int", nullable: false),
                    Comments = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProcessedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YardBurialApproval", x => x.Id);
                    table.ForeignKey(
                        name: "FK_YardBurialApproval_DeathReport_DeathReportId",
                        column: x => x.DeathReportId,
                        principalSchema: "VillageBurial",
                        principalTable: "DeathReport",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BurialRecord",
                schema: "VillageBurial",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DeathReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BurialSiteId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    BurialDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CeremonyDetails = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    BurialType = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BurialRecord", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BurialRecord_BurialSite_BurialSiteId",
                        column: x => x.BurialSiteId,
                        principalSchema: "VillageBurial",
                        principalTable: "BurialSite",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_BurialRecord_DeathReport_DeathReportId",
                        column: x => x.DeathReportId,
                        principalSchema: "VillageBurial",
                        principalTable: "DeathReport",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BurialRecord_BurialSiteId",
                schema: "VillageBurial",
                table: "BurialRecord",
                column: "BurialSiteId",
                unique: true,
                filter: "[BurialSiteId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BurialRecord_DeathReportId",
                schema: "VillageBurial",
                table: "BurialRecord",
                column: "DeathReportId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BurialSite_CemeteryId_PlotNumber",
                schema: "VillageBurial",
                table: "BurialSite",
                columns: new[] { "CemeteryId", "PlotNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Cemetery_VillageId",
                schema: "VillageBurial",
                table: "Cemetery",
                column: "VillageId");

            migrationBuilder.CreateIndex(
                name: "IX_DeathReport_CommunityMemberId",
                schema: "VillageBurial",
                table: "DeathReport",
                column: "CommunityMemberId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_YardBurialApproval_DeathReportId",
                schema: "VillageBurial",
                table: "YardBurialApproval",
                column: "DeathReportId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BurialRecord",
                schema: "VillageBurial");

            migrationBuilder.DropTable(
                name: "YardBurialApproval",
                schema: "VillageBurial");

            migrationBuilder.DropTable(
                name: "BurialSite",
                schema: "VillageBurial");

            migrationBuilder.DropTable(
                name: "DeathReport",
                schema: "VillageBurial");

            migrationBuilder.DropTable(
                name: "Cemetery",
                schema: "VillageBurial");

            migrationBuilder.DropColumn(
                name: "IsDeceased",
                schema: "MasterData",
                table: "Members");
        }
    }
}
