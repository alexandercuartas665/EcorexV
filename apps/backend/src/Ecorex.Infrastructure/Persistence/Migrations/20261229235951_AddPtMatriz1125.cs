using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPtMatriz1125 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "cert118_siempre",
                table: "pt_parametros_anio",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "dias_rut_ife",
                table: "pt_parametros_anio",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "mover_solo_mismo_cliente",
                table: "pt_parametros_anio",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "relacion118",
                table: "pt_parametros_anio",
                type: "numeric(9,2)",
                precision: 9,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "tasa_alerta",
                table: "pt_parametros_anio",
                type: "numeric(9,2)",
                precision: 9,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "tolerancia_eeff",
                table: "pt_parametros_anio",
                type: "numeric(9,2)",
                precision: 9,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "cert118_siempre",
                table: "pt_encargos",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "costos_compartidos",
                table: "pt_encargos",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "matriz_confirmada_en",
                table: "pt_encargos",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "matriz_confirmada_por",
                table: "pt_encargos",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "reestructuracion",
                table: "pt_encargos",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "relacion118",
                table: "pt_encargos",
                type: "numeric(9,2)",
                precision: 9,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "otros_nombres",
                table: "pt_encargo_vinculados",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "persona",
                table: "pt_encargo_vinculados",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "primer_apellido",
                table: "pt_encargo_vinculados",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "primer_nombre",
                table: "pt_encargo_vinculados",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "segundo_apellido",
                table: "pt_encargo_vinculados",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "sin_id_en",
                table: "pt_encargo_vinculados",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "sin_id_motivo",
                table: "pt_encargo_vinculados",
                type: "character varying(400)",
                maxLength: 400,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "sin_id_numero",
                table: "pt_encargo_vinculados",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "sin_id_por",
                table: "pt_encargo_vinculados",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "fila_origen",
                table: "pt_encargo_operaciones",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "naturaleza",
                table: "pt_encargo_operaciones",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "origen",
                table: "pt_encargo_operaciones",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "saldo",
                table: "pt_encargo_operaciones",
                type: "numeric(20,2)",
                precision: 20,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "pt_encargo_cifras",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    clave = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    valor = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: true),
                    fuente = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    archivo_id = table.Column<Guid>(type: "uuid", nullable: true),
                    estado = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    confianza = table.Column<int>(type: "integer", nullable: true),
                    valor_leido = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: true),
                    validada_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    validada_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_encargo_cifras", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_encargo_cifras_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_paquetes_1125",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<int>(type: "integer", nullable: false),
                    concepto = table.Column<int>(type: "integer", nullable: false),
                    estado = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    huella = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    registros = table.Column<int>(type: "integer", nullable: false),
                    total_ingresos = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: false),
                    total_egresos = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: false),
                    total_otras = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: false),
                    total_informacion = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: false),
                    saldo_recibidos = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: false),
                    saldo_otorgados = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: false),
                    tabla_json = table.Column<string>(type: "jsonb", nullable: false),
                    nombre_xml = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    stored_file_id = table.Column<Guid>(type: "uuid", nullable: true),
                    generado_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    generado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    desactualizado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    motivo_desactualizado = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_paquetes_1125", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_paquetes_1125_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_pt_encargo_cifras_encargo_id_clave",
                table: "pt_encargo_cifras",
                columns: new[] { "encargo_id", "clave" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_paquetes_1125_encargo_id_numero",
                table: "pt_paquetes_1125",
                columns: new[] { "encargo_id", "numero" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pt_encargo_cifras");

            migrationBuilder.DropTable(
                name: "pt_paquetes_1125");

            migrationBuilder.DropColumn(
                name: "cert118_siempre",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "dias_rut_ife",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "mover_solo_mismo_cliente",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "relacion118",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "tasa_alerta",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "tolerancia_eeff",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "cert118_siempre",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "costos_compartidos",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "matriz_confirmada_en",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "matriz_confirmada_por",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "reestructuracion",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "relacion118",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "otros_nombres",
                table: "pt_encargo_vinculados");

            migrationBuilder.DropColumn(
                name: "persona",
                table: "pt_encargo_vinculados");

            migrationBuilder.DropColumn(
                name: "primer_apellido",
                table: "pt_encargo_vinculados");

            migrationBuilder.DropColumn(
                name: "primer_nombre",
                table: "pt_encargo_vinculados");

            migrationBuilder.DropColumn(
                name: "segundo_apellido",
                table: "pt_encargo_vinculados");

            migrationBuilder.DropColumn(
                name: "sin_id_en",
                table: "pt_encargo_vinculados");

            migrationBuilder.DropColumn(
                name: "sin_id_motivo",
                table: "pt_encargo_vinculados");

            migrationBuilder.DropColumn(
                name: "sin_id_numero",
                table: "pt_encargo_vinculados");

            migrationBuilder.DropColumn(
                name: "sin_id_por",
                table: "pt_encargo_vinculados");

            migrationBuilder.DropColumn(
                name: "fila_origen",
                table: "pt_encargo_operaciones");

            migrationBuilder.DropColumn(
                name: "naturaleza",
                table: "pt_encargo_operaciones");

            migrationBuilder.DropColumn(
                name: "origen",
                table: "pt_encargo_operaciones");

            migrationBuilder.DropColumn(
                name: "saldo",
                table: "pt_encargo_operaciones");
        }
    }
}
