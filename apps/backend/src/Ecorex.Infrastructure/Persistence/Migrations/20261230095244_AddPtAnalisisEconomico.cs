using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPtAnalisisEconomico : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ajuste_repartido",
                table: "pt_parametros_anio",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "consulta_antes_de_cargar",
                table: "pt_parametros_anio",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "minimo_comparables",
                table: "pt_parametros_anio",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "rango_prestamos1125",
                table: "pt_parametros_anio",
                type: "boolean",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "pt_analisis",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    operacion_id = table.Column<Guid>(type: "uuid", nullable: true),
                    metodo = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: true),
                    pli = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    parte = table.Column<int>(type: "integer", nullable: false),
                    criterio_hechos = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    criterio_informacion = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    criterio_comparabilidad = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    criterio_ajustes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    descartes_json = table.Column<string>(type: "jsonb", nullable: false),
                    metodo_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    metodo_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ingresos = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: true),
                    costos = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: true),
                    costo_ventas = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: true),
                    activos = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: true),
                    fuente_cifras = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    indicador = table.Column<decimal>(type: "numeric(20,4)", precision: 20, scale: 4, nullable: true),
                    indicador_soporte = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    indicador_ajustado = table.Column<decimal>(type: "numeric(20,4)", precision: 20, scale: 4, nullable: true),
                    tipos_ajuste = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    ajustes_soporte = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    plurianual_motivo = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    segmentado = table.Column<bool>(type: "boolean", nullable: false),
                    seg_certificacion_id = table.Column<Guid>(type: "uuid", nullable: true),
                    seg_estados_id = table.Column<Guid>(type: "uuid", nullable: true),
                    seg_hojas_id = table.Column<Guid>(type: "uuid", nullable: true),
                    bien_basico = table.Column<bool>(type: "boolean", nullable: false),
                    politica_precio = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    formula_precio = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    fecha_fijacion = table.Column<DateOnly>(type: "date", nullable: true),
                    fuente_precio = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: true),
                    motivo_sin_pc = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    plazo_meses = table.Column<int>(type: "integer", nullable: true),
                    garantia = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    calificacion = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    solvencia = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ajuste_monto = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: true),
                    confirmado_soporte = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    confirmado_huella = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    confirmado_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    confirmado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_analisis", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_analisis_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_consultas_externas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<int>(type: "integer", nullable: false),
                    fuente = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    motivo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    estado = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    pedida_por_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pedida_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    pedida_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    decidida_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    decidida_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    motivo_decision = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_consultas_externas", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_consultas_externas_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_soportes_jnc",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    vinculado_id = table.Column<Guid>(type: "uuid", nullable: false),
                    funciones = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    activos = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    riesgos = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    costos = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    archivo_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_soportes_jnc", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_soportes_jnc_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_comparables",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    analisis_id = table.Column<Guid>(type: "uuid", nullable: false),
                    orden = table.Column<int>(type: "integer", nullable: false),
                    nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    valor = table.Column<decimal>(type: "numeric(20,4)", precision: 20, scale: 4, nullable: false),
                    anios = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    fuente = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    fecha_consulta = table.Column<DateOnly>(type: "date", nullable: true),
                    estado = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    archivo_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_comparables", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_comparables_pt_analisis_economicos_analisis_id",
                        column: x => x.analisis_id,
                        principalTable: "pt_analisis",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_comparable_cambios",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    comparable_id = table.Column<Guid>(type: "uuid", nullable: false),
                    estado = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    motivo = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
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
                    table.PrimaryKey("pk_pt_comparable_cambios", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_comparable_cambios_pt_comparables_comparable_id",
                        column: x => x.comparable_id,
                        principalTable: "pt_comparables",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_pt_analisis_encargo_id_tipo_operacion_id",
                table: "pt_analisis",
                columns: new[] { "encargo_id", "tipo", "operacion_id" });

            migrationBuilder.CreateIndex(
                name: "ix_pt_comparable_cambios_comparable_id",
                table: "pt_comparable_cambios",
                column: "comparable_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_comparables_analisis_id_orden",
                table: "pt_comparables",
                columns: new[] { "analisis_id", "orden" });

            migrationBuilder.CreateIndex(
                name: "ix_pt_consultas_externas_encargo_id_numero",
                table: "pt_consultas_externas",
                columns: new[] { "encargo_id", "numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_soportes_jnc_encargo_id_vinculado_id",
                table: "pt_soportes_jnc",
                columns: new[] { "encargo_id", "vinculado_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pt_comparable_cambios");

            migrationBuilder.DropTable(
                name: "pt_consultas_externas");

            migrationBuilder.DropTable(
                name: "pt_soportes_jnc");

            migrationBuilder.DropTable(
                name: "pt_comparables");

            migrationBuilder.DropTable(
                name: "pt_analisis");

            migrationBuilder.DropColumn(
                name: "ajuste_repartido",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "consulta_antes_de_cargar",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "minimo_comparables",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "rango_prestamos1125",
                table: "pt_parametros_anio");
        }
    }
}
