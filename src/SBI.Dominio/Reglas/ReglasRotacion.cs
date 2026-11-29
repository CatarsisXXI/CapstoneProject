using SBI.Dominio.Enumeraciones;

namespace SBI.Dominio.Reglas;

/// <summary>
/// Consumo y rotación de un producto en un periodo (HU04, REQUISITOS §7.9, DD44 y DD45). El consumo son las
/// ventas menos las devoluciones de clientes; los traslados entre almacenes, las compras, los ajustes y las
/// sincronizaciones no son demanda. La rotación se clasifica por los días de inventario: cuántos días dura el
/// stock disponible al ritmo de consumo del periodo. Es un cálculo directo sobre datos registrados, sin modelos
/// predictivos.
/// </summary>
public static class ReglasRotacion
{
    /// <summary>Código de transacción de latgroup de una venta (salida que es demanda).</summary>
    public const string CodigoVenta = "MSV";

    /// <summary>Código de transacción de latgroup de una devolución de cliente (descuenta demanda).</summary>
    public const string CodigoDevolucionCliente = "MDC";

    public const int DiasPeriodoPorDefecto = 90;
    public const int DiasAltaPorDefecto = 30;
    public const int DiasBajaPorDefecto = 90;

    /// <summary>
    /// Decimales con que se redondean los resultados intermedios. El consumo diario es una división periódica
    /// (10 500 / 90 = 116,666…) y, sin redondear, 116,666… × 30 da 3 500,000…001 en lugar de 3 500, lo que movería
    /// una unidad la sugerencia o un producto de clase en el límite exacto.
    /// </summary>
    public const int Decimales = 6;

    /// <summary>Cuánto suma un movimiento al consumo: + venta, − devolución de cliente, 0 cualquier otro.</summary>
    public static decimal AporteAlConsumo(TipoMovimiento tipo, string? documentoReferencia, decimal cantidad) =>
        (tipo, documentoReferencia) switch
        {
            (TipoMovimiento.Salida, CodigoVenta) => cantidad,
            (TipoMovimiento.Ingreso, CodigoDevolucionCliente) => -cantidad,
            _ => 0
        };

    /// <summary>Consumo promedio diario = consumo del periodo / días del periodo (0 si no hubo consumo neto).</summary>
    public static decimal ConsumoPromedioDiario(decimal consumoPeriodo, int diasPeriodo) =>
        diasPeriodo <= 0 ? 0 : Math.Max(0, consumoPeriodo) / diasPeriodo;

    /// <summary>Días de inventario = stock disponible / consumo promedio diario; nulo si no hubo consumo.</summary>
    public static decimal? DiasInventario(decimal stockDisponible, decimal consumoDiario) =>
        consumoDiario <= 0 ? null : Math.Round(Math.Max(0, stockDisponible) / consumoDiario, Decimales);

    /// <summary>Índice de rotación = consumo del periodo / stock disponible (veces); nulo si no hay stock disponible.</summary>
    public static decimal? Indice(decimal consumoPeriodo, decimal stockDisponible) =>
        stockDisponible <= 0 ? null : Math.Max(0, consumoPeriodo) / stockDisponible;

    /// <summary>
    /// Alta si el stock dura hasta <paramref name="diasAlta"/> días; media hasta <paramref name="diasBaja"/>;
    /// baja si dura más; sin movimiento si no hubo consumo en el periodo.
    /// </summary>
    public static ClaseRotacion Clasificar(decimal consumoDiario, decimal? diasInventario, int diasAlta = DiasAltaPorDefecto,
        int diasBaja = DiasBajaPorDefecto)
    {
        if (consumoDiario <= 0 || diasInventario is not { } dias)
        {
            return ClaseRotacion.SinMovimiento;
        }

        if (dias <= diasAlta)
        {
            return ClaseRotacion.Alta;
        }

        return dias <= diasBaja ? ClaseRotacion.Media : ClaseRotacion.Baja;
    }
}
