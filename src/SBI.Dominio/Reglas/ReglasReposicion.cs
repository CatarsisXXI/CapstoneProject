namespace SBI.Dominio.Reglas;

/// <summary>
/// Sugerencia de reposición (HU06, RF13, REQUISITOS §7.11, DD47) con el stock disponible, el stock mínimo y el
/// consumo promedio del periodo: se repone hasta cubrir el mínimo más el consumo de los próximos días configurados,
/// sin pasar del máximo si está definido. Es una regla fija y explicable, no un pronóstico.
/// </summary>
public static class ReglasReposicion
{
    public const int DiasCoberturaPorDefecto = 30;

    /// <summary>Stock objetivo = mínimo + consumo diario × días de cobertura, limitado al máximo si está definido.</summary>
    public static decimal StockObjetivo(decimal stockMinimo, decimal? stockMaximo, decimal consumoDiario, int diasCobertura = DiasCoberturaPorDefecto)
    {
        var objetivo = Math.Round(Math.Max(0, stockMinimo) + Math.Max(0, consumoDiario) * Math.Max(0, diasCobertura), ReglasRotacion.Decimales);
        return stockMaximo is { } maximo && objetivo > maximo ? maximo : objetivo;
    }

    /// <summary>
    /// Unidades sugeridas = stock objetivo − stock disponible, redondeadas al entero superior; nunca negativas y,
    /// si hay máximo, nunca tantas que el stock lo supere.
    /// </summary>
    public static decimal CantidadSugerida(decimal stockDisponible, decimal stockMinimo, decimal? stockMaximo, decimal consumoDiario,
        int diasCobertura = DiasCoberturaPorDefecto)
    {
        var disponible = Math.Max(0, stockDisponible);
        var faltante = StockObjetivo(stockMinimo, stockMaximo, consumoDiario, diasCobertura) - disponible;
        if (faltante <= 0)
        {
            return 0;
        }

        var sugerida = Math.Ceiling(faltante);
        return stockMaximo is { } maximo ? Math.Min(sugerida, Math.Floor(maximo - disponible)) : sugerida;
    }
}
