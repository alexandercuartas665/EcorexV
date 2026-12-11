using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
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
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    publication_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    vistas = table.Column<long>(type: "bigint", nullable: true),
                    alcance = table.Column<long>(type: "bigint", nullable: true),
                    me_gusta = table.Column<long>(type: "bigint", nullable: true),
                    comentarios = table.Column<long>(type: "bigint", nullable: true),
                    compartidos = table.Column<long>(type: "bigint", nullable: true),
                    guardados = table.Column<long>(type: "bigint", nullable: true),
                    actualizado_at_utc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    intento_at_utc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    error = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_marketing_publication_stats", x => x.id);
                    table.ForeignKey(
                        name: "fk_marketing_publication_stats_marketing_publications_publication_id",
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
