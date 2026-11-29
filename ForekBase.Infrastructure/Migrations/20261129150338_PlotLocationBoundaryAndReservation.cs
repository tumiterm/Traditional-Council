using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <summary>
    /// Adds a plot's location, dimensions, coordinates, boundary beacons and reservation, for
    /// Module 01 Phase A.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>No data preparation is needed.</b> Every new column is nullable and the new table is
    /// empty, so nothing existing has to be rewritten and no constraint can fail on current
    /// data. Plots registered before this migration simply have no location, no measurements
    /// and no boundary, which is the truth about them.
    /// </para>
    /// <para>
    /// <c>ePlotStatus.Reserved</c> is appended to the enum rather than inserted. The value is
    /// stored as its ordinal, so putting Reserved anywhere but the end would silently
    /// reinterpret every existing row — Assigned would read as Reserved, UnderDispute as
    /// Assigned, and so on down the list. Nothing in this migration touches the Status column
    /// for that reason.
    /// </para>
    /// <para>
    /// The boundary is held as an ordered list of beacons in <c>PlotBoundaryPoint</c> rather
    /// than a spatial <c>geography</c> column. A geometry type would need NetTopologySuite
    /// added to every project and does not match how a boundary arrives: a surveyor hands over
    /// numbered beacons with coordinates, which is what a council records and reads back.
    /// <c>IX_PlotBoundaryPoint_PlotId_Sequence</c> is unique, so two beacons cannot share a
    /// position in the same boundary.
    /// </para>
    /// <para>
    /// Plots whose reservation has lapsed are not released automatically — there is no
    /// scheduled job, and silently freeing a plot someone is waiting on is worse than showing
    /// it as lapsed. The plot list marks them, and releasing is a deliberate action. To find
    /// them:
    /// </para>
    /// <code>
    /// SELECT [Id], [PlotNumber], [ReservedForCommunityMemberId], [ReservedUntil]
    /// FROM   [VillagePlot].[Plot]
    /// WHERE  [Status] = 6 AND [ReservedUntil] &lt; CAST(GETUTCDATE() AS date);
    /// </code>
    /// </remarks>
    public partial class PlotLocationBoundaryAndReservation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "Latitude",
                schema: "VillagePlot",
                table: "Plot",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "LengthMetres",
                schema: "VillagePlot",
                table: "Plot",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LocationDescription",
                schema: "VillagePlot",
                table: "Plot",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Longitude",
                schema: "VillagePlot",
                table: "Plot",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReservedForCommunityMemberId",
                schema: "VillagePlot",
                table: "Plot",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReservedUntil",
                schema: "VillagePlot",
                table: "Plot",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "WidthMetres",
                schema: "VillagePlot",
                table: "Plot",
                type: "float",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PlotBoundaryPoint",
                schema: "VillagePlot",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlotId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    Latitude = table.Column<double>(type: "float", nullable: false),
                    Longitude = table.Column<double>(type: "float", nullable: false),
                    BeaconReference = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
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
                    table.PrimaryKey("PK_PlotBoundaryPoint", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlotBoundaryPoint_Plot_PlotId",
                        column: x => x.PlotId,
                        principalSchema: "VillagePlot",
                        principalTable: "Plot",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Plot_ReservedForCommunityMemberId",
                schema: "VillagePlot",
                table: "Plot",
                column: "ReservedForCommunityMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_PlotBoundaryPoint_PlotId_Sequence",
                schema: "VillagePlot",
                table: "PlotBoundaryPoint",
                columns: new[] { "PlotId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlotBoundaryPoint_TenantId",
                schema: "VillagePlot",
                table: "PlotBoundaryPoint",
                column: "TenantId");

            migrationBuilder.AddForeignKey(
                name: "FK_Plot_Members_ReservedForCommunityMemberId",
                schema: "VillagePlot",
                table: "Plot",
                column: "ReservedForCommunityMemberId",
                principalSchema: "MasterData",
                principalTable: "Members",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Plot_Members_ReservedForCommunityMemberId",
                schema: "VillagePlot",
                table: "Plot");

            migrationBuilder.DropTable(
                name: "PlotBoundaryPoint",
                schema: "VillagePlot");

            migrationBuilder.DropIndex(
                name: "IX_Plot_ReservedForCommunityMemberId",
                schema: "VillagePlot",
                table: "Plot");

            migrationBuilder.DropColumn(
                name: "Latitude",
                schema: "VillagePlot",
                table: "Plot");

            migrationBuilder.DropColumn(
                name: "LengthMetres",
                schema: "VillagePlot",
                table: "Plot");

            migrationBuilder.DropColumn(
                name: "LocationDescription",
                schema: "VillagePlot",
                table: "Plot");

            migrationBuilder.DropColumn(
                name: "Longitude",
                schema: "VillagePlot",
                table: "Plot");

            migrationBuilder.DropColumn(
                name: "ReservedForCommunityMemberId",
                schema: "VillagePlot",
                table: "Plot");

            migrationBuilder.DropColumn(
                name: "ReservedUntil",
                schema: "VillagePlot",
                table: "Plot");

            migrationBuilder.DropColumn(
                name: "WidthMetres",
                schema: "VillagePlot",
                table: "Plot");
        }
    }
}
