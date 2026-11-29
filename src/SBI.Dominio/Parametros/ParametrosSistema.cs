namespace SBI.Dominio.Parametros;

/// <summary>Definición de un parámetro del sistema (seg.parametro), REQUISITOS §7.8.</summary>
public sealed record DefinicionParametro(string Clave, string ValorPorDefecto, string Tipo, string Descripcion);

/// <summary>Claves y valores por defecto de los parámetros del sistema.</summary>
public static class ParametrosSistema
{
    public const string DiasAlertaVencimiento = "DiasAlertaVencimiento";
    public const string MaxPorcentajeRechazo = "MaxPorcentajeRechazo";
    public const string MinPorcentajeExtraccion = "MinPorcentajeExtraccion";
    public const string MetaExactitud = "MetaExactitud";
    public const string TamanoPagina = "TamanoPagina";
    public const string DiasPeriodoRotacion = "DiasPeriodoRotacion";
    public const string DiasRotacionAlta = "DiasRotacionAlta";
    public const string DiasRotacionBaja = "DiasRotacionBaja";
    public const string DiasCoberturaExceso = "DiasCoberturaExceso";
    public const string DiasCoberturaReposicion = "DiasCoberturaReposicion";

    public static IReadOnlyList<DefinicionParametro> Todos { get; } =
    [
        new(DiasAlertaVencimiento, "90", "entero", "Horizonte de «por vencer» en días"),
        new(MaxPorcentajeRechazo, "20", "decimal", "Porcentaje de filas rechazadas a partir del cual se anula una carga"),
        new(MinPorcentajeExtraccion, "80", "decimal", "Mínimo de productos respecto de la última carga completada"),
        new(MetaExactitud, "95", "decimal", "Meta de exactitud del inventario (%)"),
        new(TamanoPagina, "25", "entero", "Filas por página en los listados"),
        new(DiasPeriodoRotacion, "90", "entero", "Días del periodo por defecto para calcular el consumo (rotación, sobreinventario y reposición)"),
        new(DiasRotacionAlta, "30", "entero", "Días de inventario hasta los que la rotación es alta"),
        new(DiasRotacionBaja, "90", "entero", "Días de inventario a partir de los cuales la rotación es baja"),
        new(DiasCoberturaExceso, "180", "entero", "Días de inventario a partir de los cuales hay sobreinventario"),
        new(DiasCoberturaReposicion, "30", "entero", "Días de consumo que cubre la sugerencia de reposición, además del mínimo")
    ];
}
