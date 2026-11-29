using SBI.Dominio.Enumeraciones;

namespace SBI.Dominio.Reglas;

/// <summary>
/// Estado del stock de un producto (REQUISITOS §7.2), calculado con el stock disponible: lotes activos,
/// no vencidos y en almacenes que cuentan como disponibles (DD26, DD31). La vista inv.vw_stock_producto
/// aplica la misma regla con CASE y una prueba verifica que ambas coincidan.
/// </summary>
public static class ReglasStock
{
    public static EstadoStock Estado(decimal stockDisponible, decimal stockMinimo, decimal? stockMaximo)
    {
        if (stockDisponible <= 0)
        {
            return EstadoStock.SinStock;
        }

        if (stockDisponible < stockMinimo)
        {
            return EstadoStock.BajoMinimo;
        }

        if (stockMaximo is { } maximo && stockDisponible > maximo)
        {
            return EstadoStock.Sobreinventario;
        }

        return EstadoStock.Normal;
    }

    /// <summary>Unidades que faltan para llegar al mínimo (0 si ya lo alcanza).</summary>
    public static decimal FaltanteParaMinimo(decimal stockDisponible, decimal stockMinimo) =>
        Math.Max(0, stockMinimo - Math.Max(0, stockDisponible));

    /// <summary>Un almacén cuenta como disponible por defecto si es de aprobados u otro tipo operativo (DD31).</summary>
    public static bool CuentaDisponiblePorDefecto(TipoAlmacen tipo) => tipo is TipoAlmacen.Aprobados or TipoAlmacen.Otro;
}
