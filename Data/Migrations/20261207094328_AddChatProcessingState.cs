using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TechStoreWebApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddChatProcessingState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "pending_ai_message_id",
                table: "conversations",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "revision",
                table: "conversations",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateIndex(
                name: "ix_conversations_pending_ai_message_id",
                table: "conversations",
                column: "pending_ai_message_id",
                filter: "[pending_ai_message_id] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_conversations_pending_ai_message_id",
                table: "conversations");

            migrationBuilder.DropColumn(
                name: "pending_ai_message_id",
                table: "conversations");

            migrationBuilder.DropColumn(
                name: "revision",
                table: "conversations");
        }
    }
}
