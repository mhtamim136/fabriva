using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExportDocTrackerPlatform.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddHardeningConcurrencyLockout2faAndMetrics : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "failed_login_attempts",
                table: "Users",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "lockout_end_utc",
                table: "Users",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "totp_pending_secret_protected",
                table: "Users",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "totp_secret_protected",
                table: "Users",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "two_factor_enabled",
                table: "Users",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<byte[]>(
                name: "row_version",
                table: "shipments",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<byte[]>(
                name: "row_version",
                table: "export_orders",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<int>(
                name: "extracted_cartons",
                table: "documents",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "extracted_gross_weight_kg",
                table: "documents",
                type: "decimal(18,3)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "extracted_net_weight_kg",
                table: "documents",
                type: "decimal(18,3)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "extracted_quantity_pcs",
                table: "documents",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "row_version",
                table: "documents",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<byte[]>(
                name: "row_version",
                table: "buyers",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<byte[]>(
                name: "row_version",
                table: "banks",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "failed_login_attempts",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "lockout_end_utc",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "totp_pending_secret_protected",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "totp_secret_protected",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "two_factor_enabled",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "row_version",
                table: "shipments");

            migrationBuilder.DropColumn(
                name: "row_version",
                table: "export_orders");

            migrationBuilder.DropColumn(
                name: "extracted_cartons",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "extracted_gross_weight_kg",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "extracted_net_weight_kg",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "extracted_quantity_pcs",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "row_version",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "row_version",
                table: "buyers");

            migrationBuilder.DropColumn(
                name: "row_version",
                table: "banks");
        }
    }
}
