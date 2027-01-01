using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddPtRespuestaDian : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "xml_rechazado_en",
                table: "pt_encargos",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "pt_respuestas_dian",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    orden = table.Column<int>(type: "int", nullable: false),
                    version_publicada = table.Column<int>(type: "int", nullable: false),
                    paquete_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    nombre_xml = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    aceptada = table.Column<bool>(type: "bit", nullable: false),
                    errores_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    archivo_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    por = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    fecha = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_respuestas_dian", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_respuestas_dian_pt_archivos_archivo_id",
                        column: x => x.archivo_id,
                        principalTable: "pt_archivos",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_pt_respuestas_dian_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_pt_respuestas_dian_archivo_id",
                table: "pt_respuestas_dian",
                column: "archivo_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_respuestas_dian_encargo_id_orden",
                table: "pt_respuestas_dian",
                columns: new[] { "encargo_id", "orden" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pt_respuestas_dian");

            migrationBuilder.DropColumn(
                name: "xml_rechazado_en",
                table: "pt_encargos");
        }
    }
}
