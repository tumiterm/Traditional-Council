using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class TenantIsolation : Migration
    {
        /// <inheritdoc />
        /// <summary>
        /// Adds the shadow TenantId column and its index to every tenant-scoped table, then
        /// assigns all existing rows to the one real tenant.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The backfill is not optional. The global query filters added alongside this
        /// migration require TenantId to match the signed-in user's tenant, and the column
        /// defaults to an empty GUID, so without it every existing community member, plot,
        /// levy, payment and burial record would simply stop being visible.
        /// </para>
        /// <para>
        /// The target tenant is resolved automatically when exactly one real tenant exists
        /// (ignoring the unlicensed sentinel). If there are none, there is nothing to assign
        /// and the migration is a no-op. If there is more than one, the migration <b>fails
        /// deliberately</b> rather than guessing which council owns the data — assign it
        /// explicitly first, then re-run:
        /// </para>
        /// <code>
        /// -- inspect what exists
        /// SELECT Id, Name FROM [Authentication].[Tenant];
        /// </code>
        /// </remarks>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "VillageBurial",
                table: "YardBurialApproval",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "MasterData",
                table: "Villages",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "MasterData",
                table: "TraditionalCouncil",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "SurveyResponse",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "Test",
                table: "Survey",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "Trading",
                table: "SpazaHawker",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "ServiceProviders",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "Test",
                table: "Question",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "MasterData",
                table: "Qualifications",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "ProjectSubcontractors",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "Project",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "VillagePlot",
                table: "PlotTransaction",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "VillagePlot",
                table: "PlotOccupant",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "VillagePlot",
                table: "PlotHistory",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "VillagePlot",
                table: "PlotDocument",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "VillagePlot",
                table: "Plot",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "Finance",
                table: "Payment",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "opportunities",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "MasterData",
                table: "Offices",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "MasterData",
                table: "Members",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "Finance",
                table: "Levy",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "Tribal",
                table: "InitiationSchoolPermitDocument",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "Tribal",
                table: "InitiationSchool",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "Legal",
                table: "Hearing",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "MasterData",
                table: "Headsman",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "MasterData",
                table: "Families",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "Legal",
                table: "Dispute",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "Legal",
                table: "DisciplinaryAction",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "VillageBurial",
                table: "DeathReport",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "Events",
                table: "CulturalEvents",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "MasterData",
                table: "CouncilMembers",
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

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "MasterData",
                table: "Contacts",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "Correspondence",
                table: "Contacts",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "CommunityMemberOpportunities",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "Finance",
                table: "CommunityMemberLevy",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "Tribal",
                table: "CircumcisionInitiate",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "MasterData",
                table: "Chief",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "VillageBurial",
                table: "Cemetery",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "Trading",
                table: "BusinessHour",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "VillageBurial",
                table: "BurialSite",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "VillageBurial",
                table: "BurialRecord",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "MasterData",
                table: "Beneficiaries",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "Test",
                table: "Answer",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                schema: "Location",
                table: "Addresses",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_YardBurialApproval_TenantId",
                schema: "VillageBurial",
                table: "YardBurialApproval",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Villages_TenantId",
                schema: "MasterData",
                table: "Villages",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_TraditionalCouncil_TenantId",
                schema: "MasterData",
                table: "TraditionalCouncil",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_SurveyResponse_TenantId",
                table: "SurveyResponse",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Survey_TenantId",
                schema: "Test",
                table: "Survey",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_SpazaHawker_TenantId",
                schema: "Trading",
                table: "SpazaHawker",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceProviders_TenantId",
                table: "ServiceProviders",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Question_TenantId",
                schema: "Test",
                table: "Question",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Qualifications_TenantId",
                schema: "MasterData",
                table: "Qualifications",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectSubcontractors_TenantId",
                table: "ProjectSubcontractors",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Project_TenantId",
                table: "Project",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_PlotTransaction_TenantId",
                schema: "VillagePlot",
                table: "PlotTransaction",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_PlotOccupant_TenantId",
                schema: "VillagePlot",
                table: "PlotOccupant",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_PlotHistory_TenantId",
                schema: "VillagePlot",
                table: "PlotHistory",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_PlotDocument_TenantId",
                schema: "VillagePlot",
                table: "PlotDocument",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Plot_TenantId",
                schema: "VillagePlot",
                table: "Plot",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Payment_TenantId",
                schema: "Finance",
                table: "Payment",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_opportunities_TenantId",
                table: "opportunities",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Offices_TenantId",
                schema: "MasterData",
                table: "Offices",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Members_TenantId",
                schema: "MasterData",
                table: "Members",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Levy_TenantId",
                schema: "Finance",
                table: "Levy",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_InitiationSchoolPermitDocument_TenantId",
                schema: "Tribal",
                table: "InitiationSchoolPermitDocument",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_InitiationSchool_TenantId",
                schema: "Tribal",
                table: "InitiationSchool",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Hearing_TenantId",
                schema: "Legal",
                table: "Hearing",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Headsman_TenantId",
                schema: "MasterData",
                table: "Headsman",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Families_TenantId",
                schema: "MasterData",
                table: "Families",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Dispute_TenantId",
                schema: "Legal",
                table: "Dispute",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_DisciplinaryAction_TenantId",
                schema: "Legal",
                table: "DisciplinaryAction",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_DeathReport_TenantId",
                schema: "VillageBurial",
                table: "DeathReport",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_CulturalEvents_TenantId",
                schema: "Events",
                table: "CulturalEvents",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembers_TenantId",
                schema: "MasterData",
                table: "CouncilMembers",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Councillor_TenantId",
                schema: "MasterData",
                table: "Councillor",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Contacts_TenantId",
                schema: "MasterData",
                table: "Contacts",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Contacts_TenantId",
                schema: "Correspondence",
                table: "Contacts",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityMemberOpportunities_TenantId",
                table: "CommunityMemberOpportunities",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityMemberLevy_TenantId",
                schema: "Finance",
                table: "CommunityMemberLevy",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_CircumcisionInitiate_TenantId",
                schema: "Tribal",
                table: "CircumcisionInitiate",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Chief_TenantId",
                schema: "MasterData",
                table: "Chief",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Cemetery_TenantId",
                schema: "VillageBurial",
                table: "Cemetery",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_BusinessHour_TenantId",
                schema: "Trading",
                table: "BusinessHour",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_BurialSite_TenantId",
                schema: "VillageBurial",
                table: "BurialSite",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_BurialRecord_TenantId",
                schema: "VillageBurial",
                table: "BurialRecord",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Beneficiaries_TenantId",
                schema: "MasterData",
                table: "Beneficiaries",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Answer_TenantId",
                schema: "Test",
                table: "Answer",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Addresses_TenantId",
                schema: "Location",
                table: "Addresses",
                column: "TenantId");

            // ---------------------------------------------------------------------
            // Assign existing rows to their tenant. Runs after every TenantId column
            // exists, and is driven off sys.columns so it covers all of them without
              // restating 45 table names.
            // ---------------------------------------------------------------------
            migrationBuilder.Sql(@"
                DECLARE @Sentinel uniqueidentifier = 'C3E7078B-118E-4775-9346-01B5F61997A2';
                DECLARE @Empty    uniqueidentifier = '00000000-0000-0000-0000-000000000000';
                DECLARE @Target   uniqueidentifier;
                DECLARE @RealTenants int;

                SELECT @RealTenants = COUNT(*)
                FROM   [Authentication].[Tenant]
                WHERE  [Id] <> @Sentinel;

                IF @RealTenants = 1
                    SELECT @Target = [Id] FROM [Authentication].[Tenant] WHERE [Id] <> @Sentinel;
                ELSE IF @RealTenants = 0
                    SELECT @Target = [Id] FROM [Authentication].[Tenant] WHERE [Id] = @Sentinel;

                IF @Target IS NULL
                BEGIN
                    -- More than one tenant, or none at all. Only fail if there is actually
                    -- data that would be orphaned; an empty database needs no backfill.
                    DECLARE @Orphans int = 0;
                    SELECT @Orphans = COUNT(*) FROM [MasterData].[Members] WHERE [TenantId] = @Empty;

                    IF @Orphans > 0
                        THROW 51000,
                            'Tenant backfill cannot proceed: more than one tenant exists, so the owner of the existing data is ambiguous. Assign [TenantId] explicitly for each table, then re-run this migration.', 1;
                END
                ELSE
                BEGIN
                    DECLARE @Sql nvarchar(max) = N'';

                    SELECT @Sql = @Sql
                         + N'UPDATE ' + QUOTENAME(s.[name]) + N'.' + QUOTENAME(tb.[name])
                         + N' SET [TenantId] = @T WHERE [TenantId] = @E;' + CHAR(10)
                    FROM   sys.columns  c
                    JOIN   sys.tables   tb ON tb.[object_id] = c.[object_id]
                    JOIN   sys.schemas  s  ON s.[schema_id]  = tb.[schema_id]
                    WHERE  c.[name] = N'TenantId'
                      -- These two carry their own first-class TenantId and are already
                      -- populated; they are exempt from the shadow column.
                      AND  tb.[name] NOT IN (N'UserAccount', N'ProductKey');

                    IF LEN(@Sql) > 0
                        EXEC sp_executesql @Sql,
                             N'@T uniqueidentifier, @E uniqueidentifier',
                             @T = @Target, @E = @Empty;
                END;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_YardBurialApproval_TenantId",
                schema: "VillageBurial",
                table: "YardBurialApproval");

            migrationBuilder.DropIndex(
                name: "IX_Villages_TenantId",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.DropIndex(
                name: "IX_TraditionalCouncil_TenantId",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.DropIndex(
                name: "IX_SurveyResponse_TenantId",
                table: "SurveyResponse");

            migrationBuilder.DropIndex(
                name: "IX_Survey_TenantId",
                schema: "Test",
                table: "Survey");

            migrationBuilder.DropIndex(
                name: "IX_SpazaHawker_TenantId",
                schema: "Trading",
                table: "SpazaHawker");

            migrationBuilder.DropIndex(
                name: "IX_ServiceProviders_TenantId",
                table: "ServiceProviders");

            migrationBuilder.DropIndex(
                name: "IX_Question_TenantId",
                schema: "Test",
                table: "Question");

            migrationBuilder.DropIndex(
                name: "IX_Qualifications_TenantId",
                schema: "MasterData",
                table: "Qualifications");

            migrationBuilder.DropIndex(
                name: "IX_ProjectSubcontractors_TenantId",
                table: "ProjectSubcontractors");

            migrationBuilder.DropIndex(
                name: "IX_Project_TenantId",
                table: "Project");

            migrationBuilder.DropIndex(
                name: "IX_PlotTransaction_TenantId",
                schema: "VillagePlot",
                table: "PlotTransaction");

            migrationBuilder.DropIndex(
                name: "IX_PlotOccupant_TenantId",
                schema: "VillagePlot",
                table: "PlotOccupant");

            migrationBuilder.DropIndex(
                name: "IX_PlotHistory_TenantId",
                schema: "VillagePlot",
                table: "PlotHistory");

            migrationBuilder.DropIndex(
                name: "IX_PlotDocument_TenantId",
                schema: "VillagePlot",
                table: "PlotDocument");

            migrationBuilder.DropIndex(
                name: "IX_Plot_TenantId",
                schema: "VillagePlot",
                table: "Plot");

            migrationBuilder.DropIndex(
                name: "IX_Payment_TenantId",
                schema: "Finance",
                table: "Payment");

            migrationBuilder.DropIndex(
                name: "IX_opportunities_TenantId",
                table: "opportunities");

            migrationBuilder.DropIndex(
                name: "IX_Offices_TenantId",
                schema: "MasterData",
                table: "Offices");

            migrationBuilder.DropIndex(
                name: "IX_Members_TenantId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropIndex(
                name: "IX_Levy_TenantId",
                schema: "Finance",
                table: "Levy");

            migrationBuilder.DropIndex(
                name: "IX_InitiationSchoolPermitDocument_TenantId",
                schema: "Tribal",
                table: "InitiationSchoolPermitDocument");

            migrationBuilder.DropIndex(
                name: "IX_InitiationSchool_TenantId",
                schema: "Tribal",
                table: "InitiationSchool");

            migrationBuilder.DropIndex(
                name: "IX_Hearing_TenantId",
                schema: "Legal",
                table: "Hearing");

            migrationBuilder.DropIndex(
                name: "IX_Headsman_TenantId",
                schema: "MasterData",
                table: "Headsman");

            migrationBuilder.DropIndex(
                name: "IX_Families_TenantId",
                schema: "MasterData",
                table: "Families");

            migrationBuilder.DropIndex(
                name: "IX_Dispute_TenantId",
                schema: "Legal",
                table: "Dispute");

            migrationBuilder.DropIndex(
                name: "IX_DisciplinaryAction_TenantId",
                schema: "Legal",
                table: "DisciplinaryAction");

            migrationBuilder.DropIndex(
                name: "IX_DeathReport_TenantId",
                schema: "VillageBurial",
                table: "DeathReport");

            migrationBuilder.DropIndex(
                name: "IX_CulturalEvents_TenantId",
                schema: "Events",
                table: "CulturalEvents");

            migrationBuilder.DropIndex(
                name: "IX_CouncilMembers_TenantId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropIndex(
                name: "IX_Councillor_TenantId",
                schema: "MasterData",
                table: "Councillor");

            migrationBuilder.DropIndex(
                name: "IX_Contacts_TenantId",
                schema: "MasterData",
                table: "Contacts");

            migrationBuilder.DropIndex(
                name: "IX_Contacts_TenantId",
                schema: "Correspondence",
                table: "Contacts");

            migrationBuilder.DropIndex(
                name: "IX_CommunityMemberOpportunities_TenantId",
                table: "CommunityMemberOpportunities");

            migrationBuilder.DropIndex(
                name: "IX_CommunityMemberLevy_TenantId",
                schema: "Finance",
                table: "CommunityMemberLevy");

            migrationBuilder.DropIndex(
                name: "IX_CircumcisionInitiate_TenantId",
                schema: "Tribal",
                table: "CircumcisionInitiate");

            migrationBuilder.DropIndex(
                name: "IX_Chief_TenantId",
                schema: "MasterData",
                table: "Chief");

            migrationBuilder.DropIndex(
                name: "IX_Cemetery_TenantId",
                schema: "VillageBurial",
                table: "Cemetery");

            migrationBuilder.DropIndex(
                name: "IX_BusinessHour_TenantId",
                schema: "Trading",
                table: "BusinessHour");

            migrationBuilder.DropIndex(
                name: "IX_BurialSite_TenantId",
                schema: "VillageBurial",
                table: "BurialSite");

            migrationBuilder.DropIndex(
                name: "IX_BurialRecord_TenantId",
                schema: "VillageBurial",
                table: "BurialRecord");

            migrationBuilder.DropIndex(
                name: "IX_Beneficiaries_TenantId",
                schema: "MasterData",
                table: "Beneficiaries");

            migrationBuilder.DropIndex(
                name: "IX_Answer_TenantId",
                schema: "Test",
                table: "Answer");

            migrationBuilder.DropIndex(
                name: "IX_Addresses_TenantId",
                schema: "Location",
                table: "Addresses");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "VillageBurial",
                table: "YardBurialApproval");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "MasterData",
                table: "TraditionalCouncil");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "SurveyResponse");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "Test",
                table: "Survey");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "Trading",
                table: "SpazaHawker");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "ServiceProviders");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "Test",
                table: "Question");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "MasterData",
                table: "Qualifications");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "ProjectSubcontractors");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "Project");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "VillagePlot",
                table: "PlotTransaction");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "VillagePlot",
                table: "PlotOccupant");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "VillagePlot",
                table: "PlotHistory");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "VillagePlot",
                table: "PlotDocument");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "VillagePlot",
                table: "Plot");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "Finance",
                table: "Payment");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "opportunities");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "MasterData",
                table: "Offices");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "Finance",
                table: "Levy");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "Tribal",
                table: "InitiationSchoolPermitDocument");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "Tribal",
                table: "InitiationSchool");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "Legal",
                table: "Hearing");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "MasterData",
                table: "Headsman");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "MasterData",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "Legal",
                table: "Dispute");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "Legal",
                table: "DisciplinaryAction");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "VillageBurial",
                table: "DeathReport");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "Events",
                table: "CulturalEvents");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "MasterData",
                table: "Councillor");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "MasterData",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "Correspondence",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "CommunityMemberOpportunities");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "Finance",
                table: "CommunityMemberLevy");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "Tribal",
                table: "CircumcisionInitiate");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "MasterData",
                table: "Chief");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "VillageBurial",
                table: "Cemetery");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "Trading",
                table: "BusinessHour");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "VillageBurial",
                table: "BurialSite");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "VillageBurial",
                table: "BurialRecord");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "MasterData",
                table: "Beneficiaries");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "Test",
                table: "Answer");

            migrationBuilder.DropColumn(
                name: "TenantId",
                schema: "Location",
                table: "Addresses");
        }
    }
}
