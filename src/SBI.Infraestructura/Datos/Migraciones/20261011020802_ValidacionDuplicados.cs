using Microsoft.EntityFrameworkCore.Migrations;
using SBI.Infraestructura.Datos;

#nullable disable

namespace SBI.Infraestructura.Datos.Migraciones
{
    /// <inheritdoc />
    public partial class ValidacionDuplicados : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Mensajes distintos para un duplicado dentro de latgroup y para un registro de otro origen.
            ScriptsSql.Aplicar(migrationBuilder, "021_etl_validar_carga.sql");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
