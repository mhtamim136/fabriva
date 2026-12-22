using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExportDocTrackerPlatform.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddExportOrderOwner : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "exporter_user_id",
                table: "export_orders",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_export_orders_exporter_user_id",
                table: "export_orders",
                column: "exporter_user_id");

            migrationBuilder.AddForeignKey(
                name: "FK_export_orders_Users_exporter_user_id",
                table: "export_orders",
                column: "exporter_user_id",
                principalTable: "Users",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_export_orders_Users_exporter_user_id",
                table: "export_orders");

            migrationBuilder.DropIndex(
                name: "IX_export_orders_exporter_user_id",
                table: "export_orders");

            migrationBuilder.DropColumn(
                name: "exporter_user_id",
                table: "export_orders");
        }
    }
}
