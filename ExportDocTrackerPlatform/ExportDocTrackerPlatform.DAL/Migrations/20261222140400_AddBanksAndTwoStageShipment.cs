using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExportDocTrackerPlatform.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddBanksAndTwoStageShipment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "loading_approved_at",
                table: "shipments",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "loading_approved_by",
                table: "shipments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "advising_bank_id",
                table: "export_orders",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "issuing_bank_name",
                table: "export_orders",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "issuing_swift_bic",
                table: "export_orders",
                type: "nvarchar(11)",
                maxLength: 11,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "banks",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    swift_bic = table.Column<string>(type: "nvarchar(11)", maxLength: 11, nullable: false),
                    country = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    bank_type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_banks", x => x.id);
                    table.ForeignKey(
                        name: "FK_banks_Users_user_id",
                        column: x => x.user_id,
                        principalTable: "Users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_export_orders_advising_bank_id",
                table: "export_orders",
                column: "advising_bank_id");

            migrationBuilder.CreateIndex(
                name: "IX_banks_swift_bic",
                table: "banks",
                column: "swift_bic",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_banks_user_id",
                table: "banks",
                column: "user_id",
                unique: true,
                filter: "[user_id] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_export_orders_banks_advising_bank_id",
                table: "export_orders",
                column: "advising_bank_id",
                principalTable: "banks",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_export_orders_banks_advising_bank_id",
                table: "export_orders");

            migrationBuilder.DropTable(
                name: "banks");

            migrationBuilder.DropIndex(
                name: "IX_export_orders_advising_bank_id",
                table: "export_orders");

            migrationBuilder.DropColumn(
                name: "loading_approved_at",
                table: "shipments");

            migrationBuilder.DropColumn(
                name: "loading_approved_by",
                table: "shipments");

            migrationBuilder.DropColumn(
                name: "advising_bank_id",
                table: "export_orders");

            migrationBuilder.DropColumn(
                name: "issuing_bank_name",
                table: "export_orders");

            migrationBuilder.DropColumn(
                name: "issuing_swift_bic",
                table: "export_orders");
        }
    }
}
