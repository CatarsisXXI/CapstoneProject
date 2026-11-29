using System.ComponentModel.DataAnnotations;
using System.Globalization;
using SBI.Dominio.Entidades;
using SBI.Infraestructura.Cargas;
using SBI.Infraestructura.Consultas;

namespace SBI.Web.Modelos;

public sealed class InicioSesionModelo
{
    [Required(ErrorMessage = "Escribe tu usuario.")]
    [Display(Name = "Usuario")]
    public string Usuario { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escribe tu contraseña.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Clave { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}

public sealed class CambiarClaveModelo
{
    [Required(ErrorMessage = "Escribe tu contraseña actual.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña actual")]
    public string ClaveActual { get; set; } = string.Empty;

    [Required(ErrorMessage = "Escribe la nueva contraseña.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nueva contraseña")]
    public string ClaveNueva { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirma la nueva contraseña.")]
    [DataType(DataType.Password)]
    [Compare(nameof(ClaveNueva), ErrorMessage = "La confirmación no coincide con la nueva contraseña.")]
    [Display(Name = "Confirma la nueva contraseña")]
    public string Confirmacion { get; set; } = string.Empty;
}

/// <summary>Filtros de stock en la cadena de consulta (HU11): se pueden compartir y recargar.</summary>
public sealed class FiltroStockModelo
{
    public int? Categoria { get; set; }
    public int? Proveedor { get; set; }
    public int? Laboratorio { get; set; }
    public int? Almacen { get; set; }
    public string? Estado { get; set; }
    public string? Q { get; set; }
    /// <summary>Id del corte de dw para consultar el stock a una fecha pasada; vacío = vigente.</summary>
    public int? Corte { get; set; }
    public string? Orden { get; set; }
    public bool Desc { get; set; }
    public int Pagina { get; set; } = 1;

    public FiltroStock ADominio() => new(Categoria, Proveedor, Laboratorio, Almacen, string.IsNullOrWhiteSpace(Estado) ? null : Estado,
        string.IsNullOrWhiteSpace(Q) ? null : Q.Trim());

    public bool HayFiltros => ADominio().HayFiltros || Corte is not null;

    /// <summary>Valores de ruta para enlaces que conservan los filtros.</summary>
    public Dictionary<string, string?> Ruta(object? cambios = null)
    {
        var ruta = new Dictionary<string, string?>
        {
            ["categoria"] = Categoria?.ToString(), ["proveedor"] = Proveedor?.ToString(), ["laboratorio"] = Laboratorio?.ToString(),
            ["almacen"] = Almacen?.ToString(), ["estado"] = Estado, ["q"] = Q, ["corte"] = Corte?.ToString(),
            ["orden"] = Orden, ["desc"] = Desc ? "true" : null, ["pagina"] = Pagina > 1 ? Pagina.ToString() : null
        };
        if (cambios is not null)
        {
            foreach (var p in cambios.GetType().GetProperties())
            {
                var valor = p.GetValue(cambios);
                ruta[p.Name.ToLowerInvariant()] = valor switch { null => null, bool b => b ? "true" : null, _ => valor.ToString() };
            }
        }

        return ruta.Where(r => !string.IsNullOrEmpty(r.Value)).ToDictionary(r => r.Key, r => r.Value);
    }
}

public sealed record PanelModelo(
    FiltroStockModelo Filtro,
    OpcionesFiltro Opciones,
    ResumenStock Resumen,
    IReadOnlyList<ValorCategoria> Categorias,
    IReadOnlyList<LotesPorMes> Vencimientos,
    bool VerCostos,
    AlertasPanelModelo Alertas);

public sealed record StockModelo(
    FiltroStockModelo Filtro,
    OpcionesFiltro Opciones,
    PaginaResultado<StockProductoFila> Pagina,
    decimal ValorFiltrado,
    IReadOnlyList<CorteDisponible> Cortes,
    CorteDisponible? CorteSeleccionado,
    bool VerCostos);

public sealed record ProductoStockModelo(StockProductoFila Producto, IReadOnlyList<StockLoteFila> Lotes, bool VerCostos);

public sealed class FiltroCargasModelo
{
    public DateOnly? Desde { get; set; }
    public DateOnly? Hasta { get; set; }
    public string? Tipo { get; set; }
    public string? Estado { get; set; }
    public int Pagina { get; set; } = 1;
}

public sealed record CargasReporteModelo(FiltroCargasModelo Filtro, PaginaResultado<FilaCarga> Pagina);

public sealed record DetalleCargaModelo(Carga Carga, string Usuario, ResumenCarga Resumen, IReadOnlyList<Rechazo> Rechazos,
    IReadOnlyList<Diferencia> Diferencias);

public sealed record CargasModelo(IReadOnlyList<FilaCarga> Recientes, DetalleCargaModelo? Resultado, bool PuedeEjecutar, bool VerHistorial,
    int TamanoMaximoMb);

public sealed record CentroReportesModelo(IReadOnlyList<IGrouping<string, Reporte>> Grupos);

/// <summary>Paginación de los listados: página actual, total y cómo construir el enlace de cada página.</summary>
public sealed record PaginacionModelo(int Pagina, int Paginas, Func<int, string?> Url);

/// <summary>Datos del formulario de filtros de stock (panel y R01).</summary>
public sealed record FiltrosStockVista(string Accion, FiltroStockModelo Filtro, OpcionesFiltro Opciones, bool IncluirEstado,
    IReadOnlyList<CorteDisponible>? Cortes = null);

// ------------------------------------------------------------------ reportes operativos del Sprint 2

/// <summary>R02: productos sin stock y bajo mínimo con sus filtros.</summary>
public sealed record BajoMinimoModelo(FiltroStockModelo Filtro, OpcionesFiltro Opciones, IReadOnlyList<FilaBajoMinimo> Filas, int Total, int Pagina,
    int Paginas, bool VerCostos);

public sealed class FiltroVencimientosModelo
{
    public int? Horizonte { get; set; }
    public int? Categoria { get; set; }
    public int? Almacen { get; set; }
    /// <summary>Vencido, PorVencer o vacío (ambos).</summary>
    public string? Estado { get; set; }
    public string? Q { get; set; }

    public bool HayFiltros => Horizonte is not null || Categoria is not null || Almacen is not null || !string.IsNullOrWhiteSpace(Estado) || !string.IsNullOrWhiteSpace(Q);

    public Dictionary<string, string?> Ruta(object? cambios = null)
    {
        var ruta = new Dictionary<string, string?>
        {
            ["horizonte"] = Horizonte?.ToString(), ["categoria"] = Categoria?.ToString(), ["almacen"] = Almacen?.ToString(), ["estado"] = Estado, ["q"] = Q
        };
        foreach (var p in cambios?.GetType().GetProperties() ?? [])
        {
            ruta[p.Name.ToLowerInvariant()] = p.GetValue(cambios)?.ToString();
        }

        return ruta.Where(r => !string.IsNullOrEmpty(r.Value)).ToDictionary(r => r.Key, r => r.Value);
    }
}

/// <summary>R03: lotes vencidos y por vencer, en grupos diferenciados (HU03 CA2).</summary>
public sealed record VencimientosModelo(FiltroVencimientosModelo Filtro, OpcionesFiltro Opciones, int Horizonte, int HorizontePorDefecto,
    ReporteVencimientos Reporte, bool VerCostos);

/// <summary>R04: disponibilidad por código o nombre (HU07).</summary>
public sealed record DisponibilidadModelo(string? Q, ReporteDisponibilidad Reporte);

/// <summary>Bloque de alertas del panel (HU02): los más críticos primero y el total para el enlace a R02.</summary>
public sealed record AlertasPanelModelo(IReadOnlyList<FilaBajoMinimo> Primeras, int Total, string? EnlaceTodas);

// ------------------------------------------------------------------ análisis del inventario del Sprint 3

/// <summary>
/// Filtros de R09, R10 y R11 en la cadena de consulta: periodo del consumo, categoría, proveedor, almacén, texto y
/// situación (clase de rotación en R09, motivo del sobreinventario en R10).
/// </summary>
public sealed class FiltroAnalisisModelo
{
    public DateOnly? Desde { get; set; }
    public DateOnly? Hasta { get; set; }
    public int? Categoria { get; set; }
    public int? Proveedor { get; set; }
    public int? Almacen { get; set; }
    public string? Q { get; set; }
    public string? Situacion { get; set; }
    public int Pagina { get; set; } = 1;

    public FiltroStock ADominio() => new(Categoria, Proveedor, IdAlmacen: Almacen, Texto: string.IsNullOrWhiteSpace(Q) ? null : Q.Trim());

    public bool HayFiltros => Desde is not null || Hasta is not null || Categoria is not null || Proveedor is not null || Almacen is not null
                              || !string.IsNullOrWhiteSpace(Q) || !string.IsNullOrWhiteSpace(Situacion);

    public Dictionary<string, string?> Ruta(object? cambios = null)
    {
        var ruta = new Dictionary<string, string?>
        {
            ["desde"] = Iso(Desde), ["hasta"] = Iso(Hasta), ["categoria"] = Categoria?.ToString(), ["proveedor"] = Proveedor?.ToString(),
            ["almacen"] = Almacen?.ToString(), ["q"] = Q, ["situacion"] = Situacion, ["pagina"] = Pagina > 1 ? Pagina.ToString() : null
        };
        foreach (var p in cambios?.GetType().GetProperties() ?? [])
        {
            ruta[p.Name.ToLowerInvariant()] = p.GetValue(cambios) switch
            {
                null => null,
                DateOnly fecha => Iso(fecha),
                var valor => valor.ToString()
            };
        }

        return ruta.Where(r => !string.IsNullOrEmpty(r.Value)).ToDictionary(r => r.Key, r => r.Value);
    }

    public static string? Iso(DateOnly? fecha) => fecha?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}

/// <summary>Opción de la lista «situación» de los filtros de análisis.</summary>
public sealed record OpcionSituacion(string Valor, string Texto);

/// <summary>Datos del formulario de filtros de R09, R10 y R11.</summary>
public sealed record FiltrosAnalisisVista(string Accion, FiltroAnalisisModelo Filtro, OpcionesFiltro Opciones, PeriodoResuelto Periodo,
    string EtiquetaSituacion, IReadOnlyList<OpcionSituacion> Situaciones);

/// <summary>R09, R10 y R11: filas de la página, paginación, umbrales vigentes y si el perfil ve costos.</summary>
public sealed record AnalisisModelo<T>(FiltrosAnalisisVista Filtros, IReadOnlyList<T> Filas, int Total, int Pagina, int Paginas,
    UmbralesAnalisis Umbrales, bool VerCostos)
{
    public FiltroAnalisisModelo Filtro => Filtros.Filtro;

    public PeriodoAnalisis Periodo => Filtros.Periodo.Periodo;
}

// ------------------------------------------------------------------ tablero de indicadores de gestión del Sprint 4

/// <summary>Exactitud de un conteo cerrado para la serie del tablero (HU09); nula si el conteo no tiene datos suficientes.</summary>
public sealed record ExactitudConteo(SBI.Infraestructura.Conteos.FilaConteo Conteo, decimal? Exactitud);

/// <summary>R12: quiebres del periodo, último conteo cerrado y su serie, clases de rotación, alertas y tiempos de los reportes.</summary>
public sealed record TableroModelo(
    FiltrosAnalisisVista Filtros,
    ReporteQuiebres Quiebres,
    SBI.Infraestructura.Conteos.ResultadoConteo? UltimoConteo,
    IReadOnlyList<ExactitudConteo> Historial,
    decimal MetaExactitud,
    IReadOnlyDictionary<SBI.Dominio.Enumeraciones.ClaseRotacion, int> Clases,
    IReadOnlyList<TiempoReporte> Tiempos,
    ResumenBajoMinimo Alertas,
    int Sobreinventario)
{
    public FiltroAnalisisModelo Filtro => Filtros.Filtro;

    public PeriodoAnalisis Periodo => Filtros.Periodo.Periodo;
}
