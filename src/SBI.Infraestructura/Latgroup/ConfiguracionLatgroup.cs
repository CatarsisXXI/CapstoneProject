using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Datos;

namespace SBI.Infraestructura.Latgroup;

/// <summary>
/// Configuración de la fuente latgroup, común a la consola y a la web: cadena en user-secrets
/// (ConnectionStrings:Latgroup) y parámetros en la sección Latgroup de appsettings.json.
/// </summary>
public static class ConfiguracionLatgroup
{
    public const string NombreConexion = "Latgroup";

    public static string CadenaConexion(IConfiguration configuracion) =>
        configuracion.GetConnectionString(NombreConexion) is { Length: > 0 } cadena
            ? cadena
            : throw new ConfiguracionFaltanteException(
                "falta la cadena ConnectionStrings:Latgroup. Configúrala en otra terminal con: " +
                "dotnet user-secrets set 'ConnectionStrings:Latgroup' '...' --project <proyecto>");

    public static ParametrosExtraccion Parametros(IConfiguration configuracion, DateOnly? desde = null)
    {
        var seccion = configuracion.GetSection("Latgroup");
        var compania = seccion["Compania"] is { Length: > 0 } c
            ? c
            : throw new ConfiguracionFaltanteException("falta Latgroup:Compania en appsettings.json.");
        var tipos = seccion["TiposProducto"] is { Length: > 0 } t
            ? t
            : throw new ConfiguracionFaltanteException("falta Latgroup:TiposProducto en appsettings.json.");
        var meses = int.TryParse(seccion["MesesMovimientos"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var m) ? m : 12;
        return new ParametrosExtraccion(compania, tipos, desde ?? DateOnly.FromDateTime(DateTime.Today).AddMonths(-meses));
    }

    /// <summary>
    /// Fecha inicial de los movimientos de una sincronización: el día anterior a la última carga
    /// completada desde latgroup, para incluir movimientos registrados tarde (DD38). Null si no hay.
    /// </summary>
    public static async Task<DateOnly?> DesdeIncrementalAsync(SbiDbContext db, CancellationToken ct = default)
    {
        var ultima = await db.Cargas.Where(c => c.Estado == EstadoCarga.Completada && !c.Simulada && c.Tipo != TipoCarga.Archivo)
            .OrderByDescending(c => c.FechaInicio).Select(c => (DateTime?)c.FechaInicio).FirstOrDefaultAsync(ct);
        return ultima is { } f ? DateOnly.FromDateTime(f).AddDays(-1) : null;
    }

    /// <summary>Fuente para una sincronización incremental (botón «Sincronizar con latgroup» y consola).</summary>
    public static async Task<FuenteLatgroup> FuenteIncrementalAsync(IConfiguration configuracion, SbiDbContext db, string directorioConsultas,
        CancellationToken ct = default)
    {
        var desde = await DesdeIncrementalAsync(db, ct);
        return new FuenteLatgroup(CadenaConexion(configuracion), directorioConsultas, Parametros(configuracion, desde), TipoCarga.Sincronizacion);
    }
}
