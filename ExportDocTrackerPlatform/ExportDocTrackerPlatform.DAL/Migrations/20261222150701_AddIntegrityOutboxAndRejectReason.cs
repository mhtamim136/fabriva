using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExportDocTrackerPlatform.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddIntegrityOutboxAndRejectReason : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "shipment_amount",
                table: "shipments",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "event_type",
                table: "ledger_outbox",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30);

            migrationBuilder.AddColumn<Guid>(
                name: "aggregate_id",
                table: "ledger_outbox",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<long>(
                name: "sequence_number",
                table: "ledger_outbox",
                type: "bigint",
                nullable: false,
                defaultValue: 0L)
                .Annotation("SqlServer:Identity", "1, 1");

            migrationBuilder.AddColumn<string>(
                name: "canonical_data_json",
                table: "documents",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "data_hash",
                table: "documents",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "rejection_reason",
                table: "documents",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ledger_outbox_aggregate_id_sequence_number",
                table: "ledger_outbox",
                columns: new[] { "aggregate_id", "sequence_number" });

            migrationBuilder.CreateIndex(
                name: "IX_ledger_outbox_sequence_number",
                table: "ledger_outbox",
                column: "sequence_number",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ledger_outbox_aggregate_id_sequence_number",
                table: "ledger_outbox");

            migrationBuilder.DropIndex(
                name: "IX_ledger_outbox_sequence_number",
                table: "ledger_outbox");

            migrationBuilder.DropColumn(
                name: "shipment_amount",
                table: "shipments");

            migrationBuilder.DropColumn(
                name: "aggregate_id",
                table: "ledger_outbox");

            migrationBuilder.DropColumn(
                name: "sequence_number",
                table: "ledger_outbox");

            migrationBuilder.DropColumn(
                name: "canonical_data_json",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "data_hash",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "rejection_reason",
                table: "documents");

            migrationBuilder.AlterColumn<string>(
                name: "event_type",
                table: "ledger_outbox",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(40)",
                oldMaxLength: 40);
        }
    }
}
