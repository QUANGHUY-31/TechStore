using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TechStoreWebApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCategoryHierarchyVisibility : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "sort_order",
                table: "categories",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "ix_categories_parent_sort_order",
                table: "categories",
                columns: new[] { "parent_id", "sort_order" });

            migrationBuilder.AddCheckConstraint(
                name: "ck_categories_parent_not_self",
                table: "categories",
                sql: "[parent_id] IS NULL OR [parent_id] <> [id]");

            migrationBuilder.AddCheckConstraint(
                name: "ck_categories_sort_order",
                table: "categories",
                sql: "[sort_order] >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_categories_parent_sort_order",
                table: "categories");

            migrationBuilder.DropCheckConstraint(
                name: "ck_categories_parent_not_self",
                table: "categories");

            migrationBuilder.DropCheckConstraint(
                name: "ck_categories_sort_order",
                table: "categories");

            migrationBuilder.DropColumn(
                name: "sort_order",
                table: "categories");
        }
    }
}
