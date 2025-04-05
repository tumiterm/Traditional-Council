using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class NewAdditionalFieldsAndTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CommunityMember_Household_HouseholdId",
                schema: "MasterData",
                table: "CommunityMember");

            migrationBuilder.DropForeignKey(
                name: "FK_CommunityMember_Village_VillageId",
                schema: "MasterData",
                table: "CommunityMember");

            migrationBuilder.DropForeignKey(
                name: "FK_Headsman_Village_VillageId",
                schema: "MasterData",
                table: "Headsman");

            migrationBuilder.DropForeignKey(
                name: "FK_TraditionalCouncilOffice_Chief_ChiefId",
                schema: "MasterData",
                table: "TraditionalCouncilOffice");

            migrationBuilder.DropForeignKey(
                name: "FK_Village_Chief_ChiefId",
                schema: "MasterData",
                table: "Village");

            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "Household",
                schema: "MasterData");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Headsman",
                schema: "MasterData",
                table: "Headsman");

            migrationBuilder.DropIndex(
                name: "IX_Headsman_VillageId",
                schema: "MasterData",
                table: "Headsman");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Village",
                schema: "MasterData",
                table: "Village");

            migrationBuilder.DropIndex(
                name: "IX_Village_ChiefId",
                schema: "MasterData",
                table: "Village");

            migrationBuilder.DropPrimaryKey(
                name: "PK_TraditionalCouncilOffice",
                schema: "MasterData",
                table: "TraditionalCouncilOffice");

            migrationBuilder.DropPrimaryKey(
                name: "PK_CommunityMember",
                schema: "MasterData",
                table: "CommunityMember");

            migrationBuilder.DropIndex(
                name: "IX_CommunityMember_HouseholdId",
                schema: "MasterData",
                table: "CommunityMember");

            migrationBuilder.DropIndex(
                name: "IX_CommunityMember_VillageId",
                schema: "MasterData",
                table: "CommunityMember");

            migrationBuilder.DropColumn(
                name: "Gender",
                schema: "MasterData",
                table: "Headsman");

            migrationBuilder.DropColumn(
                name: "IDNumber",
                schema: "MasterData",
                table: "Headsman");

            migrationBuilder.DropColumn(
                name: "LastName",
                schema: "MasterData",
                table: "Headsman");

            migrationBuilder.DropColumn(
                name: "Name",
                schema: "MasterData",
                table: "Headsman");

            migrationBuilder.DropColumn(
                name: "Tribe",
                schema: "MasterData",
                table: "Headsman");

            migrationBuilder.DropColumn(
                name: "Location",
                schema: "MasterData",
                table: "TraditionalCouncilOffice");

            migrationBuilder.RenameTable(
                name: "Village",
                schema: "MasterData",
                newName: "Villages",
                newSchema: "MasterData");

            migrationBuilder.RenameTable(
                name: "TraditionalCouncilOffice",
                schema: "MasterData",
                newName: "Offices",
                newSchema: "MasterData");

            migrationBuilder.RenameTable(
                name: "CommunityMember",
                schema: "MasterData",
                newName: "Members",
                newSchema: "MasterData");

            migrationBuilder.RenameColumn(
                name: "HeadsmanId",
                schema: "MasterData",
                table: "Villages",
                newName: "ChiefId1");

            migrationBuilder.RenameColumn(
                name: "ChiefId",
                schema: "MasterData",
                table: "Offices",
                newName: "ContactDetailsId");

            migrationBuilder.RenameIndex(
                name: "IX_TraditionalCouncilOffice_ChiefId",
                schema: "MasterData",
                table: "Offices",
                newName: "IX_Offices_ContactDetailsId");

            migrationBuilder.RenameColumn(
                name: "VillageId",
                schema: "MasterData",
                table: "Members",
                newName: "SpouseId");

            migrationBuilder.RenameColumn(
                name: "RelationshipToHeadOfHousehold",
                schema: "MasterData",
                table: "Members",
                newName: "LastName");

            migrationBuilder.AddColumn<Guid>(
                name: "CommunityMemberId",
                schema: "MasterData",
                table: "Headsman",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "AddressId",
                schema: "MasterData",
                table: "Offices",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TraditionalCouncilId",
                schema: "MasterData",
                table: "Offices",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "AddressId",
                schema: "MasterData",
                table: "Members",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "CommunityMemberId",
                schema: "MasterData",
                table: "Members",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ContactDetailsId",
                schema: "MasterData",
                table: "Members",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "FamilyId",
                schema: "MasterData",
                table: "Members",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddPrimaryKey(
                name: "PK_Headsman",
                schema: "MasterData",
                table: "Headsman",
                columns: new[] { "VillageId", "CommunityMemberId" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_Villages",
                schema: "MasterData",
                table: "Villages",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Offices",
                schema: "MasterData",
                table: "Offices",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Members",
                schema: "MasterData",
                table: "Members",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "addresses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PostalCode = table.Column<int>(type: "int", nullable: false),
                    Province = table.Column<int>(type: "int", nullable: false),
                    AddressType = table.Column<int>(type: "int", nullable: false),
                    StreetLine = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    city = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_addresses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Contacts",
                schema: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PrimaryCellphoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecondaryCellphoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Email = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Contacts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Families",
                schema: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Surname = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FamilyIdentifier = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    VillageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Families", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Families_Villages_VillageId",
                        column: x => x.VillageId,
                        principalSchema: "MasterData",
                        principalTable: "Villages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TraditionalCouncil",
                schema: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VillageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TraditionalCouncil", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TraditionalCouncil_Villages_VillageId",
                        column: x => x.VillageId,
                        principalSchema: "MasterData",
                        principalTable: "Villages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CouncilMembers",
                schema: "MasterData",
                columns: table => new
                {
                    TraditionalCouncilId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CommunityMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CouncilMembers", x => new { x.TraditionalCouncilId, x.CommunityMemberId });
                    table.ForeignKey(
                        name: "FK_CouncilMembers_Members_CommunityMemberId",
                        column: x => x.CommunityMemberId,
                        principalSchema: "MasterData",
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CouncilMembers_TraditionalCouncil_TraditionalCouncilId",
                        column: x => x.TraditionalCouncilId,
                        principalSchema: "MasterData",
                        principalTable: "TraditionalCouncil",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Headsman_CommunityMemberId",
                schema: "MasterData",
                table: "Headsman",
                column: "CommunityMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_Villages_ChiefId",
                schema: "MasterData",
                table: "Villages",
                column: "ChiefId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Villages_ChiefId1",
                schema: "MasterData",
                table: "Villages",
                column: "ChiefId1");

            migrationBuilder.CreateIndex(
                name: "IX_Offices_AddressId",
                schema: "MasterData",
                table: "Offices",
                column: "AddressId");

            migrationBuilder.CreateIndex(
                name: "IX_Offices_TraditionalCouncilId",
                schema: "MasterData",
                table: "Offices",
                column: "TraditionalCouncilId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Members_AddressId",
                schema: "MasterData",
                table: "Members",
                column: "AddressId");

            migrationBuilder.CreateIndex(
                name: "IX_Members_CommunityMemberId",
                schema: "MasterData",
                table: "Members",
                column: "CommunityMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_Members_ContactDetailsId",
                schema: "MasterData",
                table: "Members",
                column: "ContactDetailsId");

            migrationBuilder.CreateIndex(
                name: "IX_Members_FamilyId",
                schema: "MasterData",
                table: "Members",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_Members_SpouseId",
                schema: "MasterData",
                table: "Members",
                column: "SpouseId",
                unique: true,
                filter: "[SpouseId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembers_CommunityMemberId",
                schema: "MasterData",
                table: "CouncilMembers",
                column: "CommunityMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_Families_VillageId",
                schema: "MasterData",
                table: "Families",
                column: "VillageId");

            migrationBuilder.CreateIndex(
                name: "IX_TraditionalCouncil_VillageId",
                schema: "MasterData",
                table: "TraditionalCouncil",
                column: "VillageId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Headsman_Members_CommunityMemberId",
                schema: "MasterData",
                table: "Headsman",
                column: "CommunityMemberId",
                principalSchema: "MasterData",
                principalTable: "Members",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Headsman_Villages_VillageId",
                schema: "MasterData",
                table: "Headsman",
                column: "VillageId",
                principalSchema: "MasterData",
                principalTable: "Villages",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Members_Contacts_ContactDetailsId",
                schema: "MasterData",
                table: "Members",
                column: "ContactDetailsId",
                principalSchema: "MasterData",
                principalTable: "Contacts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Members_Families_FamilyId",
                schema: "MasterData",
                table: "Members",
                column: "FamilyId",
                principalSchema: "MasterData",
                principalTable: "Families",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Members_Members_CommunityMemberId",
                schema: "MasterData",
                table: "Members",
                column: "CommunityMemberId",
                principalSchema: "MasterData",
                principalTable: "Members",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Members_Members_SpouseId",
                schema: "MasterData",
                table: "Members",
                column: "SpouseId",
                principalSchema: "MasterData",
                principalTable: "Members",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Members_addresses_AddressId",
                schema: "MasterData",
                table: "Members",
                column: "AddressId",
                principalTable: "addresses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Offices_Contacts_ContactDetailsId",
                schema: "MasterData",
                table: "Offices",
                column: "ContactDetailsId",
                principalSchema: "MasterData",
                principalTable: "Contacts",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Offices_TraditionalCouncil_TraditionalCouncilId",
                schema: "MasterData",
                table: "Offices",
                column: "TraditionalCouncilId",
                principalSchema: "MasterData",
                principalTable: "TraditionalCouncil",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Offices_addresses_AddressId",
                schema: "MasterData",
                table: "Offices",
                column: "AddressId",
                principalTable: "addresses",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Villages_Chief_ChiefId1",
                schema: "MasterData",
                table: "Villages",
                column: "ChiefId1",
                principalSchema: "MasterData",
                principalTable: "Chief",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Villages_Members_ChiefId",
                schema: "MasterData",
                table: "Villages",
                column: "ChiefId",
                principalSchema: "MasterData",
                principalTable: "Members",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Headsman_Members_CommunityMemberId",
                schema: "MasterData",
                table: "Headsman");

            migrationBuilder.DropForeignKey(
                name: "FK_Headsman_Villages_VillageId",
                schema: "MasterData",
                table: "Headsman");

            migrationBuilder.DropForeignKey(
                name: "FK_Members_Contacts_ContactDetailsId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropForeignKey(
                name: "FK_Members_Families_FamilyId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropForeignKey(
                name: "FK_Members_Members_CommunityMemberId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropForeignKey(
                name: "FK_Members_Members_SpouseId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropForeignKey(
                name: "FK_Members_addresses_AddressId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropForeignKey(
                name: "FK_Offices_Contacts_ContactDetailsId",
                schema: "MasterData",
                table: "Offices");

            migrationBuilder.DropForeignKey(
                name: "FK_Offices_TraditionalCouncil_TraditionalCouncilId",
                schema: "MasterData",
                table: "Offices");

            migrationBuilder.DropForeignKey(
                name: "FK_Offices_addresses_AddressId",
                schema: "MasterData",
                table: "Offices");

            migrationBuilder.DropForeignKey(
                name: "FK_Villages_Chief_ChiefId1",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.DropForeignKey(
                name: "FK_Villages_Members_ChiefId",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.DropTable(
                name: "addresses");

            migrationBuilder.DropTable(
                name: "Contacts",
                schema: "MasterData");

            migrationBuilder.DropTable(
                name: "CouncilMembers",
                schema: "MasterData");

            migrationBuilder.DropTable(
                name: "Families",
                schema: "MasterData");

            migrationBuilder.DropTable(
                name: "TraditionalCouncil",
                schema: "MasterData");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Headsman",
                schema: "MasterData",
                table: "Headsman");

            migrationBuilder.DropIndex(
                name: "IX_Headsman_CommunityMemberId",
                schema: "MasterData",
                table: "Headsman");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Villages",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.DropIndex(
                name: "IX_Villages_ChiefId",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.DropIndex(
                name: "IX_Villages_ChiefId1",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Offices",
                schema: "MasterData",
                table: "Offices");

            migrationBuilder.DropIndex(
                name: "IX_Offices_AddressId",
                schema: "MasterData",
                table: "Offices");

            migrationBuilder.DropIndex(
                name: "IX_Offices_TraditionalCouncilId",
                schema: "MasterData",
                table: "Offices");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Members",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropIndex(
                name: "IX_Members_AddressId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropIndex(
                name: "IX_Members_CommunityMemberId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropIndex(
                name: "IX_Members_ContactDetailsId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropIndex(
                name: "IX_Members_FamilyId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropIndex(
                name: "IX_Members_SpouseId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "CommunityMemberId",
                schema: "MasterData",
                table: "Headsman");

            migrationBuilder.DropColumn(
                name: "AddressId",
                schema: "MasterData",
                table: "Offices");

            migrationBuilder.DropColumn(
                name: "TraditionalCouncilId",
                schema: "MasterData",
                table: "Offices");

            migrationBuilder.DropColumn(
                name: "AddressId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "CommunityMemberId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "ContactDetailsId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "FamilyId",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.RenameTable(
                name: "Villages",
                schema: "MasterData",
                newName: "Village",
                newSchema: "MasterData");

            migrationBuilder.RenameTable(
                name: "Offices",
                schema: "MasterData",
                newName: "TraditionalCouncilOffice",
                newSchema: "MasterData");

            migrationBuilder.RenameTable(
                name: "Members",
                schema: "MasterData",
                newName: "CommunityMember",
                newSchema: "MasterData");

            migrationBuilder.RenameColumn(
                name: "ChiefId1",
                schema: "MasterData",
                table: "Village",
                newName: "HeadsmanId");

            migrationBuilder.RenameColumn(
                name: "ContactDetailsId",
                schema: "MasterData",
                table: "TraditionalCouncilOffice",
                newName: "ChiefId");

            migrationBuilder.RenameIndex(
                name: "IX_Offices_ContactDetailsId",
                schema: "MasterData",
                table: "TraditionalCouncilOffice",
                newName: "IX_TraditionalCouncilOffice_ChiefId");

            migrationBuilder.RenameColumn(
                name: "SpouseId",
                schema: "MasterData",
                table: "CommunityMember",
                newName: "VillageId");

            migrationBuilder.RenameColumn(
                name: "LastName",
                schema: "MasterData",
                table: "CommunityMember",
                newName: "RelationshipToHeadOfHousehold");

            migrationBuilder.AddColumn<int>(
                name: "Gender",
                schema: "MasterData",
                table: "Headsman",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "IDNumber",
                schema: "MasterData",
                table: "Headsman",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LastName",
                schema: "MasterData",
                table: "Headsman",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Name",
                schema: "MasterData",
                table: "Headsman",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Tribe",
                schema: "MasterData",
                table: "Headsman",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Location",
                schema: "MasterData",
                table: "TraditionalCouncilOffice",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_Headsman",
                schema: "MasterData",
                table: "Headsman",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Village",
                schema: "MasterData",
                table: "Village",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_TraditionalCouncilOffice",
                schema: "MasterData",
                table: "TraditionalCouncilOffice",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_CommunityMember",
                schema: "MasterData",
                table: "CommunityMember",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    LastLoginDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Household",
                schema: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HeadOfHouseholdId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VillageId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Version = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Household", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Household_CommunityMember_HeadOfHouseholdId",
                        column: x => x.HeadOfHouseholdId,
                        principalSchema: "MasterData",
                        principalTable: "CommunityMember",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Household_Village_VillageId",
                        column: x => x.VillageId,
                        principalSchema: "MasterData",
                        principalTable: "Village",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Headsman_VillageId",
                schema: "MasterData",
                table: "Headsman",
                column: "VillageId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Village_ChiefId",
                schema: "MasterData",
                table: "Village",
                column: "ChiefId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityMember_HouseholdId",
                schema: "MasterData",
                table: "CommunityMember",
                column: "HouseholdId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityMember_VillageId",
                schema: "MasterData",
                table: "CommunityMember",
                column: "VillageId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Household_HeadOfHouseholdId",
                schema: "MasterData",
                table: "Household",
                column: "HeadOfHouseholdId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Household_VillageId",
                schema: "MasterData",
                table: "Household",
                column: "VillageId");

            migrationBuilder.AddForeignKey(
                name: "FK_CommunityMember_Household_HouseholdId",
                schema: "MasterData",
                table: "CommunityMember",
                column: "HouseholdId",
                principalSchema: "MasterData",
                principalTable: "Household",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CommunityMember_Village_VillageId",
                schema: "MasterData",
                table: "CommunityMember",
                column: "VillageId",
                principalSchema: "MasterData",
                principalTable: "Village",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Headsman_Village_VillageId",
                schema: "MasterData",
                table: "Headsman",
                column: "VillageId",
                principalSchema: "MasterData",
                principalTable: "Village",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_TraditionalCouncilOffice_Chief_ChiefId",
                schema: "MasterData",
                table: "TraditionalCouncilOffice",
                column: "ChiefId",
                principalSchema: "MasterData",
                principalTable: "Chief",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Village_Chief_ChiefId",
                schema: "MasterData",
                table: "Village",
                column: "ChiefId",
                principalSchema: "MasterData",
                principalTable: "Chief",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
