using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CouncilPositionsAndResponsibilities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Refuse rather than half-apply. Everything below assumes the three tables are
            // new and the membership table is the one Phase A built; if either is untrue the
            // seed and the backfill would land on data they were not written for.
            migrationBuilder.Sql(@"
IF OBJECT_ID(N'[MasterData].[CouncilPosition]', N'U') IS NOT NULL
    OR OBJECT_ID(N'[MasterData].[CouncilMemberPosition]', N'U') IS NOT NULL
    OR OBJECT_ID(N'[MasterData].[CouncilResponsibility]', N'U') IS NOT NULL
BEGIN
    ;THROW 50090, 'Migration refused: one of CouncilPosition, CouncilMemberPosition or CouncilResponsibility already exists. Reconcile the schema by hand before applying this migration.', 1;
END;

IF OBJECT_ID(N'[MasterData].[CouncilMembers]', N'U') IS NULL
    OR COL_LENGTH('MasterData.CouncilMembers', 'Position') IS NULL
    OR COL_LENGTH('MasterData.CouncilMembers', 'TenantId') IS NULL
BEGIN
    ;THROW 50091, 'Migration refused: MasterData.CouncilMembers is missing, or has no Position or TenantId column, so the substantive seats cannot be mirrored.', 1;
END;

IF OBJECT_ID(N'[Authentication].[Tenant]', N'U') IS NULL
BEGIN
    ;THROW 50092, 'Migration refused: Authentication.Tenant is missing, so the council positions cannot be seeded per tenant.', 1;
END;
");

            migrationBuilder.AddColumn<string>(
                name: "AppointmentMethod",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AppointmentType",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "CouncilPosition",
                schema: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    IsSingleOccupant = table.Column<bool>(type: "bit", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsSystem = table.Column<bool>(type: "bit", nullable: false),
                    LegacyOrdinal = table.Column<int>(type: "int", nullable: true),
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
                    table.PrimaryKey("PK_CouncilPosition", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CouncilMemberPosition",
                schema: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TraditionalCouncilMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CouncilPositionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TraditionalCouncilId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsSingleOccupant = table.Column<bool>(type: "bit", nullable: false),
                    IsSubstantive = table.Column<bool>(type: "bit", nullable: false),
                    IsActing = table.Column<bool>(type: "bit", nullable: false),
                    HeldFrom = table.Column<DateTime>(type: "datetime2", nullable: false),
                    HeldUntil = table.Column<DateTime>(type: "datetime2", nullable: true),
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
                    table.PrimaryKey("PK_CouncilMemberPosition", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CouncilMemberPosition_CouncilMembers_TraditionalCouncilMemberId",
                        column: x => x.TraditionalCouncilMemberId,
                        principalSchema: "MasterData",
                        principalTable: "CouncilMembers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CouncilMemberPosition_CouncilPosition_CouncilPositionId",
                        column: x => x.CouncilPositionId,
                        principalSchema: "MasterData",
                        principalTable: "CouncilPosition",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CouncilResponsibility",
                schema: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CouncilPositionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    TraditionalCouncilMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Detail = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AssignedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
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
                    table.PrimaryKey("PK_CouncilResponsibility", x => x.Id);
                    table.CheckConstraint("CK_CouncilResponsibility_OneParent", "(CASE WHEN [CouncilPositionId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [TraditionalCouncilMemberId] IS NULL THEN 0 ELSE 1 END) = 1");
                    table.ForeignKey(
                        name: "FK_CouncilResponsibility_CouncilMembers_TraditionalCouncilMemberId",
                        column: x => x.TraditionalCouncilMemberId,
                        principalSchema: "MasterData",
                        principalTable: "CouncilMembers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CouncilResponsibility_CouncilPosition_CouncilPositionId",
                        column: x => x.CouncilPositionId,
                        principalSchema: "MasterData",
                        principalTable: "CouncilPosition",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMemberPosition_Council_Position_Occupied",
                schema: "MasterData",
                table: "CouncilMemberPosition",
                columns: new[] { "TenantId", "TraditionalCouncilId", "CouncilPositionId" },
                unique: true,
                filter: "[HeldUntil] IS NULL AND [IsActive] = 1 AND [IsSingleOccupant] = 1 AND [IsActing] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMemberPosition_CouncilPositionId",
                schema: "MasterData",
                table: "CouncilMemberPosition",
                column: "CouncilPositionId");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMemberPosition_Member_Position_Held",
                schema: "MasterData",
                table: "CouncilMemberPosition",
                columns: new[] { "TraditionalCouncilMemberId", "CouncilPositionId", "IsActing" },
                unique: true,
                filter: "[HeldUntil] IS NULL AND [IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMemberPosition_Member_Substantive",
                schema: "MasterData",
                table: "CouncilMemberPosition",
                columns: new[] { "TraditionalCouncilMemberId", "IsSubstantive" },
                unique: true,
                filter: "[HeldUntil] IS NULL AND [IsActive] = 1 AND [IsSubstantive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMemberPosition_TenantId",
                schema: "MasterData",
                table: "CouncilMemberPosition",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMemberPosition_TraditionalCouncilMemberId_HeldFrom",
                schema: "MasterData",
                table: "CouncilMemberPosition",
                columns: new[] { "TraditionalCouncilMemberId", "HeldFrom" });

            migrationBuilder.CreateIndex(
                name: "IX_CouncilPosition_TenantId",
                schema: "MasterData",
                table: "CouncilPosition",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilPosition_TenantId_Name",
                schema: "MasterData",
                table: "CouncilPosition",
                columns: new[] { "TenantId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CouncilResponsibility_CouncilPositionId",
                schema: "MasterData",
                table: "CouncilResponsibility",
                column: "CouncilPositionId");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilResponsibility_TenantId",
                schema: "MasterData",
                table: "CouncilResponsibility",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilResponsibility_TraditionalCouncilMemberId",
                schema: "MasterData",
                table: "CouncilResponsibility",
                column: "TraditionalCouncilMemberId");

            // The seven positions the enum carried, now rows. Requirement 9 is that a council
            // can add its own; these are seeded as system positions so stored memberships -
            // which still hold the enum ordinal - keep a position to point at. LegacyOrdinal
            // is that link, and it is the only reason the ordinals appear here at all.
            //
            // Positions are per tenant, because requirement 9 lets each council's
            // administrator add their own, and a shared table would mean one tenant's
            // additions showing up in another's dropdown. Tenants created after this runs are
            // seeded by the startup seeder instead.
            migrationBuilder.Sql(@"
DECLARE @now DATETIME2 = SYSUTCDATETIME();

;WITH [Seeded]([Ordinal], [Name], [Single], [Sort]) AS
(
    SELECT 1, N'Chairperson',             1, 10 UNION ALL
    SELECT 2, N'Deputy Chairperson',      1, 20 UNION ALL
    SELECT 3, N'Secretary',               1, 30 UNION ALL
    SELECT 6, N'Deputy Secretary',        1, 40 UNION ALL
    SELECT 4, N'Treasurer',               1, 50 UNION ALL
    SELECT 5, N'Elder',                   0, 60 UNION ALL
    SELECT 0, N'Ordinary Council Member', 0, 70
),
[Tenants]([TenantId]) AS
(
    SELECT [Id] FROM [Authentication].[Tenant]
    UNION
    SELECT DISTINCT [TenantId] FROM [MasterData].[CouncilMembers]
)
INSERT INTO [MasterData].[CouncilPosition]
    ([Id], [Name], [IsSingleOccupant], [DisplayOrder], [IsSystem], [LegacyOrdinal],
     [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn], [IsActive], [Version], [TenantId])
SELECT
    NEWID(), s.[Name], s.[Single], s.[Sort], 1, s.[Ordinal],
    N'Migration', @now, N'Migration', @now, 1, N'1.0.0', t.[TenantId]
FROM [Seeded] s
CROSS JOIN [Tenants] t;
");

            // Every current member's substantive seat becomes a holding row as well. Not
            // duplication for its own sake: requirement 20 is guaranteed by a filtered unique
            // index, a filtered index cannot read another table, and so an additional or
            // acting appointment can only be checked against a substantive one if the
            // substantive one is also a row carrying the flag. The membership's own Position
            // column stays authoritative.
            //
            // Former members are not mirrored. They hold nothing, and giving them open
            // holdings would put departed members back on the composition and hold
            // single-occupant positions against whoever actually serves.
            migrationBuilder.Sql(@"
DECLARE @now DATETIME2 = SYSUTCDATETIME();

INSERT INTO [MasterData].[CouncilMemberPosition]
    ([Id], [TraditionalCouncilMemberId], [CouncilPositionId], [TraditionalCouncilId],
     [IsSingleOccupant], [IsSubstantive], [IsActing], [HeldFrom], [HeldUntil], [EndReason],
     [Name], [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn], [IsActive], [Version],
     [TenantId])
SELECT
    NEWID(), m.[Id], p.[Id], m.[TraditionalCouncilId],
    p.[IsSingleOccupant], 1, 0, CAST(m.[AppointmentDate] AS DATE), NULL, NULL,
    p.[Name], N'Migration', @now, N'Migration', @now, 1, N'1.0.0', m.[TenantId]
FROM [MasterData].[CouncilMembers] m
INNER JOIN [MasterData].[CouncilPosition] p
        ON p.[TenantId] = m.[TenantId]
       AND p.[LegacyOrdinal] = m.[Position]
WHERE m.[IsActive] = 1;
");

            // Verification, not decoration. A backfill that silently did nothing, or that
            // left the column and its mirror disagreeing, would weaken a guarantee Phase B
            // proved without anybody noticing until two people held one position.
            migrationBuilder.Sql(@"
IF EXISTS
(
    SELECT 1
    FROM (SELECT DISTINCT [TenantId] FROM [MasterData].[CouncilMembers]) t
    WHERE
    (
        SELECT COUNT(*) FROM [MasterData].[CouncilPosition] p
        WHERE p.[TenantId] = t.[TenantId] AND p.[IsSystem] = 1
    ) <> 7
)
BEGIN
    ;THROW 50093, 'Migration failed verification: a tenant holding council memberships does not have all seven seeded positions.', 1;
END;

IF EXISTS
(
    SELECT 1
    FROM [MasterData].[CouncilMembers] m
    WHERE m.[IsActive] = 1
      AND
      (
          SELECT COUNT(*) FROM [MasterData].[CouncilMemberPosition] h
          WHERE h.[TraditionalCouncilMemberId] = m.[Id]
            AND h.[IsSubstantive] = 1
            AND h.[IsActive] = 1
            AND h.[HeldUntil] IS NULL
      ) <> 1
)
BEGIN
    ;THROW 50094, 'Migration failed verification: a current council membership does not have exactly one open substantive position holding.', 1;
END;

IF EXISTS
(
    SELECT 1
    FROM [MasterData].[CouncilMemberPosition] h
    INNER JOIN [MasterData].[CouncilPosition] p ON p.[Id] = h.[CouncilPositionId]
    WHERE h.[HeldUntil] IS NULL
      AND h.[IsActive] = 1
      AND h.[IsSingleOccupant] <> p.[IsSingleOccupant]
)
BEGIN
    ;THROW 50095, 'Migration failed verification: an open position holding disagrees with its position about single occupancy, which would weaken the uniqueness guarantee.', 1;
END;

IF EXISTS
(
    SELECT 1
    FROM [MasterData].[CouncilMemberPosition] h
    INNER JOIN [MasterData].[CouncilMembers] m ON m.[Id] = h.[TraditionalCouncilMemberId]
    WHERE h.[TraditionalCouncilId] <> m.[TraditionalCouncilId]
       OR h.[TenantId] <> m.[TenantId]
)
BEGIN
    ;THROW 50096, 'Migration failed verification: a position holding is scoped to a different council or tenant than the membership that holds it.', 1;
END;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CouncilMemberPosition",
                schema: "MasterData");

            migrationBuilder.DropTable(
                name: "CouncilResponsibility",
                schema: "MasterData");

            migrationBuilder.DropTable(
                name: "CouncilPosition",
                schema: "MasterData");

            migrationBuilder.DropColumn(
                name: "AppointmentMethod",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropColumn(
                name: "AppointmentType",
                schema: "MasterData",
                table: "CouncilMembers");
        }
    }
}
