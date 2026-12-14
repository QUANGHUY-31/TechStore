using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TechStoreWebApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddReturnRejectionReason : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "rejection_reason",
                table: "returns",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "rejection_reason",
                table: "returns");
        }
    }
}
