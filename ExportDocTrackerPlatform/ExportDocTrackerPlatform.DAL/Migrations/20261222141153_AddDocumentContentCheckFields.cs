using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExportDocTrackerPlatform.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddDocumentContentCheckFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "content_check_note",
                table: "documents",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "requires_manual_review",
                table: "documents",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "content_check_note",
                table: "documents");

            migrationBuilder.DropColumn(
                name: "requires_manual_review",
                table: "documents");
        }
    }
}
