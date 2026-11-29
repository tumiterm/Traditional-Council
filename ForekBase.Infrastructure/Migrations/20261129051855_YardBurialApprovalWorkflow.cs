using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <summary>
    /// Adds the two fields the yard-burial approval workflow needs, and indexes the status the
    /// queue filters on.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <c>RequestReason</c> is what the family is asking for and why; <c>Comments</c> already
    /// existed and is the decision-maker's note. <c>ProcessedBy</c> is who decided, kept apart
    /// from <c>ModifiedBy</c> because any later edit overwrites that.
    /// </para>
    /// <para>
    /// <b>No data preparation is needed.</b> Both columns are nullable and the table has never
    /// held a row: it was created in <c>AddBurialTbls</c> and nothing in the application could
    /// write to it until now, because there was no service, controller or view. Confirm before
    /// deploying if you want to be sure:
    /// </para>
    /// <code>
    /// SELECT COUNT(*) FROM [VillageBurial].[YardBurialApproval];
    /// </code>
    /// <para>
    /// Existing death reports for burials outside a cemetery get no request retrospectively.
    /// They were recorded before the council had anywhere to record a decision, and inventing a
    /// pending request for a funeral that has already happened would put work in the queue that
    /// nobody can act on. The query that finds them, if the council wants to review them by
    /// hand:
    /// </para>
    /// <code>
    /// SELECT m.[FullName], m.[LastName], m.[IDNumber], d.[DateOfDeath], b.[BurialDate],
    ///        b.[BurialPreference]
    /// FROM   [VillageBurial].[BurialRecord] b
    /// JOIN   [VillageBurial].[DeathReport] d ON d.[Id] = b.[DeathReportId]
    /// JOIN   [MasterData].[Members] m ON m.[Id] = d.[CommunityMemberId]
    /// LEFT   JOIN [VillageBurial].[YardBurialApproval] y ON y.[DeathReportId] = d.[Id]
    /// WHERE  b.[BurialPreference] &lt;&gt; 0 AND y.[Id] IS NULL AND d.[IsActive] = 1;
    /// </code>
    /// </remarks>
    public partial class YardBurialApprovalWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ProcessedBy",
                schema: "VillageBurial",
                table: "YardBurialApproval",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RequestReason",
                schema: "VillageBurial",
                table: "YardBurialApproval",
                type: "nvarchar(800)",
                maxLength: 800,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_YardBurialApproval_ApprovalStatus",
                schema: "VillageBurial",
                table: "YardBurialApproval",
                column: "ApprovalStatus");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_YardBurialApproval_ApprovalStatus",
                schema: "VillageBurial",
                table: "YardBurialApproval");

            migrationBuilder.DropColumn(
                name: "ProcessedBy",
                schema: "VillageBurial",
                table: "YardBurialApproval");

            migrationBuilder.DropColumn(
                name: "RequestReason",
                schema: "VillageBurial",
                table: "YardBurialApproval");
        }
    }
}
