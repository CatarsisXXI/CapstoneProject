using SBI.Dominio.Enumeraciones;

namespace SBI.Dominio.Reglas;

/// <summary>Resultado de evaluar el sobreinventario de un producto: motivo y unidades que sobran.</summary>
public sealed record Sobreinventario(MotivoSobreinventario Motivo, decimal Exceso);

/// <summary>
/// Exceso de stock de un producto (HU05, RF08, REQUISITOS §7.10, DD46): el stock disponible supera el máximo
/// definido o la demanda promedio del periodo. Se evalúa en este orden: sobre el máximo; con stock pero sin ventas
/// en el periodo (todo el stock está inmovilizado); y cobertura mayor que los días configurados.
/// </summary>
public static class ReglasSobreinventario
{
    public const int DiasCoberturaPorDefecto = 180;

    /// <returns>Nulo si el producto no está en sobreinventario.</returns>
    public static Sobreinventario? Evaluar(decimal stockDisponible, decimal? stockMaximo, decimal consumoDiario,
        int diasCoberturaExceso = DiasCoberturaPorDefecto)
    {
        if (stockDisponible <= 0)
        {
            return null;
        }

        if (stockMaximo is { } maximo && stockDisponible > maximo)
        {
            return new Sobreinventario(MotivoSobreinventario.SobreMaximo, stockDisponible - maximo);
        }

        if (consumoDiario <= 0)
        {
            return new Sobreinventario(MotivoSobreinventario.SinVentas, stockDisponible);
        }

        var cobertura = Math.Round(consumoDiario * diasCoberturaExceso, ReglasRotacion.Decimales);
        return stockDisponible > cobertura
            ? new Sobreinventario(MotivoSobreinventario.CoberturaExcesiva, stockDisponible - cobertura)
            : null;
    }
}
