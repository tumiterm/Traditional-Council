using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddFinanceCircumc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Tribal");

            migrationBuilder.EnsureSchema(
                name: "Finance");

            migrationBuilder.CreateTable(
                name: "InitiationSchool",
                schema: "Tribal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    VillageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LeadInstructorName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OperatingFrom = table.Column<DateTime>(type: "datetime2", nullable: true),
                    OperatingTo = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ContactId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Permit = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsRegistered = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InitiationSchool", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InitiationSchool_Contacts_ContactId",
                        column: x => x.ContactId,
                        principalSchema: "Correspondence",
                        principalTable: "Contacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InitiationSchool_Villages_VillageId",
                        column: x => x.VillageId,
                        principalSchema: "MasterData",
                        principalTable: "Villages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Levy",
                schema: "Finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    IsRecurring = table.Column<bool>(type: "bit", nullable: false),
                    Frequency = table.Column<int>(type: "int", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Levy", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CircumcisionInitiate",
                schema: "Tribal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CommunityMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DateRegistered = table.Column<DateTime>(type: "datetime2", nullable: false),
                    InitiationStartDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    InitiationEndDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    InitiationSchoolId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IsParentalConsentGranted = table.Column<bool>(type: "bit", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CircumcisionInitiate", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CircumcisionInitiate_InitiationSchool_InitiationSchoolId",
                        column: x => x.InitiationSchoolId,
                        principalSchema: "Tribal",
                        principalTable: "InitiationSchool",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CircumcisionInitiate_Members_CommunityMemberId",
                        column: x => x.CommunityMemberId,
                        principalSchema: "MasterData",
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CommunityMemberLevy",
                schema: "Finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CommunityMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LevyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DueDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsPaid = table.Column<bool>(type: "bit", nullable: false),
                    PaidDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommunityMemberLevy", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommunityMemberLevy_Levy_LevyId",
                        column: x => x.LevyId,
                        principalSchema: "Finance",
                        principalTable: "Levy",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CommunityMemberLevy_Members_CommunityMemberId",
                        column: x => x.CommunityMemberId,
                        principalSchema: "MasterData",
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Payment",
                schema: "Finance",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CommunityMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CommunityMemberLevyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PaymentDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PaymentMethod = table.Column<int>(type: "int", nullable: false),
                    ReferenceNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Payment", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Payment_CommunityMemberLevy_CommunityMemberLevyId",
                        column: x => x.CommunityMemberLevyId,
                        principalSchema: "Finance",
                        principalTable: "CommunityMemberLevy",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Payment_Members_CommunityMemberId",
                        column: x => x.CommunityMemberId,
                        principalSchema: "MasterData",
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CircumcisionInitiate_CommunityMemberId",
                schema: "Tribal",
                table: "CircumcisionInitiate",
                column: "CommunityMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_CircumcisionInitiate_InitiationSchoolId",
                schema: "Tribal",
                table: "CircumcisionInitiate",
                column: "InitiationSchoolId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityMemberLevy_CommunityMemberId",
                schema: "Finance",
                table: "CommunityMemberLevy",
                column: "CommunityMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityMemberLevy_LevyId",
                schema: "Finance",
                table: "CommunityMemberLevy",
                column: "LevyId");

            migrationBuilder.CreateIndex(
                name: "IX_InitiationSchool_ContactId",
                schema: "Tribal",
                table: "InitiationSchool",
                column: "ContactId");

            migrationBuilder.CreateIndex(
                name: "IX_InitiationSchool_VillageId",
                schema: "Tribal",
                table: "InitiationSchool",
                column: "VillageId");

            migrationBuilder.CreateIndex(
                name: "IX_Payment_CommunityMemberId",
                schema: "Finance",
                table: "Payment",
                column: "CommunityMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_Payment_CommunityMemberLevyId",
                schema: "Finance",
                table: "Payment",
                column: "CommunityMemberLevyId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CircumcisionInitiate",
                schema: "Tribal");

            migrationBuilder.DropTable(
                name: "Payment",
                schema: "Finance");

            migrationBuilder.DropTable(
                name: "InitiationSchool",
                schema: "Tribal");

            migrationBuilder.DropTable(
                name: "CommunityMemberLevy",
                schema: "Finance");

            migrationBuilder.DropTable(
                name: "Levy",
                schema: "Finance");
        }
    }
}
