using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPtEmision : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "anios_conservacion",
                table: "pt_parametros_anio",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "cierre_exige_ultima",
                table: "pt_parametros_anio",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "dias_para_archivar",
                table: "pt_parametros_anio",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "cerrado_en",
                table: "pt_encargos",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "cerrado_por",
                table: "pt_encargos",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "emision_huella_json",
                table: "pt_encargos",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "motivo_version",
                table: "pt_encargos",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "pt_acuses",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    obligacion = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    orden = table.Column<int>(type: "integer", nullable: false),
                    version_publicada = table.Column<int>(type: "integer", nullable: false),
                    formulario = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    numero = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    presentada = table.Column<DateOnly>(type: "date", nullable: false),
                    extemporanea = table.Column<bool>(type: "boolean", nullable: false),
                    archivo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    por_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    fecha = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_acuses", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_acuses_pt_archivos_archivo_id",
                        column: x => x.archivo_id,
                        principalTable: "pt_archivos",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_pt_acuses_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_hallazgos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    capa = table.Column<int>(type: "integer", nullable: true),
                    numero = table.Column<int>(type: "integer", nullable: true),
                    severidad = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    tipo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    archivo_id = table.Column<Guid>(type: "uuid", nullable: true),
                    ubicacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    dice = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    evidencia = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    efecto = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    correccion = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    estado = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    resolucion = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    falta = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    del_sistema = table.Column<bool>(type: "boolean", nullable: false),
                    por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    fecha = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    resuelto_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    resuelto_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_hallazgos", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_hallazgos_pt_archivos_archivo_id",
                        column: x => x.archivo_id,
                        principalTable: "pt_archivos",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "fk_pt_hallazgos_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_publicaciones",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<int>(type: "integer", nullable: false),
                    motivo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    huella_json = table.Column<string>(type: "jsonb", nullable: false),
                    aprobada_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    aprobada_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    publicada_por_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    publicada_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    publicada_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    reemplazada_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ajuste = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: false),
                    ajuste_visto_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ajuste_visto_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_publicaciones", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_publicaciones_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_revisiones_calidad",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ronda = table.Column<int>(type: "integer", nullable: false),
                    para_version = table.Column<int>(type: "integer", nullable: false),
                    huella = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    hallazgos_json = table.Column<string>(type: "jsonb", nullable: false),
                    conclusion = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    informe_id = table.Column<Guid>(type: "uuid", nullable: false),
                    matriz_id = table.Column<Guid>(type: "uuid", nullable: false),
                    por_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    fecha = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_revisiones_calidad", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_revisiones_calidad_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_entregables",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    publicacion_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    bytes = table.Column<long>(type: "bigint", nullable: false),
                    sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    stored_file_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_entregables", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_entregables_pt_publicaciones_publicacion_id",
                        column: x => x.publicacion_id,
                        principalTable: "pt_publicaciones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_descargas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    entregable_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    creado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    vence_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    usos = table.Column<int>(type: "integer", nullable: false),
                    ultimo_uso = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ip = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_descargas", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_descargas_pt_entregables_entregable_id",
                        column: x => x.entregable_id,
                        principalTable: "pt_entregables",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_pt_acuses_archivo_id",
                table: "pt_acuses",
                column: "archivo_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_acuses_encargo_id_obligacion_orden",
                table: "pt_acuses",
                columns: new[] { "encargo_id", "obligacion", "orden" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_descargas_entregable_id",
                table: "pt_descargas",
                column: "entregable_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_entregables_publicacion_id_tipo",
                table: "pt_entregables",
                columns: new[] { "publicacion_id", "tipo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_hallazgos_archivo_id",
                table: "pt_hallazgos",
                column: "archivo_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_hallazgos_encargo_id_estado",
                table: "pt_hallazgos",
                columns: new[] { "encargo_id", "estado" });

            migrationBuilder.CreateIndex(
                name: "ix_pt_publicaciones_encargo_id_numero",
                table: "pt_publicaciones",
                columns: new[] { "encargo_id", "numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_revisiones_calidad_encargo_id_ronda",
                table: "pt_revisiones_calidad",
                columns: new[] { "encargo_id", "ronda" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pt_acuses");

            migrationBuilder.DropTable(
                name: "pt_descargas");

            migrationBuilder.DropTable(
                name: "pt_hallazgos");

            migrationBuilder.DropTable(
                name: "pt_revisiones_calidad");

            migrationBuilder.DropTable(
                name: "pt_entregables");

            migrationBuilder.DropTable(
                name: "pt_publicaciones");

            migrationBuilder.DropColumn(
                name: "anios_conservacion",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "cierre_exige_ultima",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "dias_para_archivar",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "cerrado_en",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "cerrado_por",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "emision_huella_json",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "motivo_version",
                table: "pt_encargos");
        }
    }
}
