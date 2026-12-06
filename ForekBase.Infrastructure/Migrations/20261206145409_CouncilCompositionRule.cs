using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CouncilCompositionRule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Guards. This migration runs on startup against databases at different ages, and
            // a migration that half-applies is worse than one that refuses: the guards say
            // which assumption failed instead of leaving a table nobody can account for.
            migrationBuilder.Sql(@"
IF OBJECT_ID(N'[MasterData].[TraditionalCouncil]', N'U') IS NULL
    THROW 50110, N'CouncilCompositionRule: [MasterData].[TraditionalCouncil] does not exist. The composition rule hangs off a council, so there is nothing for it to point at.', 1;

IF OBJECT_ID(N'[MasterData].[CouncilCompositionRule]', N'U') IS NOT NULL
    THROW 50111, N'CouncilCompositionRule: [MasterData].[CouncilCompositionRule] already exists. This migration has run before. Check __EFMigrationsHistory rather than dropping the table - it holds each council''s determination, and the thresholds in it cannot be derived again from anything else in the database.', 1;
");

            migrationBuilder.CreateTable(
                name: "CouncilCompositionRule",
                schema: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TraditionalCouncilId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MinimumMembers = table.Column<int>(type: "int", nullable: true),
                    MaximumMembers = table.Column<int>(type: "int", nullable: true),
                    WomenThresholdPercent = table.Column<int>(type: "int", nullable: true),
                    ElectedThresholdPercent = table.Column<int>(type: "int", nullable: true),
                    RequireEveryVillageRepresented = table.Column<bool>(type: "bit", nullable: false),
                    RequireSeniorTraditionalLeaderSeat = table.Column<bool>(type: "bit", nullable: false),
                    RequireSingleOccupantPositionsFilled = table.Column<bool>(type: "bit", nullable: false),
                    DeterminedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    DeterminedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: true),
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
                    table.PrimaryKey("PK_CouncilCompositionRule", x => x.Id);
                    table.CheckConstraint("CK_CouncilCompositionRule_Percentages", "([WomenThresholdPercent] IS NULL OR ([WomenThresholdPercent] >= 0 AND [WomenThresholdPercent] <= 100)) AND ([ElectedThresholdPercent] IS NULL OR ([ElectedThresholdPercent] >= 0 AND [ElectedThresholdPercent] <= 100))");
                    table.CheckConstraint("CK_CouncilCompositionRule_SizeOrder", "[MinimumMembers] IS NULL OR [MaximumMembers] IS NULL OR [MinimumMembers] <= [MaximumMembers]");
                    table.ForeignKey(
                        name: "FK_CouncilCompositionRule_TraditionalCouncil_TraditionalCouncilId",
                        column: x => x.TraditionalCouncilId,
                        principalSchema: "MasterData",
                        principalTable: "TraditionalCouncil",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_CouncilCompositionRule_Council_Active",
                schema: "MasterData",
                table: "CouncilCompositionRule",
                columns: new[] { "TenantId", "TraditionalCouncilId" },
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilCompositionRule_TenantId",
                schema: "MasterData",
                table: "CouncilCompositionRule",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilCompositionRule_TraditionalCouncilId",
                schema: "MasterData",
                table: "CouncilCompositionRule",
                column: "TraditionalCouncilId");

            // No backfill, and this one is a decision rather than an omission.
            //
            // It is tempting to seed a row per council carrying the statutory figures - a
            // third women, forty percent elected - so that the compliance screen has
            // something to say on the day it ships. That is refused for the same reason
            // Phase D refused to copy residences into the membership's village columns: it
            // would write into every council's record a determination that nobody at that
            // council made, and once written it could never afterwards be told apart from
            // one they did make.
            //
            // It is worse here than it was there, because the figures are contested. The Act
            // they would come from was declared invalid in Mogale and Others v Speaker of the
            // National Assembly (30 May 2023) for want of public participation; the
            // declaration was suspended for twenty-four months, that period ran out in May
            // 2025, and the replacement Bill was still out for comment. Seeding the numbers
            // would have this system assert a legal position Parliament has not settled, in
            // every tenant, silently.
            //
            // So a council starts with no row, the compliance screen reports "no requirements
            // recorded" - which is a finding in its own right and not the same as compliant -
            // and the maintenance screen offers the statutory figures as a starting point that
            // somebody has to accept, with a field for the authority they are accepting them
            // on.
            //
            // Verification. Each check throws rather than warns, because a constraint that is
            // present but disabled, or an index that is present but not unique, reads as
            // protection that is not there.
            migrationBuilder.Sql(@"
DECLARE @object_id int = OBJECT_ID(N'[MasterData].[CouncilCompositionRule]', N'U');

IF @object_id IS NULL
    THROW 50112, N'CouncilCompositionRule: the table was not created.', 1;

-- All twelve columns the entity declares, so a partial create cannot pass.
IF (
    SELECT COUNT(*) FROM sys.columns
    WHERE object_id = @object_id
      AND name IN (
        N'TraditionalCouncilId', N'MinimumMembers', N'MaximumMembers',
        N'WomenThresholdPercent', N'ElectedThresholdPercent',
        N'RequireEveryVillageRepresented', N'RequireSeniorTraditionalLeaderSeat',
        N'RequireSingleOccupantPositionsFilled', N'DeterminedBy', N'DeterminedOn',
        N'Notes', N'TenantId')
) <> 12
    THROW 50113, N'CouncilCompositionRule: the table is missing one or more of its twelve expected columns.', 1;

-- One determination in force per council. Checked for uniqueness AND for the IsActive
-- filter: unique without the filter would refuse a council a second, withdrawn row, and
-- filtered without unique would guarantee nothing at all.
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = @object_id
      AND name = N'IX_CouncilCompositionRule_Council_Active'
      AND is_unique = 1
      AND has_filter = 1)
    THROW 50114, N'CouncilCompositionRule: IX_CouncilCompositionRule_Council_Active is missing, or is not both unique and filtered. Without it a council could hold two sets of requirements in force at once and the compliance screen would have no single answer.', 1;

-- Both check constraints present and trusted. is_disabled = 0 is the point of the check:
-- a disabled constraint is enforced on nothing.
IF (
    SELECT COUNT(*) FROM sys.check_constraints
    WHERE parent_object_id = @object_id
      AND is_disabled = 0
      AND name IN (
        N'CK_CouncilCompositionRule_SizeOrder',
        N'CK_CouncilCompositionRule_Percentages')
) <> 2
    THROW 50115, N'CouncilCompositionRule: one or both check constraints are missing or disabled. A minimum above a maximum, or a percentage outside 0-100, would then sit in the table as a requirement nothing can satisfy.', 1;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CouncilCompositionRule",
                schema: "MasterData");
        }
    }
}
