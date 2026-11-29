using SBI.Dominio.Enumeraciones;

namespace SBI.Dominio.Reglas;

/// <summary>Quiebres de un producto en el periodo: cuántas veces se quedó sin stock y cuántos días estuvo así.</summary>
/// <param name="DiasDeQuiebre">Posición (1 = primer día del periodo) de cada día en que el stock llegó a cero.</param>
public sealed record AnalisisQuiebres(int Quiebres, int DiasSinStock, bool TuvoStock, IReadOnlyList<int> DiasDeQuiebre);

/// <summary>
/// Quiebres de stock (HU08, REQUISITOS §7.12, DD50). Un quiebre ocurre el día en que el stock disponible de un producto
/// llega a cero después de haber tenido unidades el día anterior; los días sin stock solo se cuentan para los productos
/// que tuvieron stock en algún momento del periodo, para no mezclar los productos que ya no se comercializan.
/// </summary>
public static class ReglasQuiebres
{
    /// <param name="stockDiario">
    /// Stock disponible al cierre de cada día: la posición 0 es el día anterior al periodo y las posiciones 1 a n, los días
    /// del periodo.
    /// </param>
    public static AnalisisQuiebres Analizar(IReadOnlyList<decimal> stockDiario)
    {
        if (stockDiario.Count < 2)
        {
            return new AnalisisQuiebres(0, 0, stockDiario.Any(s => s > 0), []);
        }

        var tuvoStock = stockDiario.Any(s => s > 0);
        var dias = new List<int>();
        var sinStock = 0;
        for (var i = 1; i < stockDiario.Count; i++)
        {
            if (stockDiario[i] > 0)
            {
                continue;
            }

            if (tuvoStock)
            {
                sinStock++;
            }

            if (stockDiario[i - 1] > 0)
            {
                dias.Add(i);
            }
        }

        return new AnalisisQuiebres(dias.Count, sinStock, tuvoStock, dias);
    }

    /// <summary>
    /// Disponibilidad (%) = [1 − días sin stock / (productos evaluados × días del periodo)] × 100, con dos decimales;
    /// nula si no hay productos que evaluar.
    /// </summary>
    public static decimal? Disponibilidad(int diasSinStock, int productosEvaluados, int diasPeriodo)
    {
        if (productosEvaluados <= 0 || diasPeriodo <= 0)
        {
            return null;
        }

        var total = (decimal)productosEvaluados * diasPeriodo;
        return Math.Round((1 - Math.Min(diasSinStock, total) / total) * 100, 2);
    }

    /// <summary>
    /// Cuánto cambia el stock de un lote en un almacén con cada movimiento. La sincronización no cuenta: solo registra
    /// el saldo que ya explican los movimientos de latgroup, y sumarla duplicaría el cambio.
    /// </summary>
    public static decimal Efecto(TipoMovimiento tipo, decimal cantidad) => tipo switch
    {
        TipoMovimiento.Ingreso or TipoMovimiento.AjustePositivo => cantidad,
        TipoMovimiento.Salida or TipoMovimiento.AjusteNegativo => -cantidad,
        _ => 0
    };
}
