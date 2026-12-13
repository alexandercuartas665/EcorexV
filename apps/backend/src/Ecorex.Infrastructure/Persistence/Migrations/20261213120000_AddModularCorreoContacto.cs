using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ecorex.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Solo datos (sin cambio de modelo): agrega el campo "Correo del contacto" (mod_publica.correo_contacto) a
    /// cada empresa que ya tiene sembrado el Directorio Modular, justo despues de "Cargo". Antes habia un solo
    /// correo y en el alta Organizacion + Persona la empresa quedaba con el correo del contacto. No toca los
    /// registros existentes. Idempotente: no agrega el campo donde ya exista.
    /// </summary>
    [DbContext(typeof(EcorexDbContext))]
    [Migration("20261213120000_AddModularCorreoContacto")]
    public partial class AddModularCorreoContacto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
UPDATE tercero_field_definitions f
SET sort_order = f.sort_order + 1
FROM tercero_field_definitions c
WHERE c.tenant_id = f.tenant_id AND c.ficha_key = 'mod_publica' AND c.field_key = 'cargo'
  AND f.ficha_key = 'mod_publica' AND f.sort_order > c.sort_order
  AND NOT EXISTS (SELECT 1 FROM tercero_field_definitions x
                  WHERE x.tenant_id = f.tenant_id AND x.ficha_key = 'mod_publica' AND x.field_key = 'correo_contacto');

INSERT INTO tercero_field_definitions
    (id, tenant_id, ficha_key, field_key, label, field_type, options, ""column"", sort_order, description,
     allow_multiple, is_system, show_in_filter, read_only, created_at)
SELECT gen_random_uuid(), p.tenant_id, 'mod_publica', 'correo_contacto', 'Correo del contacto', 'Email', NULL, 2,
       COALESCE((SELECT c.sort_order + 1 FROM tercero_field_definitions c
                 WHERE c.tenant_id = p.tenant_id AND c.ficha_key = 'mod_publica' AND c.field_key = 'cargo'),
                p.max_order + 1),
       'Correo de la persona; el de la empresa va en Correo electronico',
       false, true, false, false, now()
FROM (SELECT tenant_id, MAX(sort_order) AS max_order FROM tercero_field_definitions
      WHERE ficha_key = 'mod_publica' GROUP BY tenant_id) p
WHERE NOT EXISTS (SELECT 1 FROM tercero_field_definitions x
                  WHERE x.tenant_id = p.tenant_id AND x.ficha_key = 'mod_publica' AND x.field_key = 'correo_contacto');
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Sin vuelta atras automatica: el campo pudo recibir datos o ajustes despues de creado.
        }
    }
}
