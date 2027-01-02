using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPtGrupoYDespues : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "anios_correccion",
                table: "pt_parametros_anio",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "meses_requerimiento",
                table: "pt_parametros_anio",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "reduccion_sancion",
                table: "pt_parametros_anio",
                type: "numeric(9,2)",
                precision: 9,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "umbral_tope_menor",
                table: "pt_parametros_anio",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "cbc_entidad",
                table: "pt_encargos",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "cbc_moneda",
                table: "pt_encargos",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "cbc_pais",
                table: "pt_encargos",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "cbc_tax_id",
                table: "pt_encargos",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "derivado",
                table: "pt_encargos",
                type: "character varying(15)",
                maxLength: 15,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "maestro_huella",
                table: "pt_encargos",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "maestro_verificado_en",
                table: "pt_encargos",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "maestro_verificado_por",
                table: "pt_encargos",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "matriz_directa",
                table: "pt_encargos",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "matriz_soporte_id",
                table: "pt_encargos",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "notificado",
                table: "pt_encargos",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "origen_id",
                table: "pt_encargos",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "plazo",
                table: "pt_encargos",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "situacion",
                table: "pt_encargos",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "solo_obligacion",
                table: "pt_encargos",
                type: "character varying(5)",
                maxLength: 5,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "na_aprobada_en",
                table: "pt_encargo_obligaciones",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "na_aprobada_por",
                table: "pt_encargo_obligaciones",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "na_archivo_id",
                table: "pt_encargo_obligaciones",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "na_motivo",
                table: "pt_encargo_obligaciones",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "na_pedida_en",
                table: "pt_encargo_obligaciones",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "na_pedida_por",
                table: "pt_encargo_obligaciones",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "pt_cbc_entidades",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pais = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    tax_id = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    actividades = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_cbc_entidades", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_cbc_entidades_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_cbc_jurisdicciones",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    encargo_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pais = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    ingresos_no_vinculados = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: true),
                    ingresos_vinculados = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: true),
                    utilidad_antes_impuestos = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: true),
                    impuesto_pagado = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: true),
                    impuesto_causado = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: true),
                    capital = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: true),
                    utilidades_acumuladas = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: true),
                    empleados = table.Column<int>(type: "integer", nullable: true),
                    activos_tangibles = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_cbc_jurisdicciones", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_cbc_jurisdicciones_pt_encargos_encargo_id",
                        column: x => x.encargo_id,
                        principalTable: "pt_encargos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_pt_encargos_origen_id",
                table: "pt_encargos",
                column: "origen_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_cbc_entidades_encargo_id",
                table: "pt_cbc_entidades",
                column: "encargo_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_cbc_jurisdicciones_encargo_id_pais",
                table: "pt_cbc_jurisdicciones",
                columns: new[] { "encargo_id", "pais" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pt_cbc_entidades");

            migrationBuilder.DropTable(
                name: "pt_cbc_jurisdicciones");

            migrationBuilder.DropIndex(
                name: "ix_pt_encargos_origen_id",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "anios_correccion",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "meses_requerimiento",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "reduccion_sancion",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "umbral_tope_menor",
                table: "pt_parametros_anio");

            migrationBuilder.DropColumn(
                name: "cbc_entidad",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "cbc_moneda",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "cbc_pais",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "cbc_tax_id",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "derivado",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "maestro_huella",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "maestro_verificado_en",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "maestro_verificado_por",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "matriz_directa",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "matriz_soporte_id",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "notificado",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "origen_id",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "plazo",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "situacion",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "solo_obligacion",
                table: "pt_encargos");

            migrationBuilder.DropColumn(
                name: "na_aprobada_en",
                table: "pt_encargo_obligaciones");

            migrationBuilder.DropColumn(
                name: "na_aprobada_por",
                table: "pt_encargo_obligaciones");

            migrationBuilder.DropColumn(
                name: "na_archivo_id",
                table: "pt_encargo_obligaciones");

            migrationBuilder.DropColumn(
                name: "na_motivo",
                table: "pt_encargo_obligaciones");

            migrationBuilder.DropColumn(
                name: "na_pedida_en",
                table: "pt_encargo_obligaciones");

            migrationBuilder.DropColumn(
                name: "na_pedida_por",
                table: "pt_encargo_obligaciones");
        }
    }
}
