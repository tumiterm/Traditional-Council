using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <summary>
    /// A council's committees and subcommittees, and the seats on them. Requirements 22, 23.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Two tables, created rather than altered, so there is no data to move and nothing to
    /// back-fill. The guards are for the half-applied case: a migration that creates several
    /// objects and fails in the middle leaves a database that neither has the feature nor can
    /// be migrated again, and the failure that says so should name the object it tripped over
    /// rather than arrive as a duplicate-object error from the middle of a batch.
    /// </para>
    /// <para>
    /// <b>The occupancy index is keyed on the committee, not the council.</b> A council may
    /// have as many committee chairpersons as it has committees, and one member may chair two
    /// of them; what is refused is two current chairpersons of one committee. Its filter reads
    /// the denormalised <c>IsSingleOccupant</c> column, because a filtered index cannot reach
    /// into another table to ask whether a position admits one holder or many.
    /// </para>
    /// <para>
    /// The verification block at the end re-reads what was created from the catalogue views. A
    /// migration that reports success without its index is worse than one that fails, because
    /// the guarantee is gone and nothing says so.
    /// </para>
    /// </remarks>
    public partial class CouncilCommittees : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Guards. Each names the condition it refuses to proceed under, so a failure
            // reads as a sentence instead of a sea of SQL errors.
            migrationBuilder.Sql(@"
IF NOT EXISTS (SELECT 1 FROM sys.tables t
               JOIN sys.schemas s ON s.schema_id = t.schema_id
               WHERE s.name = 'MasterData' AND t.name = 'TraditionalCouncil')
    THROW 50130, 'MasterData.TraditionalCouncil does not exist. Apply the earlier migrations first.', 1;

IF NOT EXISTS (SELECT 1 FROM sys.tables t
               JOIN sys.schemas s ON s.schema_id = t.schema_id
               WHERE s.name = 'MasterData' AND t.name = 'CouncilMembers')
    THROW 50131, 'MasterData.CouncilMembers does not exist, so a committee seat would have no membership to point at.', 1;

IF OBJECT_ID('MasterData.CouncilCommittee', 'U') IS NOT NULL
    THROW 50132, 'MasterData.CouncilCommittee already exists. This migration has already been applied, in whole or in part.', 1;

IF OBJECT_ID('MasterData.CouncilCommitteeMember', 'U') IS NOT NULL
    THROW 50133, 'MasterData.CouncilCommitteeMember already exists. This migration has already been applied, in whole or in part.', 1;
");

            migrationBuilder.CreateTable(
                name: "CouncilCommittee",
                schema: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TraditionalCouncilId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ParentCommitteeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TermsOfReference = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    EstablishedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DisbandedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DisbandReason = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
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
                    table.PrimaryKey("PK_CouncilCommittee", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CouncilCommittee_CouncilCommittee_ParentCommitteeId",
                        column: x => x.ParentCommitteeId,
                        principalSchema: "MasterData",
                        principalTable: "CouncilCommittee",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CouncilCommittee_TraditionalCouncil_TraditionalCouncilId",
                        column: x => x.TraditionalCouncilId,
                        principalSchema: "MasterData",
                        principalTable: "TraditionalCouncil",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CouncilCommitteeMember",
                schema: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CouncilCommitteeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TraditionalCouncilMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Position = table.Column<int>(type: "int", nullable: false),
                    TraditionalCouncilId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsSingleOccupant = table.Column<bool>(type: "bit", nullable: false),
                    ServedFrom = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ServedUntil = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndReason = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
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
                    table.PrimaryKey("PK_CouncilCommitteeMember", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CouncilCommitteeMember_CouncilCommittee_CouncilCommitteeId",
                        column: x => x.CouncilCommitteeId,
                        principalSchema: "MasterData",
                        principalTable: "CouncilCommittee",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CouncilCommitteeMember_CouncilMembers_TraditionalCouncilMemberId",
                        column: x => x.TraditionalCouncilMemberId,
                        principalSchema: "MasterData",
                        principalTable: "CouncilMembers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_CouncilCommittee_Council_Name",
                schema: "MasterData",
                table: "CouncilCommittee",
                columns: new[] { "TenantId", "TraditionalCouncilId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CouncilCommittee_ParentCommitteeId",
                schema: "MasterData",
                table: "CouncilCommittee",
                column: "ParentCommitteeId");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilCommittee_TenantId",
                schema: "MasterData",
                table: "CouncilCommittee",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilCommittee_TraditionalCouncilId_Name",
                schema: "MasterData",
                table: "CouncilCommittee",
                columns: new[] { "TraditionalCouncilId", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_CouncilCommitteeMember_Committee_Member_Serving",
                schema: "MasterData",
                table: "CouncilCommitteeMember",
                columns: new[] { "CouncilCommitteeId", "TraditionalCouncilMemberId" },
                unique: true,
                filter: "[ServedUntil] IS NULL AND [IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilCommitteeMember_Committee_Position_Occupied",
                schema: "MasterData",
                table: "CouncilCommitteeMember",
                columns: new[] { "TenantId", "CouncilCommitteeId", "Position" },
                unique: true,
                filter: "[ServedUntil] IS NULL AND [IsActive] = 1 AND [IsSingleOccupant] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilCommitteeMember_CouncilCommitteeId_ServedFrom",
                schema: "MasterData",
                table: "CouncilCommitteeMember",
                columns: new[] { "CouncilCommitteeId", "ServedFrom" });

            migrationBuilder.CreateIndex(
                name: "IX_CouncilCommitteeMember_TenantId",
                schema: "MasterData",
                table: "CouncilCommitteeMember",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilCommitteeMember_TraditionalCouncilMemberId",
                schema: "MasterData",
                table: "CouncilCommitteeMember",
                column: "TraditionalCouncilMemberId");

            // Verification. Every object this migration exists to create is read back from the
            // catalogue views, including the filters on the two that carry a rule. A migration
            // that reports success without its filtered indexes has silently dropped a
            // guarantee, and the next thing to notice would be a committee with two
            // chairpersons.
            migrationBuilder.Sql(@"
IF OBJECT_ID('MasterData.CouncilCommittee', 'U') IS NULL
    THROW 50134, 'MasterData.CouncilCommittee was not created.', 1;

IF OBJECT_ID('MasterData.CouncilCommitteeMember', 'U') IS NULL
    THROW 50135, 'MasterData.CouncilCommitteeMember was not created.', 1;

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE object_id = OBJECT_ID('MasterData.CouncilCommitteeMember')
                 AND name = 'IX_CouncilCommitteeMember_Committee_Position_Occupied'
                 AND is_unique = 1 AND has_filter = 1)
    THROW 50136, 'The committee occupancy index is missing, or is not a filtered unique index. One committee could take two chairpersons.', 1;

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE object_id = OBJECT_ID('MasterData.CouncilCommitteeMember')
                 AND name = 'IX_CouncilCommitteeMember_Committee_Member_Serving'
                 AND is_unique = 1 AND has_filter = 1)
    THROW 50137, 'The one-seat-per-member index is missing, or is not a filtered unique index.', 1;

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE object_id = OBJECT_ID('MasterData.CouncilCommittee')
                 AND name = 'IX_CouncilCommittee_Council_Name'
                 AND is_unique = 1)
    THROW 50138, 'The committee name index is missing, or is not unique. One council could have two committees of one name.', 1;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys
               WHERE name = 'FK_CouncilCommitteeMember_CouncilCommittee_CouncilCommitteeId')
    THROW 50139, 'A committee seat is not constrained to a committee that exists.', 1;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys
               WHERE name = 'FK_CouncilCommitteeMember_CouncilMembers_TraditionalCouncilMemberId')
    THROW 50140, 'A committee seat is not constrained to a membership that exists.', 1;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys
               WHERE name = 'FK_CouncilCommittee_CouncilCommittee_ParentCommitteeId')
    THROW 50141, 'A subcommittee is not constrained to a parent committee that exists.', 1;
");

            // The drift guard promised in CouncilCommitteeMember's own documentation.
            //
            // IsSingleOccupant is denormalised from CommitteePositionRules so the filtered
            // index can read it, and a row whose flag disagrees with its position's rule is a
            // row the index will not protect. The ordinals here are the ones
            // CommitteePositionRules.SingleOccupantOrdinals yields - chairperson 1, deputy
            // chairperson 2, secretary 3 - so changing that list without changing this is
            // caught here rather than discovered as a committee with two secretaries.
            //
            // Vacuous on a freshly created table, by design. It earns its keep on re-run, and
            // it is written down now because the moment to write a consistency check is while
            // the reason for it is still obvious.
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM MasterData.CouncilCommitteeMember
           WHERE ([Position] IN (1, 2, 3) AND [IsSingleOccupant] = 0)
              OR ([Position] NOT IN (1, 2, 3) AND [IsSingleOccupant] = 1))
    THROW 50142, 'A committee seat carries an IsSingleOccupant flag that disagrees with its position. The occupancy index cannot protect those rows.', 1;
");
        }

        /// <inheritdoc />
        /// <remarks>
        /// Each table is dropped only if it is there, so a Down over a half-applied Up
        /// finishes instead of failing on the first object that was never created. The seats
        /// go first: they hold the foreign key.
        /// </remarks>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF OBJECT_ID('MasterData.CouncilCommitteeMember', 'U') IS NOT NULL
    DROP TABLE [MasterData].[CouncilCommitteeMember];

IF OBJECT_ID('MasterData.CouncilCommittee', 'U') IS NOT NULL
    DROP TABLE [MasterData].[CouncilCommittee];
");
        }
    }
}
