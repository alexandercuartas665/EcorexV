using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddMarketingStatusViews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "marketing_publication_views",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    publication_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    external_message_id = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    viewer_jid = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    viewer_phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    visto_at_utc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_marketing_publication_views", x => x.id);
                    table.ForeignKey(
                        name: "fk_marketing_publication_views_marketing_publications_publication_id",
                        column: x => x.publication_id,
                        principalTable: "marketing_publications",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_marketing_publication_views_publication_id_viewer_jid",
                table: "marketing_publication_views",
                columns: new[] { "publication_id", "viewer_jid" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_marketing_publication_views_tenant_id_publication_id",
                table: "marketing_publication_views",
                columns: new[] { "tenant_id", "publication_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "marketing_publication_views");
        }
    }
}
