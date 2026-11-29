using Microsoft.Extensions.Configuration;
using SBI.Infraestructura.Latgroup;

namespace SBI.Migracion.Comandos;

/// <summary>Lee la configuración de la fuente latgroup (cadena en user-secrets, parámetros en appsettings.json).</summary>
internal static class OpcionesLatgroup
{
    public static string CadenaConexion(IConfiguration configuracion) => ConfiguracionLatgroup.CadenaConexion(configuracion);

    public static ParametrosExtraccion Parametros(IConfiguration configuracion, DateOnly? desde = null) =>
        ConfiguracionLatgroup.Parametros(configuracion, desde);
}
