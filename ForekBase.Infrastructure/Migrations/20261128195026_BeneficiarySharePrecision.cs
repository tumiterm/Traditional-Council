using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class BeneficiarySharePrecision : Migration
    {
        /// <inheritdoc />
        /// <summary>
        /// Narrows Beneficiaries.PercentageShare from the EF default decimal(18,2) to
        /// decimal(5,2), which is what a 0-100 percentage with two decimals needs.
        /// </summary>
        /// <remarks>
        /// EF warned on every startup that an unconfigured decimal may be silently truncated.
        /// ALTER COLUMN fails rather than truncating if a stored value will not fit, which it
        /// should not for a percentage, but check first:
        /// <code>
        /// SELECT [Id], [PercentageShare]
        /// FROM   [MasterData].[Beneficiaries]
        /// WHERE  [PercentageShare] IS NOT NULL AND ABS([PercentageShare]) >= 1000;
        /// </code>
        /// </remarks>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "PercentageShare",
                schema: "MasterData",
                table: "Beneficiaries",
                type: "decimal(5,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "PercentageShare",
                schema: "MasterData",
                table: "Beneficiaries",
                type: "decimal(18,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldNullable: true);
        }
    }
}
