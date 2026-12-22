using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExportDocTrackerPlatform.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddPrecheckLcTermsAndWaiver : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "lc_amount",
                table: "shipments",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "lc_anchored_at",
                table: "shipments",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "lc_anchored_by",
                table: "shipments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "lc_currency",
                table: "shipments",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "lc_data_hash",
                table: "shipments",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "lc_expiry_date",
                table: "shipments",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "lc_number",
                table: "shipments",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "lc_partial_shipment_allowed",
                table: "shipments",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "discrepancy_summary",
                table: "documents",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "precheck_status",
                table: "documents",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "system_data_matched",
                table: "documents",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "waived_at",
                table: "documents",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "waived_by_buyer",
                table: "documents",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "waived_by_user_id",
                table: "documents",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "waiver_note",
                table: "documents",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "lc_amount",
                table: "shipments");

            migrationBuilder.DropColumn(
                name: "lc_anchored_at",
                table: "shipments");

            migrationBuilder.DropColumn(
                name: "lc_anchored_by",
                table: "shipments");

            migrationBuilder.DropColumn(
                name: "lc_currency",
                table: "shipments");

            migrationBuilder.DropColumn(
                name: "lc_data_hash",
                table: "shipments");

            migrationBuilder.DropColumn(
                name: "lc_expiry_date",
                table: "shipments");

            migrationBuilder.DropColumn(
                name: "lc_number",
                table: "shipments");

            migrationBuilder.DropColumn(
                name: "lc_partial_shipment_allowed",
                table: "shipments");

            migrationBuilder.DropColumn(
                name: "discrepancy_summary",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "precheck_status",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "system_data_matched",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "waived_at",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "waived_by_buyer",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "waived_by_user_id",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "waiver_note",
                table: "documents");
        }
    }
}
