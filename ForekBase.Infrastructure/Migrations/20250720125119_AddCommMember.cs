using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ForekBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCommMember : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CommunityMemberId",
                schema: "MasterData",
                table: "CouncilMembers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CouncilMembers_CommunityMemberId",
                schema: "MasterData",
                table: "CouncilMembers",
                column: "CommunityMemberId");

            migrationBuilder.AddForeignKey(
                name: "FK_CouncilMembers_Members_CommunityMemberId",
                schema: "MasterData",
                table: "CouncilMembers",
                column: "CommunityMemberId",
                principalSchema: "MasterData",
                principalTable: "Members",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CouncilMembers_Members_CommunityMemberId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropIndex(
                name: "IX_CouncilMembers_CommunityMemberId",
                schema: "MasterData",
                table: "CouncilMembers");

            migrationBuilder.DropColumn(
                name: "CommunityMemberId",
                schema: "MasterData",
                table: "CouncilMembers");
        }
    }
}
