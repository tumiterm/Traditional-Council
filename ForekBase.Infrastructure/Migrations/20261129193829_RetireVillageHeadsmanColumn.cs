using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RetireVillageHeadsmanColumn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {

            // ---------------------------------------------------------------- backfill ------
            // Every village that named a headman becomes a whole-village jurisdiction, before
            // the column is dropped. Without this the assignment is simply lost: the column is
            // the only record of it, and there is no way to reconstruct it afterwards.
            //
            // VillageSectionId is left null, which is what a whole-village jurisdiction is.
            // TenantId is copied across so the row lands in the same tenant as its village -
            // the shadow property is not visible to the model here, so it is named directly.
            migrationBuilder.Sql(@"
                INSERT INTO [MasterData].[HeadmanJurisdiction]
                    ([Id], [HeadsmanId], [VillageId], [VillageSectionId], [AssignedOn],
                     [Notes], [Name], [CreatedBy], [CreatedOn], [ModifiedBy], [ModifiedOn],
                     [IsActive], [Version], [TenantId])
                SELECT  NEWID(),
                        v.[HeadsmenId],
                        v.[Id],
                        NULL,
                        COALESCE(h.[AppointedDate], v.[CreatedOn]),
                        'Carried over from the village''s single headman column.',
                        LEFT(v.[Name], 100),
                        'Migration',
                        SYSUTCDATETIME(),
                        'Migration',
                        SYSUTCDATETIME(),
                        1,
                        '1.0.0',
                        v.[TenantId]
                FROM    [MasterData].[Villages] v
                JOIN    [MasterData].[Headsman] h ON h.[Id] = v.[HeadsmenId]
                WHERE   v.[HeadsmenId] IS NOT NULL
                  AND   NOT EXISTS (
                            SELECT 1
                            FROM   [MasterData].[HeadmanJurisdiction] j
                            WHERE  j.[VillageId] = v.[Id]
                              AND  j.[HeadsmanId] = v.[HeadsmenId]
                              AND  j.[VillageSectionId] IS NULL);");


            // Every assignment is carried: Villages.HeadsmenId has a foreign key to Headsman,
            // so it cannot point at a headman who does not exist. The join above is therefore
            // never the thing that drops a row - it is there to read the appointment date.
            migrationBuilder.DropForeignKey(
                name: "FK_Villages_Headsman_HeadsmenId",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.DropIndex(
                name: "IX_Villages_HeadsmenId",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.DropColumn(
                name: "HeadsmenId",
                schema: "MasterData",
                table: "Villages");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "HeadsmenId",
                schema: "MasterData",
                table: "Villages",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Villages_HeadsmenId",
                schema: "MasterData",
                table: "Villages",
                column: "HeadsmenId");

            migrationBuilder.AddForeignKey(
                name: "FK_Villages_Headsman_HeadsmenId",
                schema: "MasterData",
                table: "Villages",
                column: "HeadsmenId",
                principalSchema: "MasterData",
                principalTable: "Headsman",
                principalColumn: "Id");
        }
    }
}
