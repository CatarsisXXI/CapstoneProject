namespace SBI.Dominio.Reglas;

/// <summary>Cantidades de un lote en un conteo físico.</summary>
public readonly record struct LineaConteo(decimal StockSistema, decimal CantidadContada);

/// <summary>Exactitud del inventario (REQUISITOS §7.7).</summary>
public static class Exactitud
{
    /// <summary>
    /// Exactitud (%) = [1 − Σ|contado − sistema| / Σ contado] × 100, redondeada a 2 decimales.
    /// Devuelve null («Sin datos suficientes») si no hay líneas o Σ contado = 0.
    /// </summary>
    public static decimal? Calcular(IEnumerable<LineaConteo> lineas)
    {
        decimal totalContado = 0, totalDiferencia = 0;
        foreach (var linea in lineas)
        {
            totalContado += linea.CantidadContada;
            totalDiferencia += Math.Abs(linea.CantidadContada - linea.StockSistema);
        }

        if (totalContado == 0)
        {
            return null;
        }

        return Math.Round((1 - totalDiferencia / totalContado) * 100, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>Indica si la exactitud alcanza la meta (parámetro MetaExactitud).</summary>
    public static bool CumpleMeta(decimal? exactitud, decimal meta) => exactitud is { } e && e >= meta;
}
