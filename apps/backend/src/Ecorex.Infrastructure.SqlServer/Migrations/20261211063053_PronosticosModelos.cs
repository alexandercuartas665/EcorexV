using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class PronosticosModelos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "pronostico_modelos",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    nombre = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    tipo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    historico_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    existencia_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    metodos = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    anios = table.Column<int>(type: "int", nullable: false),
                    oculto = table.Column<int>(type: "int", nullable: false),
                    articulos = table.Column<int>(type: "int", nullable: true),
                    comprar_ya_dias = table.Column<int>(type: "int", nullable: true),
                    pedir_pronto_dias = table.Column<int>(type: "int", nullable: true),
                    sobra_dias = table.Column<int>(type: "int", nullable: true),
                    campos_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    cron = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    proxima_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    esperar_carga = table.Column<bool>(type: "bit", nullable: false),
                    avisar_a = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    corrida_vigente_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    deleted_by_tenant_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pronostico_modelos", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "pronostico_campo_valores",
                columns: table => new
                {
                    modelo_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    articulo = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    campo = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    valor = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pronostico_campo_valores", x => new { x.modelo_id, x.articulo, x.campo });
                    table.ForeignKey(
                        name: "fk_pronostico_campo_valores_pronostico_modelos_modelo_id",
                        column: x => x.modelo_id,
                        principalTable: "pronostico_modelos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pronostico_corridas",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    modelo_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    numero = table.Column<int>(type: "int", nullable: false),
                    origen = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    pedida_por = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    iniciada_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    terminada_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    latido_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    intentos = table.Column<int>(type: "int", nullable: false),
                    paso = table.Column<int>(type: "int", nullable: false),
                    total = table.Column<int>(type: "int", nullable: false),
                    listos = table.Column<int>(type: "int", nullable: false),
                    sin_pronostico = table.Column<int>(type: "int", nullable: false),
                    fallos = table.Column<int>(type: "int", nullable: false),
                    detalle = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    resumen_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    bitacora_json = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pronostico_corridas", x => x.id);
                    table.ForeignKey(
                        name: "fk_pronostico_corridas_pronostico_modelos_modelo_id",
                        column: x => x.modelo_id,
                        principalTable: "pronostico_modelos",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "pronostico_resultados",
                columns: table => new
                {
                    corrida_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    articulo = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    metodo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    error = table.Column<double>(type: "float", nullable: true),
                    desde = table.Column<DateOnly>(type: "date", nullable: false),
                    serie_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    pronostico_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    metodos_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ultimos12 = table.Column<decimal>(type: "decimal(28,4)", precision: 28, scale: 4, nullable: false),
                    proximos12 = table.Column<decimal>(type: "decimal(28,4)", precision: 28, scale: 4, nullable: true),
                    proximo_mes = table.Column<decimal>(type: "decimal(28,4)", precision: 28, scale: 4, nullable: true),
                    aviso = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_pronostico_resultados", x => new { x.corrida_id, x.articulo });
                    table.ForeignKey(
                        name: "fk_pronostico_resultados_pronostico_corridas_corrida_id",
                        column: x => x.corrida_id,
                        principalTable: "pronostico_corridas",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_pronostico_corridas_estado",
                table: "pronostico_corridas",
                column: "estado");

            migrationBuilder.CreateIndex(
                name: "ix_pronostico_corridas_modelo_id_created_at",
                table: "pronostico_corridas",
                columns: new[] { "modelo_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_pronostico_corridas_tenant_id_numero",
                table: "pronostico_corridas",
                columns: new[] { "tenant_id", "numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_pronostico_modelos_proxima_at",
                table: "pronostico_modelos",
                column: "proxima_at");

            migrationBuilder.CreateIndex(
                name: "ix_pronostico_modelos_tenant_id",
                table: "pronostico_modelos",
                column: "tenant_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pronostico_campo_valores");

            migrationBuilder.DropTable(
                name: "pronostico_resultados");

            migrationBuilder.DropTable(
                name: "pronostico_corridas");

            migrationBuilder.DropTable(
                name: "pronostico_modelos");
        }
    }
}
