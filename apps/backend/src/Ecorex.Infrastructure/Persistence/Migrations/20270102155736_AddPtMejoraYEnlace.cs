using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPtMejoraYEnlace : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "dias_traduccion",
                table: "pt_parametros_anio",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "encargos_alerta",
                table: "pt_parametros_anio",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "horas_enlace",
                table: "pt_parametros_anio",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "xml_cbc",
                table: "pt_parametros_anio",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "maestro_ingles",
                table: "pt_encargos",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "traduccion_pedida",
                table: "pt_encargos",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "traduccion_vence",
                table: "pt_encargos",
                type: "date",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "pt_enlaces_aprobacion",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    para_tenant_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    para = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    creado_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    creado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    vence_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    cerrado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    resultado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_enlaces_aprobacion", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_enlaces_aprobacion_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_propuestas_mejora",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    seccion = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    texto = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    encargos = table.Column<int>(type: "integer", nullable: false),
                    estado = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    version_biblioteca = table.Column<int>(type: "integer", nullable: true),
                    propuesta_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    propuesta_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_propuestas_mejora", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_pt_enlaces_aprobacion_encargo_id",
                table: "pt_enlaces_aprobacion",
                column: "encargo_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_propuestas_mejora_tenant_id_tipo",
                table: "pt_propuestas_mejora",
                columns: new[] { "tenant_id", "tipo" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pt_enlaces_aprobacion");

            migrationBuilder.DropTable(
                name: "pt_propuestas_mejora");

            migrationBuilder.DropColumn(
                name: "dias_traduccion",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "encargos_alerta",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "horas_enlace",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "xml_cbc",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "maestro_ingles",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "traduccion_pedida",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "traduccion_vence",
                table: "pt_encargos");
        }
    }
}
