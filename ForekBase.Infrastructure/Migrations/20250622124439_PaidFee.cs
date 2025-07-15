using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PaidFee : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "HasPaidInitiationFee",
                schema: "Tribal",
                table: "CircumcisionInitiate",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "MedicalExaminationFile",
                schema: "Tribal",
                table: "CircumcisionInitiate",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HasPaidInitiationFee",
                schema: "Tribal",
                table: "CircumcisionInitiate");

            migrationBuilder.DropColumn(
                name: "MedicalExaminationFile",
                schema: "Tribal",
                table: "CircumcisionInitiate");
        }
    }
}
