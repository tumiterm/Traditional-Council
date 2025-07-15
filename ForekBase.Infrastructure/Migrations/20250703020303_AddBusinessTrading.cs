using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBusinessTrading : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Trading");

            migrationBuilder.CreateTable(
                name: "SpazaHawker",
                schema: "Trading",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CommunityMemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContactId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ServiceProvidersId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AddressId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsNewBusiness = table.Column<bool>(type: "bit", nullable: false),
                    NumberOfYearsTrading = table.Column<int>(type: "int", nullable: false),
                    TradingAreaStreet = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ShopSize = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SiteDevelopmentPlan = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsRequireParkingAndDropOff = table.Column<bool>(type: "bit", nullable: false),
                    PermitNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    BlockDermacationNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TypeOfGoodsServicesTraded = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NumberOfDaysPerWeek = table.Column<int>(type: "int", nullable: false),
                    Facility = table.Column<int>(type: "int", nullable: false),
                    WrittenMotivation = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SpazaHawker", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SpazaHawker_Addresses_AddressId",
                        column: x => x.AddressId,
                        principalSchema: "Location",
                        principalTable: "Addresses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SpazaHawker_Contacts_ContactId",
                        column: x => x.ContactId,
                        principalSchema: "Correspondence",
                        principalTable: "Contacts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SpazaHawker_Members_CommunityMemberId",
                        column: x => x.CommunityMemberId,
                        principalSchema: "MasterData",
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SpazaHawker_ServiceProviders_ServiceProvidersId",
                        column: x => x.ServiceProvidersId,
                        principalTable: "ServiceProviders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BusinessHour",
                schema: "Trading",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Day = table.Column<int>(type: "int", nullable: false),
                    OpenTime = table.Column<TimeSpan>(type: "time", nullable: false),
                    CloseTime = table.Column<TimeSpan>(type: "time", nullable: false),
                    SpazaHawkerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BusinessHour", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BusinessHour_SpazaHawker_SpazaHawkerId",
                        column: x => x.SpazaHawkerId,
                        principalSchema: "Trading",
                        principalTable: "SpazaHawker",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_BusinessHour_SpazaHawkerId",
                schema: "Trading",
                table: "BusinessHour",
                column: "SpazaHawkerId");

            migrationBuilder.CreateIndex(
                name: "IX_SpazaHawker_AddressId",
                schema: "Trading",
                table: "SpazaHawker",
                column: "AddressId");

            migrationBuilder.CreateIndex(
                name: "IX_SpazaHawker_CommunityMemberId",
                schema: "Trading",
                table: "SpazaHawker",
                column: "CommunityMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_SpazaHawker_ContactId",
                schema: "Trading",
                table: "SpazaHawker",
                column: "ContactId");

            migrationBuilder.CreateIndex(
                name: "IX_SpazaHawker_ServiceProvidersId",
                schema: "Trading",
                table: "SpazaHawker",
                column: "ServiceProvidersId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BusinessHour",
                schema: "Trading");

            migrationBuilder.DropTable(
                name: "SpazaHawker",
                schema: "Trading");
        }
    }
}
