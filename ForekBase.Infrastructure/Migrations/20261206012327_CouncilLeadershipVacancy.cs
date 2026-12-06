using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CouncilLeadershipVacancy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TraditionalCouncil_Chief_ChiefId",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.DropIndex(
                name: "IX_TraditionalCouncil_ChiefId",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.AlterColumn<Guid>(
                name: "ChiefId",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.CreateTable(
                name: "CouncilLeadershipChange",
                schema: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TraditionalCouncilId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OutgoingChiefId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IncomingChiefId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    EffectiveOn = table.Column<DateTime>(type: "datetime2", nullable: false),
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
                    table.PrimaryKey("PK_CouncilLeadershipChange", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CouncilLeadershipChange_Chief_IncomingChiefId",
                        column: x => x.IncomingChiefId,
                        principalSchema: "MasterData",
                        principalTable: "Chief",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CouncilLeadershipChange_Chief_OutgoingChiefId",
                        column: x => x.OutgoingChiefId,
                        principalSchema: "MasterData",
                        principalTable: "Chief",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CouncilLeadershipChange_TraditionalCouncil_TraditionalCouncilId",
                        column: x => x.TraditionalCouncilId,
                        principalSchema: "MasterData",
                        principalTable: "TraditionalCouncil",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_TraditionalCouncil_ChiefId_Occupied",
                schema: "MasterData",
                table: "TraditionalCouncil",
                column: "ChiefId",
                unique: true,
                filter: "[ChiefId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilLeadershipChange_IncomingChiefId",
                schema: "MasterData",
                table: "CouncilLeadershipChange",
                column: "IncomingChiefId");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilLeadershipChange_OutgoingChiefId",
                schema: "MasterData",
                table: "CouncilLeadershipChange",
                column: "OutgoingChiefId");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilLeadershipChange_TenantId",
                schema: "MasterData",
                table: "CouncilLeadershipChange",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilLeadershipChange_TraditionalCouncilId_EffectiveOn",
                schema: "MasterData",
                table: "CouncilLeadershipChange",
                columns: new[] { "TraditionalCouncilId", "EffectiveOn" });

            migrationBuilder.AddForeignKey(
                name: "FK_TraditionalCouncil_Chief_ChiefId",
                schema: "MasterData",
                table: "TraditionalCouncil",
                column: "ChiefId",
                principalSchema: "MasterData",
                principalTable: "Chief",
                principalColumn: "Id");

            // Correct the data this change exists for. Until now the column was required, so
            // ending a chief's term left the council still naming them as its leader - the
            // development database had a council led, on paper, by a retired chief. Those
            // seats are vacated here, and each one gets a history row so the correction is
            // visible rather than silent.
            //
            // Ends-tenure statuses, by stored ordinal: Retired 2, Deceased 3, Dismissed 4,
            // Resigned 5, Term Expired 9. Spelled out rather than computed, because these
            // are the values as they stand today and a migration must not change meaning
            // when the enum grows.
            migrationBuilder.Sql(@"
INSERT INTO [MasterData].[CouncilLeadershipChange]
    ([Id], [TraditionalCouncilId], [OutgoingChiefId], [IncomingChiefId], [Reason],
     [EffectiveOn], [Name], [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn],
     [IsActive], [Version], [TenantId])
SELECT
    NEWID(),
    c.[Id],
    ch.[Id],
    NULL,
    'Vacated when the leadership position became nullable. The leader had already left office, and the council went on naming them because the column was required.',
    CAST(GETUTCDATE() AS date),
    'Vacated by migration',
    'Migration (Chief Phase C)',
    GETUTCDATE(),
    'Migration (Chief Phase C)',
    GETUTCDATE(),
    1,
    '1.0.0',
    c.[TenantId]
FROM [MasterData].[TraditionalCouncil] c
INNER JOIN [MasterData].[Chief] ch ON ch.[Id] = c.[ChiefId]
WHERE ch.[AppointmentStatus] IN (2, 3, 4, 5, 9);

UPDATE c
SET c.[ChiefId] = NULL,
    c.[ModifiedBy] = 'Migration (Chief Phase C)',
    c.[ModifiedOn] = GETUTCDATE()
FROM [MasterData].[TraditionalCouncil] c
INNER JOIN [MasterData].[Chief] ch ON ch.[Id] = c.[ChiefId]
WHERE ch.[AppointmentStatus] IN (2, 3, 4, 5, 9);
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Going back makes the column required again, which cannot be done while any
            // seat is empty - and emptying them is the point of this migration. Reported in
            // words rather than left to surface as a failed ALTER COLUMN.
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM [MasterData].[TraditionalCouncil] WHERE [ChiefId] IS NULL)
    THROW 50060, 'One or more traditional councils have a vacant leadership position, and rolling back makes that column required again. Install a leader into each vacant council first, or accept that this migration cannot be reversed while a seat is empty.', 1;
");

            migrationBuilder.DropForeignKey(
                name: "FK_TraditionalCouncil_Chief_ChiefId",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.DropTable(
                name: "CouncilLeadershipChange",
                schema: "MasterData");

            migrationBuilder.DropIndex(
                name: "IX_TraditionalCouncil_ChiefId_Occupied",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.AlterColumn<Guid>(
                name: "ChiefId",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TraditionalCouncil_ChiefId",
                schema: "MasterData",
                table: "TraditionalCouncil",
                column: "ChiefId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_TraditionalCouncil_Chief_ChiefId",
                schema: "MasterData",
                table: "TraditionalCouncil",
                column: "ChiefId",
                principalSchema: "MasterData",
                principalTable: "Chief",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
