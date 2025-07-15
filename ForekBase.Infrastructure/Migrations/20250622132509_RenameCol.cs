using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RenameCol : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "MedicalExaminationFile",
                schema: "Tribal",
                table: "CircumcisionInitiate",
                newName: "MedicalExaminationFilePath");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "MedicalExaminationFilePath",
                schema: "Tribal",
                table: "CircumcisionInitiate",
                newName: "MedicalExaminationFile");
        }
    }
}
