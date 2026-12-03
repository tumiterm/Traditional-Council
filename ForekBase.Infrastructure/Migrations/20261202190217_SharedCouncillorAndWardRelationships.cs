using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SharedCouncillorAndWardRelationships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Councillor stops being tenant-scoped here, so its ID number becomes unique
            // across the whole installation rather than within one council. If two councils
            // have each registered the same person - which is exactly the duplication this
            // change exists to end - they collide, and that has to be resolved by a human who
            // knows which record is the real one.
            migrationBuilder.Sql(@"
IF EXISTS (
    SELECT 1 FROM [MasterData].[Councillor]
    WHERE [IsActive] = 1 AND [IdNumber] IS NOT NULL
    GROUP BY [IdNumber] HAVING COUNT(*) > 1)
    THROW 50040, 'The same ID number appears on more than one active councillor. Councillor is about to become shared across councils, so the ID number becomes unique installation-wide - merge or retire the duplicate records first.', 1;
");

            migrationBuilder.DropIndex(
                name: "IX_Councillor_TenantId",
                schema: "MasterData",
                table: "Councillor");

            migrationBuilder.DropIndex(
                name: "IX_Councillor_TenantId_IdNumber_Active",
                schema: "MasterData",
                table: "Councillor");

            // The tenant column goes, and with it the record of which council captured the
            // councillor. That is the intended effect of sharing them - a councillor belongs
            // to the municipal ward they were elected to, not to one council - and CreatedBy
            // still records who entered the record.
            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "MasterData",
                table: "Councillor");

            migrationBuilder.CreateTable(
                name: "CouncillorWard",
                schema: "Location",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CouncillorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WardId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StartedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsSubstantive = table.Column<bool>(type: "bit", nullable: false),
                    EndReason = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CouncillorWard", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CouncillorWard_Councillor_CouncillorId",
                        column: x => x.CouncillorId,
                        principalSchema: "MasterData",
                        principalTable: "Councillor",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CouncillorWard_Ward_WardId",
                        column: x => x.WardId,
                        principalSchema: "Location",
                        principalTable: "Ward",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "TraditionalCouncilMunicipalWard",
                schema: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TraditionalCouncilId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WardId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TraditionalCouncilMunicipalWard", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TraditionalCouncilMunicipalWard_TraditionalCouncil_TraditionalCouncilId",
                        column: x => x.TraditionalCouncilId,
                        principalSchema: "MasterData",
                        principalTable: "TraditionalCouncil",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_TraditionalCouncilMunicipalWard_Ward_WardId",
                        column: x => x.WardId,
                        principalSchema: "Location",
                        principalTable: "Ward",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Councillor_IdNumber_Active",
                schema: "MasterData",
                table: "Councillor",
                column: "IdNumber",
                unique: true,
                filter: "[IsActive] = 1 AND [IdNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CouncillorWard_CouncillorId_WardId_StartedOn",
                schema: "Location",
                table: "CouncillorWard",
                columns: new[] { "CouncillorId", "WardId", "StartedOn" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CouncillorWard_WardId_CurrentSubstantive",
                schema: "Location",
                table: "CouncillorWard",
                column: "WardId",
                unique: true,
                filter: "[EndedOn] IS NULL AND [IsSubstantive] = 1 AND [IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_TraditionalCouncilMunicipalWard_TenantId",
                schema: "MasterData",
                table: "TraditionalCouncilMunicipalWard",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_TraditionalCouncilMunicipalWard_TraditionalCouncilId_WardId",
                schema: "MasterData",
                table: "TraditionalCouncilMunicipalWard",
                columns: new[] { "TraditionalCouncilId", "WardId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TraditionalCouncilMunicipalWard_WardId",
                schema: "MasterData",
                table: "TraditionalCouncilMunicipalWard",
                column: "WardId");

            // --- Backfill, before ForcedWardFK is dropped. ---
            //
            // Any value that points at a real ward becomes a current substantive assignment,
            // dated from the councillor's term start. The column had no foreign key, so most
            // values are Guid.Empty or point at nothing; the join is what filters those out
            // rather than a guess about which are real.
            //
            // IsSubstantive is 1 and EndedOn is null, so the filtered unique index applies -
            // which means if the old column somehow put two councillors on one ward, this
            // insert fails and says so, rather than carrying the conflict forward silently.
            migrationBuilder.Sql(@"
INSERT INTO [Location].[CouncillorWard]
    ([Id], [CouncillorId], [WardId], [StartedOn], [EndedOn], [IsSubstantive], [EndReason],
     [Name], [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn], [IsActive], [Version])
SELECT NEWID(),
       c.[Id],
       w.[Id],
       CAST(c.[TermStartDate] AS date),
       NULL,
       1,
       NULL,
       LEFT(ISNULL(c.[FullName], '') + ' ' + ISNULL(c.[LastName], ''), 200),
       'Migration: backfilled from Councillor.ForcedWardFK',
       SYSUTCDATETIME(),
       'Migration: backfilled from Councillor.ForcedWardFK',
       SYSUTCDATETIME(),
       1,
       '1.0.0'
FROM [MasterData].[Councillor] c
JOIN [Location].[Ward] w ON w.[Id] = c.[ForcedWardFK]
WHERE c.[ForcedWardFK] IS NOT NULL
  AND c.[ForcedWardFK] <> '00000000-0000-0000-0000-000000000000';
");

            // Only now, once whatever it held has been carried across.
            migrationBuilder.DropColumn(
                name: "ForcedWardFK",
                schema: "MasterData",
                table: "Councillor");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CouncillorWard",
                schema: "Location");

            migrationBuilder.DropTable(
                name: "TraditionalCouncilMunicipalWard",
                schema: "MasterData");

            migrationBuilder.DropIndex(
                name: "IX_Councillor_IdNumber_Active",
                schema: "MasterData",
                table: "Councillor");

            migrationBuilder.AddColumn<Guid>(
                name: "ForcedWardFK",
                schema: "MasterData",
                table: "Councillor",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "MasterData",
                table: "Councillor",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_Councillor_TenantId",
                schema: "MasterData",
                table: "Councillor",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Councillor_TenantId_IdNumber_Active",
                schema: "MasterData",
                table: "Councillor",
                columns: new[] { "TenantId", "IdNumber" },
                unique: true,
                filter: "[IsActive] = 1 AND [IdNumber] IS NOT NULL");
        }
    }
}
