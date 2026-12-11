using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddHistoricoResumenes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "cambio_at",
                table: "historico_contenedores",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "resumido_at",
                table: "historico_contenedores",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "existencia_contenedores",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    container_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    columnas_json = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    dias_aviso = table.Column<int>(type: "int", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_existencia_contenedores", x => x.id);
                    table.ForeignKey(
                        name: "fk_existencia_contenedores_data_containers_container_id",
                        column: x => x.container_id,
                        principalTable: "data_containers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "historico_articulos",
                columns: table => new
                {
                    container_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    articulo = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    registros = table.Column<long>(type: "bigint", nullable: false),
                    cantidad = table.Column<decimal>(type: "decimal(28,4)", precision: 28, scale: 4, nullable: false),
                    valor = table.Column<decimal>(type: "decimal(28,4)", precision: 28, scale: 4, nullable: false),
                    desde = table.Column<DateOnly>(type: "date", nullable: false),
                    hasta = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_historico_articulos", x => new { x.container_id, x.articulo });
                    table.ForeignKey(
                        name: "fk_historico_articulos_data_containers_container_id",
                        column: x => x.container_id,
                        principalTable: "data_containers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "historico_dias",
                columns: table => new
                {
                    container_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    registros = table.Column<long>(type: "bigint", nullable: false),
                    cantidad = table.Column<decimal>(type: "decimal(28,4)", precision: 28, scale: 4, nullable: false),
                    valor = table.Column<decimal>(type: "decimal(28,4)", precision: 28, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_historico_dias", x => new { x.container_id, x.fecha });
                    table.ForeignKey(
                        name: "fk_historico_dias_data_containers_container_id",
                        column: x => x.container_id,
                        principalTable: "data_containers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "historico_meses",
                columns: table => new
                {
                    container_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    articulo = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    bodega = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    mes = table.Column<DateOnly>(type: "date", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    registros = table.Column<long>(type: "bigint", nullable: false),
                    cantidad = table.Column<decimal>(type: "decimal(28,4)", precision: 28, scale: 4, nullable: false),
                    valor = table.Column<decimal>(type: "decimal(28,4)", precision: 28, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_historico_meses", x => new { x.container_id, x.articulo, x.mes, x.bodega });
                    table.ForeignKey(
                        name: "fk_historico_meses_data_containers_container_id",
                        column: x => x.container_id,
                        principalTable: "data_containers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "historico_meses_cero",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    container_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    articulo = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    mes = table.Column<DateOnly>(type: "date", nullable: false),
                    sugerido = table.Column<decimal>(type: "decimal(28,4)", precision: 28, scale: 4, nullable: false),
                    estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    decidido_por = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    decidido_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    created_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    updated_by = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    tenant_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_historico_meses_cero", x => x.id);
                    table.ForeignKey(
                        name: "fk_historico_meses_cero_data_containers_container_id",
                        column: x => x.container_id,
                        principalTable: "data_containers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_existencia_contenedores_container_id",
                table: "existencia_contenedores",
                column: "container_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_existencia_contenedores_tenant_id",
                table: "existencia_contenedores",
                column: "tenant_id");

            migrationBuilder.CreateIndex(
                name: "ix_historico_meses_cero_container_id_articulo_mes",
                table: "historico_meses_cero",
                columns: new[] { "container_id", "articulo", "mes" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_historico_meses_cero_tenant_id",
                table: "historico_meses_cero",
                column: "tenant_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "existencia_contenedores");

            migrationBuilder.DropTable(
                name: "historico_articulos");

            migrationBuilder.DropTable(
                name: "historico_dias");

            migrationBuilder.DropTable(
                name: "historico_meses");

            migrationBuilder.DropTable(
                name: "historico_meses_cero");

            migrationBuilder.DropColumn(
                name: "cambio_at",
                table: "historico_contenedores");

            migrationBuilder.DropColumn(
                name: "resumido_at",
                table: "historico_contenedores");
        }
    }
}
