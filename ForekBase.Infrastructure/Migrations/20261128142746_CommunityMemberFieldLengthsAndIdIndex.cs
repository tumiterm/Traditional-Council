using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CommunityMemberFieldLengthsAndIdIndex : Migration
    {
        /// <inheritdoc />
        /// <summary>
        /// Narrows the Members text columns from nvarchar(max) to sized columns and indexes
        /// IDNumber, which callers search on.
        /// </summary>
        /// <remarks>
        /// <para>
        /// ALTER COLUMN fails rather than truncating if any existing value is longer than the
        /// new length, so this migration is safe but can stop a deployment. Check first:
        /// </para>
        /// <code>
        /// SELECT Id, LEN(FullName) AS FullNameLen, LEN(LastName) AS LastNameLen,
        ///        LEN(IDNumber) AS IDNumberLen, LEN(Occupation) AS OccupationLen, LEN(Name) AS NameLen
        /// FROM   MasterData.Members
        /// WHERE  LEN(FullName) > 100 OR LEN(LastName) > 100 OR LEN(IDNumber) > 32
        ///     OR LEN(Occupation) > 100 OR LEN(Name) > 200;
        /// </code>
        /// <para>
        /// The index is intentionally non-unique: an ID number is unique per tenant rather
        /// than globally, and existing data may already contain duplicates.
        /// </para>
        /// </remarks>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Occupation",
                schema: "MasterData",
                table: "Members",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "MasterData",
                table: "Members",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LastName",
                schema: "MasterData",
                table: "Members",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "IDNumber",
                schema: "MasterData",
                table: "Members",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "FullName",
                schema: "MasterData",
                table: "Members",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Members_IDNumber",
                schema: "MasterData",
                table: "Members",
                column: "IDNumber");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Members_IDNumber",
                schema: "MasterData",
                table: "Members");

            migrationBuilder.AlterColumn<string>(
                name: "Occupation",
                schema: "MasterData",
                table: "Members",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                schema: "MasterData",
                table: "Members",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LastName",
                schema: "MasterData",
                table: "Members",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "IDNumber",
                schema: "MasterData",
                table: "Members",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(32)",
                oldMaxLength: 32,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "FullName",
                schema: "MasterData",
                table: "Members",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);
        }
    }
}
