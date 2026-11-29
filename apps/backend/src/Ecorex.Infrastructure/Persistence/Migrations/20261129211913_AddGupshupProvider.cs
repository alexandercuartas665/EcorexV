using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGupshupProvider : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "gupshup_api_key_encrypted",
                table: "whats_app_lines",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "gupshup_app_id",
                table: "whats_app_lines",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "gupshup_app_name",
                table: "whats_app_lines",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "gupshup_mode",
                table: "whats_app_lines",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "gupshup_source_phone",
                table: "whats_app_lines",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "gupshup_webhook_token_encrypted",
                table: "whats_app_lines",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "gupshup_api_key_encrypted",
                table: "whats_app_lines");

            migrationBuilder.DropColumn(
                name: "gupshup_app_id",
                table: "whats_app_lines");

            migrationBuilder.DropColumn(
                name: "gupshup_app_name",
                table: "whats_app_lines");

            migrationBuilder.DropColumn(
                name: "gupshup_mode",
                table: "whats_app_lines");

            migrationBuilder.DropColumn(
                name: "gupshup_source_phone",
                table: "whats_app_lines");

            migrationBuilder.DropColumn(
                name: "gupshup_webhook_token_encrypted",
                table: "whats_app_lines");
        }
    }
}
