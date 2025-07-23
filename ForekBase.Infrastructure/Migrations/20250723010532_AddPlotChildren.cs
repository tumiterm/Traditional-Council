using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPlotChildren : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Plot_Members_OwnerId",
                schema: "VillagePlot",
                table: "Plot");

            migrationBuilder.RenameColumn(
                name: "OwnerId",
                schema: "VillagePlot",
                table: "Plot",
                newName: "WardId");

            migrationBuilder.RenameIndex(
                name: "IX_Plot_OwnerId",
                schema: "VillagePlot",
                table: "Plot",
                newName: "IX_Plot_WardId");

            migrationBuilder.AlterColumn<int>(
                name: "DocumentType",
                schema: "VillagePlot",
                table: "PlotDocument",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CommunityMemberId",
                schema: "VillagePlot",
                table: "Plot",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "MunicipalityId",
                schema: "MasterData",
                table: "Members",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PlotHistory",
                schema: "VillagePlot",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlotId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    WardId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VillageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Size = table.Column<double>(type: "float", nullable: true),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChangeReason = table.Column<string>(type: "nvarchar(max)", nullable: true),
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
                    table.PrimaryKey("PK_PlotHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlotHistory_Members_OwnerId",
                        column: x => x.OwnerId,
                        principalSchema: "MasterData",
                        principalTable: "Members",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PlotHistory_Plot_PlotId",
                        column: x => x.PlotId,
                        principalSchema: "VillagePlot",
                        principalTable: "Plot",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PlotOccupant",
                schema: "VillagePlot",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlotId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CommunityMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsPrimaryOccupant = table.Column<bool>(type: "bit", nullable: false),
                    Role = table.Column<int>(type: "int", nullable: false),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: true),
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
                    table.PrimaryKey("PK_PlotOccupant", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlotOccupant_Members_CommunityMemberId",
                        column: x => x.CommunityMemberId,
                        principalSchema: "MasterData",
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PlotOccupant_Plot_PlotId",
                        column: x => x.PlotId,
                        principalSchema: "VillagePlot",
                        principalTable: "Plot",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Plot_CommunityMemberId",
                schema: "VillagePlot",
                table: "Plot",
                column: "CommunityMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_Members_MunicipalityId",
                schema: "MasterData",
                table: "Members",
                column: "MunicipalityId");

            migrationBuilder.CreateIndex(
                name: "IX_PlotHistory_OwnerId",
                schema: "VillagePlot",
                table: "PlotHistory",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_PlotHistory_PlotId",
                schema: "VillagePlot",
                table: "PlotHistory",
                column: "PlotId");

            migrationBuilder.CreateIndex(
                name: "IX_PlotOccupant_CommunityMemberId",
                schema: "VillagePlot",
                table: "PlotOccupant",
                column: "CommunityMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_PlotOccupant_PlotId",
                schema: "VillagePlot",
                table: "PlotOccupant",
                column: "PlotId");

            migrationBuilder.AddForeignKey(
                name: "FK_Members_Municipality_MunicipalityId",
                schema: "MasterData",
                table: "Members",
                column: "MunicipalityId",
                principalSchema: "Location",
                principalTable: "Municipality",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Plot_Members_CommunityMemberId",
                schema: "VillagePlot",
                table: "Plot",
                column: "CommunityMemberId",
                principalSchema: "MasterData",
                principalTable: "Members",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Plot_Ward_WardId",
                schema: "VillagePlot",
                table: "Plot",
                column: "WardId",
                principalSchema: "Location",
                principalTable: "Ward",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Members_Municipality_MunicipalityId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropForeignKey(
                name: "FK_Plot_Members_CommunityMemberId",
                schema: "VillagePlot",
                table: "Plot");

            migrationBuilder.DropForeignKey(
                name: "FK_Plot_Ward_WardId",
                schema: "VillagePlot",
                table: "Plot");

            migrationBuilder.DropTable(
                name: "PlotHistory",
                schema: "VillagePlot");

            migrationBuilder.DropTable(
                name: "PlotOccupant",
                schema: "VillagePlot");

            migrationBuilder.DropIndex(
                name: "IX_Plot_CommunityMemberId",
                schema: "VillagePlot",
                table: "Plot");

            migrationBuilder.DropIndex(
                name: "IX_Members_MunicipalityId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "CommunityMemberId",
                schema: "VillagePlot",
                table: "Plot");

            migrationBuilder.DropColumn(
                name: "MunicipalityId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.RenameColumn(
                name: "WardId",
                schema: "VillagePlot",
                table: "Plot",
                newName: "OwnerId");

            migrationBuilder.RenameIndex(
                name: "IX_Plot_WardId",
                schema: "VillagePlot",
                table: "Plot",
                newName: "IX_Plot_OwnerId");

            migrationBuilder.AlterColumn<string>(
                name: "DocumentType",
                schema: "VillagePlot",
                table: "PlotDocument",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddForeignKey(
                name: "FK_Plot_Members_OwnerId",
                schema: "VillagePlot",
                table: "Plot",
                column: "OwnerId",
                principalSchema: "MasterData",
                principalTable: "Members",
                principalColumn: "Id");
        }
    }
}
