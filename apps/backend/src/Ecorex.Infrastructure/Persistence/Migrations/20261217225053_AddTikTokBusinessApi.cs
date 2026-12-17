using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTikTokBusinessApi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "api_negocios",
                table: "tik_tok_app_configs",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "propiedad_archivo",
                table: "tik_tok_app_configs",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "propiedad_firma",
                table: "tik_tok_app_configs",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "propiedad_url",
                table: "tik_tok_app_configs",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "propiedad_verificada",
                table: "tik_tok_app_configs",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "api_negocios",
                table: "tik_tok_app_configs");

            migrationBuilder.DropColumn(
                name: "propiedad_archivo",
                table: "tik_tok_app_configs");

            migrationBuilder.DropColumn(
                name: "propiedad_firma",
                table: "tik_tok_app_configs");

            migrationBuilder.DropColumn(
                name: "propiedad_url",
                table: "tik_tok_app_configs");

            migrationBuilder.DropColumn(
                name: "propiedad_verificada",
                table: "tik_tok_app_configs");
        }
    }
}
