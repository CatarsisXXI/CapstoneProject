using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SBI.Infraestructura;
using SBI.Infraestructura.Datos;

namespace SBI.Migracion.Comandos;

/// <summary>Contenedor de servicios de la consola: contexto de PharmaElite_SBI y CargaServicio.</summary>
internal static class ServiciosConsola
{
    public static ServiceProvider Crear(IConfiguration configuracion)
    {
        ServiciosInfraestructura.CadenaConexion(configuracion);

        var servicios = new ServiceCollection();
        servicios.AddSingleton(configuracion);
        servicios.AddLogging(b => b.AddSimpleConsole(o => o.SingleLine = true).SetMinimumLevel(LogLevel.Warning));
        servicios.AgregarDatosSbi();
        return servicios.BuildServiceProvider();
    }

    /// <summary>La consola no aplica migraciones: exige la base al día.</summary>
    public static async Task VerificarBaseAsync(SbiDbContext db)
    {
        try
        {
            if ((await db.Database.GetPendingMigrationsAsync()).Any())
            {
                throw new ErrorConfiguracionException(
                    "la base PharmaElite_SBI tiene migraciones pendientes. Ejecuta: dotnet ef database update -p src/SBI.Infraestructura -s src/SBI.Web");
            }
        }
        catch (Microsoft.Data.SqlClient.SqlException ex)
        {
            throw new ErrorConfiguracionException($"no se pudo conectar a PharmaElite_SBI: {ex.Message}");
        }
    }
}
