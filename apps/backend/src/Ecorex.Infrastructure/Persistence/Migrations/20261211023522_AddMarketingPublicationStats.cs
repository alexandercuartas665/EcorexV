using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMarketingPublicationStats : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "marketing_publication_stats",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    publication_id = table.Column<Guid>(type: "uuid", nullable: false),
                    vistas = table.Column<long>(type: "bigint", nullable: true),
                    alcance = table.Column<long>(type: "bigint", nullable: true),
                    me_gusta = table.Column<long>(type: "bigint", nullable: true),
                    comentarios = table.Column<long>(type: "bigint", nullable: true),
                    compartidos = table.Column<long>(type: "bigint", nullable: true),
                    guardados = table.Column<long>(type: "bigint", nullable: true),
                    actualizado_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    intento_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    error = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_marketing_publication_stats", x => x.id);
                    table.ForeignKey(
                        name: "fk_marketing_publication_stats_marketing_publications_publicat",
                        column: x => x.publication_id,
                        principalTable: "marketing_publications",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_marketing_publication_stats_publication_id",
                table: "marketing_publication_stats",
                column: "publication_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "marketing_publication_stats");
        }
    }
}
