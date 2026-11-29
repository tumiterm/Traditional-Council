using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class VillageFieldLengthsAndCodeIndex : Migration
    {
        /// <inheritdoc />
        /// <summary>
        /// Sizes the Villages text columns and makes Code unique.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Village codes were previously generated as $"VIL{Random.Next(100, 900001)}",
        /// overwriting whatever the user typed and never checked for uniqueness, so
        /// duplicates are possible. EF filters the unique index to non-null values, so
        /// villages with no code are fine, but duplicate codes would stop the index being
        /// created — they are suffixed below before it is.
        /// </para>
        /// <para>Review them first:</para>
        /// <code>
        /// SELECT [Code], COUNT(*) AS Occurrences
        /// FROM   [MasterData].[Villages]
        /// WHERE  [Code] IS NOT NULL
        /// GROUP  BY [Code]
        /// HAVING COUNT(*) > 1;
        /// </code>
        /// </remarks>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Region",
                schema: "MasterData",
                table: "Villages",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "MasterData",
                table: "Villages",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Moto",
                schema: "MasterData",
                table: "Villages",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LogoUrl",
                schema: "MasterData",
                table: "Villages",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "MasterData",
                table: "Villages",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "MasterData",
                table: "Villages",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            // Make duplicate codes unique before the index is created, keeping the oldest
            // village on the original code. Truncated to the new 20-character limit.
            migrationBuilder.Sql(@"
                WITH ranked AS (
                    SELECT  [Id],
                            [Code],
                            ROW_NUMBER() OVER (PARTITION BY [Code] ORDER BY [CreatedOn], [Id]) AS rn
                    FROM    [MasterData].[Villages]
                    WHERE   [Code] IS NOT NULL
                )
                UPDATE  v
                SET     v.[Code] = LEFT(r.[Code], 14) + '-' + CAST(r.rn AS varchar(5))
                FROM    [MasterData].[Villages] v
                JOIN    ranked r ON r.[Id] = v.[Id]
                WHERE   r.rn > 1;");

            migrationBuilder.CreateIndex(
                name: "IX_Villages_Code",
                schema: "MasterData",
                table: "Villages",
                column: "Code",
                unique: true,
                filter: "[Code] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Villages_Code",
                schema: "MasterData",
                table: "Villages");

            migrationBuilder.AlterColumn<string>(
                name: "Region",
                schema: "MasterData",
                table: "Villages",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "MasterData",
                table: "Villages",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Moto",
                schema: "MasterData",
                table: "Villages",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LogoUrl",
                schema: "MasterData",
                table: "Villages",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(300)",
                oldMaxLength: 300,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "MasterData",
                table: "Villages",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                schema: "MasterData",
                table: "Villages",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20,
                oldNullable: true);
        }
    }
}
