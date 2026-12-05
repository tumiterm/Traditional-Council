using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ChiefRecordStatusAndSuccession : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The ID number becomes unique across serving leaders, and the lineage gains a
            // length. Both can fail on data already in the table, so both are reported in
            // words rather than left to surface as a duplicate-key or truncation error.
            //
            // The duplicate index is filtered on IsActive: a leader who has left office does
            // not block a later record for the same person.
            migrationBuilder.Sql(@"
IF EXISTS (
    SELECT 1 FROM [MasterData].[Chief]
    WHERE [IsActive] = 1 AND [IDNumber] IS NOT NULL
    GROUP BY [TenantId], [IDNumber] HAVING COUNT(*) > 1)
    THROW 50050, 'Two or more serving traditional leaders share an ID number. That is about to be refused - merge or retire the duplicates first. A leader who has left office is fine; only serving records collide.', 1;

IF EXISTS (SELECT 1 FROM [MasterData].[Chief] WHERE LEN(ISNULL([Lineage], '')) > 500)
    THROW 50051, 'A traditional leader''s lineage is longer than the new 500-character limit. Shorten it first.', 1;
");

            migrationBuilder.DropIndex(
                name: "IX_Chief_IDNumber",
                schema: "MasterData",
                table: "Chief");

            migrationBuilder.AlterColumn<string>(
                name: "Lineage",
                schema: "MasterData",
                table: "Chief",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactNumber",
                schema: "MasterData",
                table: "Chief",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Email",
                schema: "MasterData",
                table: "Chief",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecognisedBy",
                schema: "MasterData",
                table: "Chief",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecognitionReference",
                schema: "MasterData",
                table: "Chief",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ChiefChange",
                schema: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChiefId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChangeType = table.Column<int>(type: "int", nullable: false),
                    PreviousValue = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    NewValue = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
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
                    table.PrimaryKey("PK_ChiefChange", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChiefChange_Chief_ChiefId",
                        column: x => x.ChiefId,
                        principalSchema: "MasterData",
                        principalTable: "Chief",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ChiefSuccession",
                schema: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TraditionalCouncilId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OutgoingChiefId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SuccessorChiefId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SuccessorName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    BasisOfClaim = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ProposedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RecognisedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RecognisedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_ChiefSuccession", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChiefSuccession_Chief_OutgoingChiefId",
                        column: x => x.OutgoingChiefId,
                        principalSchema: "MasterData",
                        principalTable: "Chief",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ChiefSuccession_Chief_SuccessorChiefId",
                        column: x => x.SuccessorChiefId,
                        principalSchema: "MasterData",
                        principalTable: "Chief",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ChiefSuccession_TraditionalCouncil_TraditionalCouncilId",
                        column: x => x.TraditionalCouncilId,
                        principalSchema: "MasterData",
                        principalTable: "TraditionalCouncil",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Chief_TenantId_IDNumber_Active",
                schema: "MasterData",
                table: "Chief",
                columns: new[] { "TenantId", "IDNumber" },
                unique: true,
                filter: "[IsActive] = 1 AND [IDNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ChiefChange_ChiefId_EffectiveOn",
                schema: "MasterData",
                table: "ChiefChange",
                columns: new[] { "ChiefId", "EffectiveOn" });

            migrationBuilder.CreateIndex(
                name: "IX_ChiefChange_TenantId",
                schema: "MasterData",
                table: "ChiefChange",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ChiefSuccession_OutgoingChiefId",
                schema: "MasterData",
                table: "ChiefSuccession",
                column: "OutgoingChiefId");

            migrationBuilder.CreateIndex(
                name: "IX_ChiefSuccession_SuccessorChiefId",
                schema: "MasterData",
                table: "ChiefSuccession",
                column: "SuccessorChiefId");

            migrationBuilder.CreateIndex(
                name: "IX_ChiefSuccession_TenantId",
                schema: "MasterData",
                table: "ChiefSuccession",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ChiefSuccession_TraditionalCouncilId_Status",
                schema: "MasterData",
                table: "ChiefSuccession",
                columns: new[] { "TraditionalCouncilId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChiefChange",
                schema: "MasterData");

            migrationBuilder.DropTable(
                name: "ChiefSuccession",
                schema: "MasterData");

            migrationBuilder.DropIndex(
                name: "IX_Chief_TenantId_IDNumber_Active",
                schema: "MasterData",
                table: "Chief");

            migrationBuilder.DropColumn(
                name: "ContactNumber",
                schema: "MasterData",
                table: "Chief");

            migrationBuilder.DropColumn(
                name: "Email",
                schema: "MasterData",
                table: "Chief");

            migrationBuilder.DropColumn(
                name: "RecognisedBy",
                schema: "MasterData",
                table: "Chief");

            migrationBuilder.DropColumn(
                name: "RecognitionReference",
                schema: "MasterData",
                table: "Chief");

            migrationBuilder.AlterColumn<string>(
                name: "Lineage",
                schema: "MasterData",
                table: "Chief",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Chief_IDNumber",
                schema: "MasterData",
                table: "Chief",
                column: "IDNumber");
        }
    }
}
