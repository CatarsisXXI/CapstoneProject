using System.Globalization;
using System.Text;
using Microsoft.Extensions.Configuration;
using MySqlConnector;
using SBI.Infraestructura.Latgroup;

namespace SBI.Migracion.Comandos;

/// <summary>
/// Comando «analizar»: verifica la cuenta de solo lectura (DD15), inventaría el esquema de latgroup
/// y prueba las consultas de extracción. Escribe docs/latgroup/inventario_esquema.(md|json) y
/// docs/latgroup/prueba_consultas.md, sin datos de negocio.
/// </summary>
internal static class ComandoAnalizar
{
    public static async Task<int> EjecutarAsync(IConfiguration configuracion, string[] opciones)
    {
        var cadena = OpcionesLatgroup.CadenaConexion(configuracion);
        var parametros = OpcionesLatgroup.Parametros(configuracion);
        var salida = LeerOpcion(opciones, "--salida") ?? Path.Combine(RaizSolucion(), "docs", "latgroup");
        Directory.CreateDirectory(salida);

        var analizador = new AnalizadorLatgroup(cadena);
        InventarioEsquema inventario;
        try
        {
            Console.WriteLine("Verificando privilegios de la cuenta...");
            var privilegios = await analizador.VerificarPrivilegiosAsync();
            foreach (var grant in privilegios.Grants)
            {
                Console.WriteLine($"  {grant}");
            }

            if (!privilegios.EsSoloLectura)
            {
                Console.Error.WriteLine(privilegios.Mensaje);
                return Programa.ErrorConfiguracion;
            }

            Console.WriteLine("  Cuenta de solo lectura: correcto.");
            Console.WriteLine("Leyendo INFORMATION_SCHEMA...");
            inventario = await analizador.AnalizarAsync();
        }
        catch (MySqlException ex)
        {
            Console.Error.WriteLine($"No se pudo conectar o consultar latgroup: {ex.Message}");
            return Programa.ErrorConfiguracion;
        }

        await File.WriteAllTextAsync(Path.Combine(salida, "inventario_esquema.md"), EscritorInventario.AMarkdown(inventario), Encoding.UTF8);
        await File.WriteAllTextAsync(Path.Combine(salida, "inventario_esquema.json"), EscritorInventario.AJson(inventario), Encoding.UTF8);
        Console.WriteLine($"  {inventario.Tablas.Count} tablas inventariadas; {inventario.Tablas.Count(t => t.Candidata)} candidatas.");

        var directorioConsultas = Path.Combine(AppContext.BaseDirectory, "Consultas");
        var consultas = ConsultasLatgroup.Cargar(directorioConsultas);
        Console.WriteLine($"Probando {consultas.Count} consultas de extracción (LIMIT 5)...");
        var pruebas = await ConsultasLatgroup.ProbarAsync(cadena, consultas, parametros);
        foreach (var p in pruebas)
        {
            Console.WriteLine($"  {p.Archivo,-22} muestra {p.FilasMuestra} · total {p.FilasTotales:N0}");
        }

        await File.WriteAllTextAsync(Path.Combine(salida, "prueba_consultas.md"), EscribirPruebas(pruebas, parametros), Encoding.UTF8);
        Console.WriteLine($"Resultados en {salida}");
        return Programa.Correcto;
    }

    private static string EscribirPruebas(IReadOnlyList<PruebaConsulta> pruebas, ParametrosExtraccion parametros)
    {
        var cultura = CultureInfo.GetCultureInfo("es-PE");
        var sb = new StringBuilder();
        sb.AppendLine("# Prueba de las consultas de extracción");
        sb.AppendLine();
        sb.AppendLine($"Fecha: {DateTime.Now.ToString("dd/MM/yyyy HH:mm", cultura)} · compañía `{parametros.Compania}` · " +
                      $"tipos de ítem `{parametros.TiposProducto}` · movimientos desde {parametros.Desde.ToString("dd/MM/yyyy", cultura)}");
        sb.AppendLine();
        sb.AppendLine("Cada consulta se ejecutó con `LIMIT 5` y con `COUNT(*)`. Solo se registran columnas y cantidades.");
        sb.AppendLine();
        sb.AppendLine("| Archivo | Entidad | Filas con LIMIT 5 | Filas totales | Columnas |");
        sb.AppendLine("|---|---|---:|---:|---|");
        foreach (var p in pruebas)
        {
            sb.AppendLine($"| `{p.Archivo}` | {p.Entidad} | {p.FilasMuestra} | {p.FilasTotales.ToString("N0", cultura)} | {string.Join(", ", p.Columnas)} |");
        }

        return sb.ToString();
    }

    private static string? LeerOpcion(string[] opciones, string nombre)
    {
        var i = Array.FindIndex(opciones, o => o.Equals(nombre, StringComparison.OrdinalIgnoreCase));
        return i >= 0 && i + 1 < opciones.Length ? opciones[i + 1] : null;
    }

    /// <summary>Carpeta que contiene SBI.PharmaElite.slnx, buscada hacia arriba desde la carpeta actual.</summary>
    internal static string RaizSolucion()
    {
        foreach (var inicio in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            for (var dir = new DirectoryInfo(inicio); dir is not null; dir = dir.Parent)
            {
                if (dir.GetFiles("SBI.PharmaElite.slnx").Length > 0 || dir.GetFiles("SBI.PharmaElite.sln").Length > 0)
                {
                    return dir.FullName;
                }
            }
        }

        return Directory.GetCurrentDirectory();
    }
}
