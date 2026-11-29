using SBI.Dominio.Enumeraciones;

namespace SBI.Infraestructura.Cargas;

/// <summary>
/// Filas de una entidad tal como vienen de la fuente, todas como texto. Las columnas tienen los
/// nombres de la tabla de staging correspondiente (etl.stg_&lt;entidad&gt;).
/// </summary>
public sealed class TablaFuente(IReadOnlyList<string> columnas)
{
    public const int LargoMaximo = 500;

    public IReadOnlyList<string> Columnas { get; } = columnas;
    public List<(int Fila, string?[] Valores)> Filas { get; } = [];

    public void Agregar(int fila, params string?[] valores)
    {
        if (valores.Length != Columnas.Count)
        {
            throw new ArgumentException($"Se esperaban {Columnas.Count} valores y llegaron {valores.Length}.", nameof(valores));
        }

        Filas.Add((fila, valores.Select(v => v is { Length: > LargoMaximo } ? v[..LargoMaximo] : v).ToArray()));
    }
}

/// <summary>Datos leídos de una fuente, por entidad (inventario, categoria, producto, lote, stock…).</summary>
public sealed class DatosFuente
{
    public Dictionary<string, TablaFuente> Entidades { get; } = new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>Fuente de datos de una carga: latgroup, un archivo o, en las pruebas, una fuente falsa.</summary>
public interface IFuenteInventario
{
    /// <summary>«latgroup» o el nombre del archivo; se guarda en etl.carga.origen.</summary>
    string Descripcion { get; }

    TipoCarga Tipo { get; }

    Task<DatosFuente> LeerAsync(CancellationToken ct = default);
}

/// <summary>El archivo no puede procesarse en absoluto (HU13 CA2): la carga queda «Fallida» sin tocar datos.</summary>
public sealed class ErrorEstructuraException(string mensaje) : Exception(mensaje);

/// <summary>No se pudo leer la fuente (conexión o configuración).</summary>
public sealed class ErrorFuenteException(string mensaje, Exception? causa = null) : Exception(mensaje, causa);
