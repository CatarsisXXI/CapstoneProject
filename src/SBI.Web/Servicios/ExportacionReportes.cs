using SBI.Dominio.Comun;
using SBI.Infraestructura.Consultas;
using SBI.Infraestructura.Exportacion;
using SBI.Web.Modelos;

namespace SBI.Web.Servicios;

/// <summary>
/// Columnas y filas de cada reporte exportable a Excel (HU12, DD51). Son las mismas columnas de la pantalla y los
/// valores en soles solo se agregan cuando el perfil tiene <c>Stock.VerCostos</c> (HU12 CA3).
/// </summary>
public static class ExportacionReportes
{
    public const string Formato = "xlsx";

    private const string Soles = "\"S/\" #,##0.00";
    private const string Decimal2 = "#,##0.00";

    public static bool EsExcel(string? formato) => string.Equals(formato, Formato, StringComparison.OrdinalIgnoreCase);

    public static IReadOnlyList<IndicadorExportacion> Indicadores(IEnumerable<Indicador>? indicadores) =>
        (indicadores ?? []).Select(i => new IndicadorExportacion(i.Titulo, i.Valor, i.Detalle)).ToList();

    /// <summary>Texto de los filtros aplicados, con los nombres de los catálogos en lugar de sus identificadores.</summary>
    public static string Filtros(OpcionesFiltro o, int? categoria = null, int? proveedor = null, int? laboratorio = null, int? almacen = null,
        params string?[] otros)
    {
        static string? Nombre(IReadOnlyList<Opcion> lista, int? id) => id is { } x ? lista.FirstOrDefault(l => l.Id == x)?.Nombre ?? $"#{x}" : null;
        var partes = new List<string?>
        {
            Nombre(o.Categorias, categoria) is { } c ? $"Categoría: {c}" : null,
            Nombre(o.Proveedores, proveedor) is { } p ? $"Proveedor: {p}" : null,
            Nombre(o.Laboratorios, laboratorio) is { } l ? $"Laboratorio: {l}" : null,
            Nombre(o.Almacenes, almacen) is { } a ? $"Almacén: {a}" : null
        };
        partes.AddRange(otros);
        var texto = string.Join(" · ", partes.Where(t => !string.IsNullOrWhiteSpace(t)));
        return texto.Length == 0 ? "sin filtros (todos los productos)" : texto;
    }

    public static (IReadOnlyList<ColumnaExportacion> Columnas, IReadOnlyList<IReadOnlyList<object?>> Filas) Stock(
        IEnumerable<StockProductoFila> filas, bool verCostos)
    {
        var columnas = new List<ColumnaExportacion>
        {
            new("Código"), new("Producto"), new("Categoría"), new("Laboratorio"), new("Proveedor"), new("Unidad"),
            new("Stock total"), new("Stock disponible"), new("Mínimo"), new("Máximo"), new("Estado"), new("Vence primero"), new("Lotes")
        };
        if (verCostos)
        {
            columnas.Add(new("Valor disponible", Soles));
        }

        return (columnas, filas.Select(f =>
        {
            var fila = new List<object?>
            {
                f.Codigo, f.Nombre, f.Categoria, f.Laboratorio, f.Proveedor, f.UnidadMedida, f.StockTotal, f.StockDisponible, f.StockMinimo,
                f.StockMaximo, f.Estado, f.VencePrimero, f.Lotes
            };
            if (verCostos)
            {
                fila.Add(f.ValorDisponible);
            }

            return (IReadOnlyList<object?>)fila;
        }).ToList());
    }

    public static (IReadOnlyList<ColumnaExportacion> Columnas, IReadOnlyList<IReadOnlyList<object?>> Filas) BajoMinimo(
        IEnumerable<FilaBajoMinimo> filas, bool verCostos)
    {
        var columnas = new List<ColumnaExportacion>
        {
            new("Código"), new("Producto"), new("Categoría"), new("Proveedor"), new("Unidad"), new("Disponible"), new("Mínimo"),
            new("Faltante"), new("Cobertura del mínimo (%)", Decimal2), new("Estado")
        };
        if (verCostos)
        {
            columnas.Add(new("Costo de referencia", Soles));
            columnas.Add(new("Valor de reposición", Soles));
        }

        return (columnas, filas.Select(f =>
        {
            var fila = new List<object?>
            {
                f.Codigo, f.Nombre, f.Categoria, f.Proveedor, f.Unidad, f.Disponible, f.Minimo, f.Faltante,
                f.Minimo > 0 ? Math.Round(f.Cobertura * 100, 2) : null, CodigoBd.Codigo(f.Estado)
            };
            if (verCostos)
            {
                fila.Add(f.CostoReferencia);
                fila.Add(f.ValorReposicion);
            }

            return (IReadOnlyList<object?>)fila;
        }).ToList());
    }

    public static (IReadOnlyList<ColumnaExportacion> Columnas, IReadOnlyList<IReadOnlyList<object?>> Filas) Vencimientos(
        IEnumerable<FilaVencimiento> filas, bool verCostos)
    {
        var columnas = new List<ColumnaExportacion>
        {
            new("Código"), new("Producto"), new("Categoría"), new("Lote"), new("Vencimiento"), new("Días restantes"), new("Estado"),
            new("Cantidad"), new("Almacenes")
        };
        if (verCostos)
        {
            columnas.Add(new("Valor", Soles));
        }

        return (columnas, filas.Select(f =>
        {
            var fila = new List<object?>
            {
                f.Codigo, f.Nombre, f.Categoria, f.NumeroLote, f.FechaVencimiento, f.DiasRestantes, CodigoBd.Codigo(f.Estado), f.Cantidad,
                string.Join(", ", f.Almacenes)
            };
            if (verCostos)
            {
                fila.Add(f.Valor);
            }

            return (IReadOnlyList<object?>)fila;
        }).ToList());
    }

    public static (IReadOnlyList<ColumnaExportacion> Columnas, IReadOnlyList<IReadOnlyList<object?>> Filas) Rotacion(IEnumerable<FilaAnalisis> filas) =>
        ([
            new("Código"), new("Producto"), new("Categoría"), new("Proveedor"), new("Unidad"), new("Disponible"), new("Consumo del periodo"),
            new("Consumo diario", Decimal2), new("Días de inventario", "#,##0"), new("Rotación (veces)", Decimal2), new("Clase")
        ], filas.Select(f => (IReadOnlyList<object?>)
        [
            f.Codigo, f.Nombre, f.Categoria, f.Proveedor, f.Unidad, f.Disponible, f.Consumo, Math.Round(f.ConsumoDiario, 2),
            f.DiasInventario is { } d ? Math.Round(d, 0) : null, f.Indice is { } i ? Math.Round(i, 2) : null, CodigoBd.Texto(f.Clase)
        ]).ToList());

    public static (IReadOnlyList<ColumnaExportacion> Columnas, IReadOnlyList<IReadOnlyList<object?>> Filas) Sobreinventario(
        IEnumerable<FilaSobreinventario> filas, bool verCostos)
    {
        var columnas = new List<ColumnaExportacion>
        {
            new("Código"), new("Producto"), new("Categoría"), new("Unidad"), new("Disponible"), new("Máximo"), new("Consumo diario", Decimal2),
            new("Días de inventario", "#,##0"), new("Motivo"), new("Unidades en exceso")
        };
        if (verCostos)
        {
            columnas.Add(new("Valor inmovilizado", Soles));
        }

        return (columnas, filas.Select(f =>
        {
            var p = f.Producto;
            var fila = new List<object?>
            {
                p.Codigo, p.Nombre, p.Categoria, p.Unidad, p.Disponible, p.Maximo, Math.Round(p.ConsumoDiario, 2),
                p.DiasInventario is { } d ? Math.Round(d, 0) : null, CodigoBd.Texto(f.Motivo), f.Exceso
            };
            if (verCostos)
            {
                fila.Add(Math.Round(f.ValorExceso, 2));
            }

            return (IReadOnlyList<object?>)fila;
        }).ToList());
    }

    public static (IReadOnlyList<ColumnaExportacion> Columnas, IReadOnlyList<IReadOnlyList<object?>> Filas) Reposicion(
        IEnumerable<FilaReposicion> filas, bool verCostos)
    {
        var columnas = new List<ColumnaExportacion>
        {
            new("Código"), new("Producto"), new("Categoría"), new("Proveedor"), new("Unidad"), new("Disponible"), new("Mínimo"), new("Máximo"),
            new("Consumo diario", Decimal2), new("Stock objetivo"), new("Cantidad sugerida")
        };
        if (verCostos)
        {
            columnas.Add(new("Costo de referencia", Soles));
            columnas.Add(new("Costo estimado", Soles));
        }

        return (columnas, filas.Select(f =>
        {
            var p = f.Producto;
            var fila = new List<object?>
            {
                p.Codigo, p.Nombre, p.Categoria, p.Proveedor, p.Unidad, p.Disponible, p.Minimo, p.Maximo, Math.Round(p.ConsumoDiario, 2),
                Math.Ceiling(f.StockObjetivo), f.Sugerida
            };
            if (verCostos)
            {
                fila.Add(p.CostoReferencia);
                fila.Add(f.CostoEstimado is { } c ? Math.Round(c, 2) : null);
            }

            return (IReadOnlyList<object?>)fila;
        }).ToList());
    }

    public static (IReadOnlyList<ColumnaExportacion> Columnas, IReadOnlyList<IReadOnlyList<object?>> Filas) Quiebres(IEnumerable<QuiebreProducto> filas) =>
        ([new("Código"), new("Producto"), new("Categoría"), new("Quiebres"), new("Días sin stock"), new("Último quiebre")],
            filas.Select(q => (IReadOnlyList<object?>)[q.Codigo, q.Nombre, q.Categoria, q.Quiebres, q.DiasSinStock, q.UltimoQuiebre]).ToList());

    /// <summary>Nombre de archivo sin tildes ni espacios: «R01_stock-consolidado_20261128-0930.xlsx».</summary>
    public static string NombreArchivo(string codigo, string titulo, DateTime ahora)
    {
        var limpio = new string(titulo.ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD)
            .Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
            .Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray());
        while (limpio.Contains("--", StringComparison.Ordinal))
        {
            limpio = limpio.Replace("--", "-", StringComparison.Ordinal);
        }

        return $"{codigo}_{limpio.Trim('-')}_{ahora:yyyyMMdd-HHmm}.{Formato}";
    }
}
