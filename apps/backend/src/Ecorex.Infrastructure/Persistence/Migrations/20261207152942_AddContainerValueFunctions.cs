using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Funciones de conversion SEGURA del texto de las celdas de contenedor (adenda ADR-0194, v0.16.451): permiten
    /// filtrar y agregar fechas y numeros EN LA BD sobre todas las filas. Mal formado = NULL (fuera del filtro, no suma).
    /// Mapeadas en EcorexDbContext.ConfigureDbFunctions. Solo crea funciones: no toca datos.
    /// </summary>
    public partial class AddContainerValueFunctions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
CREATE OR REPLACE FUNCTION ecorex_date_key(value text) RETURNS text
LANGUAGE sql IMMUTABLE PARALLEL SAFE AS
$fn$ SELECT CASE WHEN btrim(value) ~ '^[0-9]{4}-[0-9]{2}-[0-9]{2}' THEN substr(btrim(value), 1, 10) END $fn$;");

            migrationBuilder.Sql(@"
CREATE OR REPLACE FUNCTION ecorex_try_numeric(value text) RETURNS numeric
LANGUAGE sql IMMUTABLE PARALLEL SAFE AS
$fn$ SELECT CASE WHEN btrim(value) ~ '^[-+]?([0-9]+[.]?[0-9]*|[.][0-9]+)$' THEN round(btrim(value)::numeric, 10) END $fn$;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS ecorex_try_numeric(text);");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS ecorex_date_key(text);");
        }
    }
}
