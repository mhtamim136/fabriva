using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExportDocTrackerPlatform.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddBuyerOwnerAnd2faRecovery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "two_factor_recovery_codes_hash",
                table: "Users",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "exporter_user_id",
                table: "buyers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_buyers_exporter_user_id",
                table: "buyers",
                column: "exporter_user_id");

            migrationBuilder.AddForeignKey(
                name: "FK_buyers_Users_exporter_user_id",
                table: "buyers",
                column: "exporter_user_id",
                principalTable: "Users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_buyers_Users_exporter_user_id",
                table: "buyers");

            migrationBuilder.DropIndex(
                name: "IX_buyers_exporter_user_id",
                table: "buyers");

            migrationBuilder.DropColumn(
                name: "two_factor_recovery_codes_hash",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "exporter_user_id",
                table: "buyers");
        }
    }
}
