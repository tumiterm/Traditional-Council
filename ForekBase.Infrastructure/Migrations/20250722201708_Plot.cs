using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Plot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "VillagePlot");

            migrationBuilder.CreateTable(
                name: "Plot",
                schema: "VillagePlot",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlotNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Size = table.Column<double>(type: "float", nullable: true),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    VillageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OwnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    table.PrimaryKey("PK_Plot", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Plot_Members_OwnerId",
                        column: x => x.OwnerId,
                        principalSchema: "MasterData",
                        principalTable: "Members",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Plot_Villages_VillageId",
                        column: x => x.VillageId,
                        principalSchema: "MasterData",
                        principalTable: "Villages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PlotDocument",
                schema: "VillagePlot",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlotId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DocumentType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FilePath = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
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
                    table.PrimaryKey("PK_PlotDocument", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlotDocument_Plot_PlotId",
                        column: x => x.PlotId,
                        principalSchema: "VillagePlot",
                        principalTable: "Plot",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PlotTransaction",
                schema: "VillagePlot",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlotId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    TransactionDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FromOwnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ToOwnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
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
                    table.PrimaryKey("PK_PlotTransaction", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlotTransaction_Members_FromOwnerId",
                        column: x => x.FromOwnerId,
                        principalSchema: "MasterData",
                        principalTable: "Members",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PlotTransaction_Members_ToOwnerId",
                        column: x => x.ToOwnerId,
                        principalSchema: "MasterData",
                        principalTable: "Members",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PlotTransaction_Plot_PlotId",
                        column: x => x.PlotId,
                        principalSchema: "VillagePlot",
                        principalTable: "Plot",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Plot_OwnerId",
                schema: "VillagePlot",
                table: "Plot",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_Plot_VillageId",
                schema: "VillagePlot",
                table: "Plot",
                column: "VillageId");

            migrationBuilder.CreateIndex(
                name: "IX_PlotDocument_PlotId",
                schema: "VillagePlot",
                table: "PlotDocument",
                column: "PlotId");

            migrationBuilder.CreateIndex(
                name: "IX_PlotTransaction_FromOwnerId",
                schema: "VillagePlot",
                table: "PlotTransaction",
                column: "FromOwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_PlotTransaction_PlotId",
                schema: "VillagePlot",
                table: "PlotTransaction",
                column: "PlotId");

            migrationBuilder.CreateIndex(
                name: "IX_PlotTransaction_ToOwnerId",
                schema: "VillagePlot",
                table: "PlotTransaction",
                column: "ToOwnerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PlotDocument",
                schema: "VillagePlot");

            migrationBuilder.DropTable(
                name: "PlotTransaction",
                schema: "VillagePlot");

            migrationBuilder.DropTable(
                name: "Plot",
                schema: "VillagePlot");
        }
    }
}
