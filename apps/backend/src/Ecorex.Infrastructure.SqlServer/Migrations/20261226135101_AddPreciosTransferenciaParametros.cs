using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddPreciosTransferenciaParametros : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "pt_miembros",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    tenant_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    rol = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_miembros", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_miembros_tenant_users_tenant_user_id",
                        column: x => x.tenant_user_id,
                        principalTable: "tenant_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "pt_parametros_anio",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    anio_gravable = table.Column<int>(type: "int", nullable: false),
                    estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    uvt = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    uvt_sancion = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    tope_patrimonio = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    tope_ingresos = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    tope_tipo_operacion = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    tope_jnc = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    tope_cbc = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    sancion_minima = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    dia_habil_inicial = table.Column<int>(type: "int", nullable: false),
                    mes_vencimiento = table.Column<int>(type: "int", nullable: false),
                    dia_habil_cbc = table.Column<int>(type: "int", nullable: false),
                    version1125 = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    recordatorios = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    plazo_insumos = table.Column<int>(type: "int", nullable: false),
                    plazo_correccion = table.Column<int>(type: "int", nullable: false),
                    atraso_rojo = table.Column<int>(type: "int", nullable: false),
                    holgura_amarilla = table.Column<int>(type: "int", nullable: false),
                    tarifas_sin_fuente = table.Column<bool>(type: "bit", nullable: false),
                    ciclo = table.Column<int>(type: "int", nullable: false),
                    aprobado_por_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    aprobado_por = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    aprobado_en = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_parametros_anio", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "pt_parametro_cambios",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    parametro_anio_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ciclo = table.Column<int>(type: "int", nullable: false),
                    es_edicion = table.Column<bool>(type: "bit", nullable: false),
                    user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    user_nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    fecha = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    texto = table.Column<string>(type: "nvarchar(700)", maxLength: 700, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_parametro_cambios", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_parametro_cambios_pt_parametros_anio_parametro_anio_id",
                        column: x => x.parametro_anio_id,
                        principalTable: "pt_parametros_anio",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_parametro_festivos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    parametro_anio_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_parametro_festivos", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_parametro_festivos_pt_parametros_anio_parametro_anio_id",
                        column: x => x.parametro_anio_id,
                        principalTable: "pt_parametros_anio",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_parametro_fuentes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    parametro_anio_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    bloque = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    fuente = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    consultada_el = table.Column<DateOnly>(type: "date", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_parametro_fuentes", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_parametro_fuentes_pt_parametros_anio_parametro_anio_id",
                        column: x => x.parametro_anio_id,
                        principalTable: "pt_parametros_anio",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_parametro_jurisdicciones",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    parametro_anio_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    nombre = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_parametro_jurisdicciones", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_parametro_jurisdicciones_pt_parametros_anio_parametro_anio_id",
                        column: x => x.parametro_anio_id,
                        principalTable: "pt_parametros_anio",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_parametro_reaperturas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    parametro_anio_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    motivo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    fuente_cambio = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    pedida_por_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    pedida_por = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    pedida_en = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    autorizada_por = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    autorizada_en = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    impacto_visto_en = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    cerrada_en = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_parametro_reaperturas", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_parametro_reaperturas_pt_parametros_anio_parametro_anio_id",
                        column: x => x.parametro_anio_id,
                        principalTable: "pt_parametros_anio",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pt_parametro_tarifas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    parametro_anio_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    clave = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    valor = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pt_parametro_tarifas", x => x.id);
                    table.ForeignKey(
                        name: "fk_pt_parametro_tarifas_pt_parametros_anio_parametro_anio_id",
                        column: x => x.parametro_anio_id,
                        principalTable: "pt_parametros_anio",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_pt_miembros_tenant_id_tenant_user_id",
                table: "pt_miembros",
                columns: new[] { "tenant_id", "tenant_user_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_miembros_tenant_user_id",
                table: "pt_miembros",
                column: "tenant_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_pt_parametro_cambios_parametro_anio_id_fecha",
                table: "pt_parametro_cambios",
                columns: new[] { "parametro_anio_id", "fecha" });

            migrationBuilder.CreateIndex(
                name: "ix_pt_parametro_festivos_parametro_anio_id_fecha",
                table: "pt_parametro_festivos",
                columns: new[] { "parametro_anio_id", "fecha" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_parametro_fuentes_parametro_anio_id_bloque",
                table: "pt_parametro_fuentes",
                columns: new[] { "parametro_anio_id", "bloque" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_parametro_jurisdicciones_parametro_anio_id_nombre",
                table: "pt_parametro_jurisdicciones",
                columns: new[] { "parametro_anio_id", "nombre" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_parametro_reaperturas_parametro_anio_id_estado",
                table: "pt_parametro_reaperturas",
                columns: new[] { "parametro_anio_id", "estado" });

            migrationBuilder.CreateIndex(
                name: "ix_pt_parametro_tarifas_parametro_anio_id_clave",
                table: "pt_parametro_tarifas",
                columns: new[] { "parametro_anio_id", "clave" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pt_parametros_anio_tenant_id_anio_gravable",
                table: "pt_parametros_anio",
                columns: new[] { "tenant_id", "anio_gravable" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pt_miembros");

            migrationBuilder.DropTable(
                name: "pt_parametro_cambios");

            migrationBuilder.DropTable(
                name: "pt_parametro_festivos");

            migrationBuilder.DropTable(
                name: "pt_parametro_fuentes");

            migrationBuilder.DropTable(
                name: "pt_parametro_jurisdicciones");

            migrationBuilder.DropTable(
                name: "pt_parametro_reaperturas");

            migrationBuilder.DropTable(
                name: "pt_parametro_tarifas");

            migrationBuilder.DropTable(
                name: "pt_parametros_anio");
        }
    }
}
