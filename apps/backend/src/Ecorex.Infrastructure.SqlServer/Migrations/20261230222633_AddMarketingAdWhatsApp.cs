using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddMarketingAdWhatsApp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "mensaje_bienvenida",
                table: "marketing_ad_campaigns",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "whats_app_line_id",
                table: "marketing_ad_campaigns",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "whats_app_numero",
                table: "marketing_ad_campaigns",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "origen_anuncio_at_utc",
                table: "conversations",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "origen_anuncio_id",
                table: "conversations",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "origen_anuncio_titulo",
                table: "conversations",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_conversations_tenant_id_origen_anuncio_id",
                table: "conversations",
                columns: new[] { "tenant_id", "origen_anuncio_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_conversations_tenant_id_origen_anuncio_id",
                table: "conversations");

            migrationBuilder.DropColumn(
                name: "mensaje_bienvenida",
                table: "marketing_ad_campaigns");

            migrationBuilder.DropColumn(
                name: "whats_app_line_id",
                table: "marketing_ad_campaigns");

            migrationBuilder.DropColumn(
                name: "whats_app_numero",
                table: "marketing_ad_campaigns");

            migrationBuilder.DropColumn(
                name: "origen_anuncio_at_utc",
                table: "conversations");

            migrationBuilder.DropColumn(
                name: "origen_anuncio_id",
                table: "conversations");

            migrationBuilder.DropColumn(
                name: "origen_anuncio_titulo",
                table: "conversations");
        }
    }
}
