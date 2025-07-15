using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnhanceProj : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Beneficiaries",
                table: "Project",
                newName: "ProjectManagerCellphone");

            migrationBuilder.AddColumn<string>(
                name: "ProjectManager",
                table: "Project",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ProjectManager",
                table: "Project");

            migrationBuilder.RenameColumn(
                name: "ProjectManagerCellphone",
                table: "Project",
                newName: "Beneficiaries");
        }
    }
}
