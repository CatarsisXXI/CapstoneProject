using Microsoft.Extensions.Configuration;
using SBI.Migracion.Comandos;

namespace SBI.Migracion;

/// <summary>Consola de análisis y migración desde latgroup hacia PharmaElite_SBI.</summary>
public static class Programa
{
    /// <summary>Códigos de salida de la consola.</summary>
    public const int Correcto = 0, CargaFallida = 1, ErrorConfiguracion = 2;

    public static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.WriteLine("SBI.Migracion · Pharma Elite S.A.C.");

        if (args.Length == 0 || args[0] is "-h" or "--help" or "ayuda")
        {
            MostrarAyuda();
            return args.Length == 0 ? ErrorConfiguracion : Correcto;
        }

        var configuracion = CrearConfiguracion();
        try
        {
            return args[0].ToLowerInvariant() switch
            {
                "analizar" => await ComandoAnalizar.EjecutarAsync(configuracion, args[1..]),
                "migrar" => await ComandoMigrar.EjecutarAsync(configuracion, args[1..]),
                "conciliar" => await ComandoConciliar.EjecutarAsync(configuracion, args[1..]),
                _ => ComandoDesconocido(args[0])
            };
        }
        catch (ErrorConfiguracionException ex)
        {
            Console.Error.WriteLine($"Error de configuración: {ex.Message}");
            return ErrorConfiguracion;
        }
        catch (SBI.Infraestructura.Datos.ConfiguracionFaltanteException ex)
        {
            Console.Error.WriteLine($"Error de configuración: {ex.Message}");
            return ErrorConfiguracion;
        }
    }

    internal static IConfiguration CrearConfiguracion() =>
        new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .AddUserSecrets(typeof(Programa).Assembly, optional: true)
            .AddEnvironmentVariables(prefix: "SBI_")
            .Build();

    private static int ComandoDesconocido(string comando)
    {
        Console.Error.WriteLine($"Comando desconocido: {comando}");
        MostrarAyuda();
        return ErrorConfiguracion;
    }

    private static void MostrarAyuda()
    {
        Console.WriteLine("""
            Uso: dotnet run --project src/SBI.Migracion -- <comando> [opciones]

            Comandos:
              analizar [--salida <carpeta>]   Verifica que la cuenta sea de solo lectura, inventaría el esquema
                                              de latgroup y prueba las consultas de extracción (LIMIT 5).
              migrar --modo completo [--desde AAAA-MM-DD] [--simular]
                                              Primera carga desde latgroup; movimientos desde la fecha
                                              indicada (12 meses por defecto).
              migrar --modo incremental [--simular]
                                              Sincronización; movimientos desde la última carga completada.
              conciliar                       Compara productos, lotes y unidades por almacén con latgroup
                                              y escribe docs/latgroup/conciliacion_AAAAMMDD.md.

            Códigos de salida: 0 correcta · 1 carga fallida · 2 error de configuración o conexión.
            """);
    }
}

/// <summary>Falta una cadena de conexión o un parámetro obligatorio.</summary>
public sealed class ErrorConfiguracionException(string mensaje) : Exception(mensaje);
