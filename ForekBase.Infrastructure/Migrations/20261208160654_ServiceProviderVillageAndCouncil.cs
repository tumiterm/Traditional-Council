using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <summary>
    /// Gives a service provider the village it trades in, the council that village belongs to
    /// and the resident who owns it, and takes away the shadow ProjectId that said a provider
    /// belongs to one project.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Hand-edited, and why.</b> The scaffolded version renamed <c>ProjectId</c> to
    /// <c>VillageId</c> and renamed its index to match. The two columns have nothing to do with
    /// each other: a rename would carry whatever project identifiers the column held into a
    /// column that claims to name a village, and then put a foreign key to
    /// <c>MasterData.Villages</c> over the result. The old column is dropped and the new one
    /// added, which is what is actually meant.
    /// </para>
    /// <para>
    /// The drop is guarded. <c>ProjectId</c> was never written by any code - it exists only
    /// because <c>Project.ServiceProviders</c> was an inferrable collection navigation, and
    /// every row in <c>tms_local</c> holds NULL - but "I checked and it was empty" is not a
    /// precondition, it is a memory. The check below is the precondition, and it runs on
    /// whatever database this migration is applied to, including a hosted one this project has
    /// never connected to.
    /// </para>
    /// </remarks>
    public partial class ServiceProviderVillageAndCouncil : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Precondition: nothing is lost by dropping ProjectId. If some database somewhere
            // does hold values in it, the deployment stops here with a message naming the
            // count, rather than discarding them quietly.
            migrationBuilder.Sql(@"
IF COL_LENGTH('dbo.ServiceProviders', 'ProjectId') IS NOT NULL
BEGIN
    DECLARE @orphans INT;

    SELECT @orphans = COUNT(*) FROM dbo.ServiceProviders WHERE ProjectId IS NOT NULL;

    IF @orphans > 0
    BEGIN
        DECLARE @message NVARCHAR(400) =
            CONCAT(
                'Refusing to drop ServiceProviders.ProjectId: ',
                @orphans,
                ' row(s) hold a value. That column was never written by application code, so a ',
                'value in it is unexplained and must be looked at before it is discarded. ',
                'ProjectSubcontractor is the table that records which providers work on a project.');

        THROW 50000, @message, 1;
    END
END
");

            migrationBuilder.DropForeignKey(
                name: "FK_ServiceProviders_Project_ProjectId",
                table: "ServiceProviders");

            migrationBuilder.DropIndex(
                name: "IX_ServiceProviders_ProjectId",
                table: "ServiceProviders");

            migrationBuilder.DropColumn(
                name: "ProjectId",
                table: "ServiceProviders");

            // Where the provider trades. Nullable on purpose: a provider with no village is
            // shared with every traditional council of the tenant, which is what an undertaker
            // or an out-of-town contractor is.
            migrationBuilder.AddColumn<Guid>(
                name: "VillageId",
                table: "ServiceProviders",
                type: "uniqueidentifier",
                nullable: true);

            // The resident who owns the business, where the register holds one.
            migrationBuilder.AddColumn<Guid>(
                name: "CommunityMemberId",
                table: "ServiceProviders",
                type: "uniqueidentifier",
                nullable: true);

            // The council, derived from the village by the context on every save. No foreign
            // key, for the reason given against CommunityMember and VillageSection: it is a
            // derived copy and not a claim of its own.
            migrationBuilder.AddColumn<Guid>(
                name: "TraditionalCouncilId",
                table: "ServiceProviders",
                type: "uniqueidentifier",
                nullable: true);

            // Every read of this table now carries the council predicate.
            migrationBuilder.CreateIndex(
                name: "IX_ServiceProvider_Council",
                table: "ServiceProviders",
                columns: new[] { "TenantId", "TraditionalCouncilId" });

            migrationBuilder.CreateIndex(
                name: "IX_ServiceProvider_Village",
                table: "ServiceProviders",
                column: "VillageId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceProviders_CommunityMemberId",
                table: "ServiceProviders",
                column: "CommunityMemberId");

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceProviders_Members_CommunityMemberId",
                table: "ServiceProviders",
                column: "CommunityMemberId",
                principalSchema: "MasterData",
                principalTable: "Members",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceProviders_Villages_VillageId",
                table: "ServiceProviders",
                column: "VillageId",
                principalSchema: "MasterData",
                principalTable: "Villages",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        /// <remarks>
        /// The down path restores the shadow column as it was - nullable, with its index and
        /// its foreign key to Project - and does not try to put anything back into it. There
        /// was never anything in it to put back.
        /// </remarks>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ServiceProviders_Members_CommunityMemberId",
                table: "ServiceProviders");

            migrationBuilder.DropForeignKey(
                name: "FK_ServiceProviders_Villages_VillageId",
                table: "ServiceProviders");

            migrationBuilder.DropIndex(
                name: "IX_ServiceProvider_Council",
                table: "ServiceProviders");

            migrationBuilder.DropIndex(
                name: "IX_ServiceProvider_Village",
                table: "ServiceProviders");

            migrationBuilder.DropIndex(
                name: "IX_ServiceProviders_CommunityMemberId",
                table: "ServiceProviders");

            migrationBuilder.DropColumn(
                name: "CommunityMemberId",
                table: "ServiceProviders");

            migrationBuilder.DropColumn(
                name: "TraditionalCouncilId",
                table: "ServiceProviders");

            migrationBuilder.DropColumn(
                name: "VillageId",
                table: "ServiceProviders");

            migrationBuilder.AddColumn<Guid>(
                name: "ProjectId",
                table: "ServiceProviders",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ServiceProviders_ProjectId",
                table: "ServiceProviders",
                column: "ProjectId");

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceProviders_Project_ProjectId",
                table: "ServiceProviders",
                column: "ProjectId",
                principalTable: "Project",
                principalColumn: "Id");
        }
    }
}
