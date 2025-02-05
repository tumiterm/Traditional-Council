using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialMigr : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Answer_Questions_QuestionId",
                table: "Answer");

            migrationBuilder.DropForeignKey(
                name: "FK_Questions_Surveys_SurveyId",
                table: "Questions");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Surveys",
                table: "Surveys");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Questions",
                table: "Questions");

            migrationBuilder.EnsureSchema(
                name: "MasterData");

            migrationBuilder.EnsureSchema(
                name: "Test");

            migrationBuilder.RenameTable(
                name: "Surveys",
                newName: "Survey",
                newSchema: "Test");

            migrationBuilder.RenameTable(
                name: "Questions",
                newName: "Question",
                newSchema: "Test");

            migrationBuilder.RenameIndex(
                name: "IX_Questions_SurveyId",
                schema: "Test",
                table: "Question",
                newName: "IX_Question_SurveyId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Survey",
                schema: "Test",
                table: "Survey",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Question",
                schema: "Test",
                table: "Question",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "Chief",
                schema: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LastName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IDNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Gender = table.Column<int>(type: "int", nullable: false),
                    Tribe = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Chief", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TraditionalCouncilOffice",
                schema: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Location = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ChiefId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TraditionalCouncilOffice", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TraditionalCouncilOffice_Chief_ChiefId",
                        column: x => x.ChiefId,
                        principalSchema: "MasterData",
                        principalTable: "Chief",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Village",
                schema: "MasterData",
                columns: table => new
                {
                    VillageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LandHectares = table.Column<double>(type: "float", nullable: false),
                    Population = table.Column<int>(type: "int", nullable: false),
                    ChiefId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Village", x => x.VillageId);
                    table.ForeignKey(
                        name: "FK_Village_Chief_ChiefId",
                        column: x => x.ChiefId,
                        principalSchema: "MasterData",
                        principalTable: "Chief",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Headsman",
                schema: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LastName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IDNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Gender = table.Column<int>(type: "int", nullable: false),
                    Tribe = table.Column<int>(type: "int", nullable: false),
                    VillageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Headsman", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Headsman_Village_VillageId",
                        column: x => x.VillageId,
                        principalSchema: "MasterData",
                        principalTable: "Village",
                        principalColumn: "VillageId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CommunityMember",
                schema: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HouseholdId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DateOfBirth = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RelationshipToHeadOfHousehold = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    VillageId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommunityMember", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommunityMember_Village_VillageId",
                        column: x => x.VillageId,
                        principalSchema: "MasterData",
                        principalTable: "Village",
                        principalColumn: "VillageId");
                });

            migrationBuilder.CreateTable(
                name: "Household",
                schema: "MasterData",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    HeadOfHouseholdId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VillageId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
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
                        principalColumn: "VillageId");
                });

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
                name: "IX_Headsman_VillageId",
                schema: "MasterData",
                table: "Headsman",
                column: "VillageId",
                unique: true);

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

            migrationBuilder.CreateIndex(
                name: "IX_TraditionalCouncilOffice_ChiefId",
                schema: "MasterData",
                table: "TraditionalCouncilOffice",
                column: "ChiefId");

            migrationBuilder.CreateIndex(
                name: "IX_Village_ChiefId",
                schema: "MasterData",
                table: "Village",
                column: "ChiefId");

            migrationBuilder.AddForeignKey(
                name: "FK_Answer_Question_QuestionId",
                table: "Answer",
                column: "QuestionId",
                principalSchema: "Test",
                principalTable: "Question",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Question_Survey_SurveyId",
                schema: "Test",
                table: "Question",
                column: "SurveyId",
                principalSchema: "Test",
                principalTable: "Survey",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CommunityMember_Household_HouseholdId",
                schema: "MasterData",
                table: "CommunityMember",
                column: "HouseholdId",
                principalSchema: "MasterData",
                principalTable: "Household",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Answer_Question_QuestionId",
                table: "Answer");

            migrationBuilder.DropForeignKey(
                name: "FK_Question_Survey_SurveyId",
                schema: "Test",
                table: "Question");

            migrationBuilder.DropForeignKey(
                name: "FK_CommunityMember_Household_HouseholdId",
                schema: "MasterData",
                table: "CommunityMember");

            migrationBuilder.DropTable(
                name: "Headsman",
                schema: "MasterData");

            migrationBuilder.DropTable(
                name: "TraditionalCouncilOffice",
                schema: "MasterData");

            migrationBuilder.DropTable(
                name: "Household",
                schema: "MasterData");

            migrationBuilder.DropTable(
                name: "CommunityMember",
                schema: "MasterData");

            migrationBuilder.DropTable(
                name: "Village",
                schema: "MasterData");

            migrationBuilder.DropTable(
                name: "Chief",
                schema: "MasterData");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Survey",
                schema: "Test",
                table: "Survey");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Question",
                schema: "Test",
                table: "Question");

            migrationBuilder.RenameTable(
                name: "Survey",
                schema: "Test",
                newName: "Surveys");

            migrationBuilder.RenameTable(
                name: "Question",
                schema: "Test",
                newName: "Questions");

            migrationBuilder.RenameIndex(
                name: "IX_Question_SurveyId",
                table: "Questions",
                newName: "IX_Questions_SurveyId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Surveys",
                table: "Surveys",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Questions",
                table: "Questions",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Answer_Questions_QuestionId",
                table: "Answer",
                column: "QuestionId",
                principalTable: "Questions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Questions_Surveys_SurveyId",
                table: "Questions",
                column: "SurveyId",
                principalTable: "Surveys",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
