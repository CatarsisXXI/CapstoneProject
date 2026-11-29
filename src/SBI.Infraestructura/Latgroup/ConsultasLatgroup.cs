using System.Text.RegularExpressions;
using MySqlConnector;

namespace SBI.Infraestructura.Latgroup;

/// <summary>Consulta de extracción leída de un archivo Consultas/NN_entidad.sql.</summary>
public sealed record ConsultaExtraccion(string Entidad, string Archivo, string Sql);

/// <summary>Parámetros comunes de las consultas de extracción.</summary>
public sealed record ParametrosExtraccion(string Compania, string TiposProducto, DateOnly Desde);

/// <summary>Resultado de probar una consulta: columnas y cantidades, nunca valores.</summary>
public sealed record PruebaConsulta(string Entidad, string Archivo, IReadOnlyList<string> Columnas, int FilasMuestra, long FilasTotales);

/// <summary>Carga y prueba las consultas de extracción de latgroup (solo SELECT).</summary>
public static partial class ConsultasLatgroup
{
    public static IReadOnlyList<ConsultaExtraccion> Cargar(string directorio)
    {
        if (!Directory.Exists(directorio))
        {
            throw new DirectoryNotFoundException($"No existe la carpeta de consultas: {directorio}");
        }

        return Directory.GetFiles(directorio, "*.sql")
            .OrderBy(a => Path.GetFileName(a), StringComparer.Ordinal)
            .Select(a => new ConsultaExtraccion(EntidadDesdeArchivo(a), Path.GetFileName(a), File.ReadAllText(a)))
            .ToList();
    }

    /// <summary>01_categoria.sql → categoria.</summary>
    public static string EntidadDesdeArchivo(string archivo) =>
        PrefijoNumerico().Replace(Path.GetFileNameWithoutExtension(archivo), string.Empty);

    /// <summary>Quita los comentarios de línea para analizar o envolver la consulta.</summary>
    public static string SinComentarios(string sql) =>
        string.Join('\n', sql.Split('\n').Where(l => !l.TrimStart().StartsWith("--", StringComparison.Ordinal))).Trim();

    public static MySqlCommand CrearComando(MySqlConnection conexion, string sql, ParametrosExtraccion parametros)
    {
        var comando = new MySqlCommand(sql, conexion) { CommandTimeout = 300 };
        if (sql.Contains("@compania", StringComparison.Ordinal))
        {
            comando.Parameters.AddWithValue("@compania", parametros.Compania);
        }

        if (sql.Contains("@tipos", StringComparison.Ordinal))
        {
            comando.Parameters.AddWithValue("@tipos", parametros.TiposProducto);
        }

        if (sql.Contains("@desde", StringComparison.Ordinal))
        {
            comando.Parameters.AddWithValue("@desde", parametros.Desde.ToDateTime(TimeOnly.MinValue));
        }

        return comando;
    }

    /// <summary>Ejecuta cada consulta con LIMIT 5 y cuenta sus filas, sin devolver valores.</summary>
    public static async Task<IReadOnlyList<PruebaConsulta>> ProbarAsync(
        string cadenaConexion, IEnumerable<ConsultaExtraccion> consultas, ParametrosExtraccion parametros, CancellationToken ct = default)
    {
        await using var conexion = new MySqlConnection(cadenaConexion);
        await conexion.OpenAsync(ct);

        var resultado = new List<PruebaConsulta>();
        foreach (var consulta in consultas)
        {
            var sql = SinComentarios(consulta.Sql);

            await using var muestra = CrearComando(conexion, $"SELECT * FROM ({sql}) AS q LIMIT 5", parametros);
            var columnas = new List<string>();
            var filas = 0;
            await using (var lector = await muestra.ExecuteReaderAsync(ct))
            {
                for (var i = 0; i < lector.FieldCount; i++)
                {
                    columnas.Add(lector.GetName(i));
                }

                while (await lector.ReadAsync(ct))
                {
                    filas++;
                }
            }

            await using var conteo = CrearComando(conexion, $"SELECT COUNT(*) FROM ({sql}) AS q", parametros);
            var total = Convert.ToInt64(await conteo.ExecuteScalarAsync(ct));

            resultado.Add(new PruebaConsulta(consulta.Entidad, consulta.Archivo, columnas, filas, total));
        }

        return resultado;
    }

    [GeneratedRegex(@"^\d+_")]
    private static partial Regex PrefijoNumerico();
}
