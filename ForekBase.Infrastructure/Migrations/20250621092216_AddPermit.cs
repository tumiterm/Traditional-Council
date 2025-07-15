using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPermit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsRegistered",
                schema: "Tribal",
                table: "InitiationSchool");

            migrationBuilder.RenameColumn(
                name: "Permit",
                schema: "Tribal",
                table: "InitiationSchool",
                newName: "AdminRemarks");

            migrationBuilder.AddColumn<DateTime>(
                name: "DateApproved",
                schema: "Tribal",
                table: "InitiationSchool",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DateRegistered",
                schema: "Tribal",
                table: "InitiationSchool",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "FatalityDetail",
                schema: "Tribal",
                table: "CircumcisionInitiate",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "InitiationSchoolPermitDocument",
                schema: "Tribal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InitiationSchoolId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FilePath = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UploadedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ModifiedOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InitiationSchoolPermitDocument", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InitiationSchoolPermitDocument_InitiationSchool_InitiationSchoolId",
                        column: x => x.InitiationSchoolId,
                        principalSchema: "Tribal",
                        principalTable: "InitiationSchool",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InitiationSchoolPermitDocument_InitiationSchoolId",
                schema: "Tribal",
                table: "InitiationSchoolPermitDocument",
                column: "InitiationSchoolId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InitiationSchoolPermitDocument",
                schema: "Tribal");

            migrationBuilder.DropColumn(
                name: "DateApproved",
                schema: "Tribal",
                table: "InitiationSchool");

            migrationBuilder.DropColumn(
                name: "DateRegistered",
                schema: "Tribal",
                table: "InitiationSchool");

            migrationBuilder.DropColumn(
                name: "FatalityDetail",
                schema: "Tribal",
                table: "CircumcisionInitiate");

            migrationBuilder.RenameColumn(
                name: "AdminRemarks",
                schema: "Tribal",
                table: "InitiationSchool",
                newName: "Permit");

            migrationBuilder.AddColumn<bool>(
                name: "IsRegistered",
                schema: "Tribal",
                table: "InitiationSchool",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }
    }
}
