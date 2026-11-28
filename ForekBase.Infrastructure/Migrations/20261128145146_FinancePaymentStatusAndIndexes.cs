using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FinancePaymentStatusAndIndexes : Migration
    {
        /// <inheritdoc />
        /// <summary>
        /// Adds the payment lifecycle columns, sizes the Payment text columns, indexes the
        /// finance lookups, and repairs the data those changes depend on.
        /// </summary>
        /// <remarks>
        /// Existing payments are backfilled to Completed, and duplicate or missing
        /// transaction numbers are replaced with unique PAY-LEGACY-* values (the original
        /// is appended to Notes) so the unique index can be created. Review the affected
        /// rows first:
        /// <code>
        /// SELECT [TransactionNumber], COUNT(*) AS Occurrences
        /// FROM   [Finance].[Payment]
        /// GROUP  BY [TransactionNumber]
        /// HAVING COUNT(*) > 1;
        /// </code>
        /// </remarks>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "TransactionNumber",
                schema: "Finance",
                table: "Payment",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ReferenceNumber",
                schema: "Finance",
                table: "Payment",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "Finance",
                table: "Payment",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ConfirmedOn",
                schema: "Finance",
                table: "Payment",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "GatewayReference",
                schema: "Finance",
                table: "Payment",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                schema: "Finance",
                table: "Payment",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // ---------------------------------------------------------------------
            // Data repair, before the unique index is created.
            // ---------------------------------------------------------------------

            // 1. Existing payments predate the Status column and were, by definition,
            //    captured as settled. Leaving them at the default (0 = Pending) would
            //    make them stop counting towards their levies.
            migrationBuilder.Sql(@"
                UPDATE [Finance].[Payment]
                SET    [Status]      = 1,                 -- ePaymentStatus.Completed
                       [ConfirmedOn] = [PaymentDate]
                WHERE  [Status] = 0;");

            // 2. TransactionNumber was previously a random integer between 1 and 98, so
            //    the same value was reused constantly. Give every duplicate, blank and
            //    null a unique, traceable value so the unique index can be created.
            //    The original value is preserved in Notes for audit.
            migrationBuilder.Sql(@"
                WITH ranked AS (
                    SELECT  [Id],
                            [TransactionNumber],
                            ROW_NUMBER() OVER (
                                PARTITION BY [TransactionNumber]
                                ORDER BY     [PaymentDate], [Id]) AS rn
                    FROM    [Finance].[Payment]
                    WHERE   [TransactionNumber] IS NOT NULL
                      AND   LTRIM(RTRIM([TransactionNumber])) <> ''
                )
                UPDATE  p
                SET     p.[Notes] = LEFT(
                            CASE WHEN p.[Notes] IS NULL OR p.[Notes] = ''
                                 THEN ''
                                 ELSE p.[Notes] + ' | '
                            END
                            + '[migrated] previous transaction number: '
                            + ISNULL(r.[TransactionNumber], '(none)'), 500),
                        p.[TransactionNumber] =
                            'PAY-LEGACY-' + RIGHT(REPLACE(CONVERT(varchar(36), p.[Id]), '-', ''), 12)
                FROM    [Finance].[Payment] p
                JOIN    ranked r ON r.[Id] = p.[Id]
                WHERE   r.rn > 1;");

            migrationBuilder.Sql(@"
                UPDATE [Finance].[Payment]
                SET    [TransactionNumber] =
                           'PAY-LEGACY-' + RIGHT(REPLACE(CONVERT(varchar(36), [Id]), '-', ''), 12)
                WHERE  [TransactionNumber] IS NULL
                   OR  LTRIM(RTRIM([TransactionNumber])) = '';");

            migrationBuilder.CreateIndex(
                name: "IX_Payment_TransactionNumber",
                schema: "Finance",
                table: "Payment",
                column: "TransactionNumber",
                unique: true,
                filter: "[TransactionNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityMemberLevy_CommunityMemberId_LevyId",
                schema: "Finance",
                table: "CommunityMemberLevy",
                columns: new[] { "CommunityMemberId", "LevyId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Payment_TransactionNumber",
                schema: "Finance",
                table: "Payment");

            migrationBuilder.DropIndex(
                name: "IX_CommunityMemberLevy_CommunityMemberId_LevyId",
                schema: "Finance",
                table: "CommunityMemberLevy");

            migrationBuilder.DropColumn(
                name: "ConfirmedOn",
                schema: "Finance",
                table: "Payment");

            migrationBuilder.DropColumn(
                name: "GatewayReference",
                schema: "Finance",
                table: "Payment");

            migrationBuilder.DropColumn(
                name: "Status",
                schema: "Finance",
                table: "Payment");

            migrationBuilder.AlterColumn<string>(
                name: "TransactionNumber",
                schema: "Finance",
                table: "Payment",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(64)",
                oldMaxLength: 64,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ReferenceNumber",
                schema: "Finance",
                table: "Payment",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(64)",
                oldMaxLength: 64,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Notes",
                schema: "Finance",
                table: "Payment",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500,
                oldNullable: true);
        }
    }
}
