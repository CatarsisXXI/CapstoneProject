using SBI.Dominio.Enumeraciones;

namespace SBI.Dominio.Reglas;

/// <summary>
/// Orden de criticidad de las alertas de stock (HU02 CA2, REQUISITOS §7.3): primero «Sin stock»;
/// luego «Bajo mínimo» por cobertura ascendente (stock disponible / stock mínimo); a igual
/// cobertura, por nombre. Los demás estados van al final, por nombre.
/// </summary>
public static class Criticidad
{
    public static IReadOnlyList<T> Ordenar<T>(
        IEnumerable<T> elementos,
        Func<T, EstadoStock> estado,
        Func<T, decimal> stockDisponible,
        Func<T, decimal> stockMinimo,
        Func<T, string> nombre) =>
        elementos
            .OrderBy(e => Grupo(estado(e)))
            .ThenBy(e => estado(e) == EstadoStock.BajoMinimo ? Cobertura(stockDisponible(e), stockMinimo(e)) : 0m)
            .ThenBy(e => nombre(e), StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("es-PE"), true))
            .ToList();

    /// <summary>Cobertura = stock disponible / stock mínimo (0 si el mínimo es 0).</summary>
    public static decimal Cobertura(decimal stockDisponible, decimal stockMinimo) =>
        stockMinimo <= 0 ? 0 : Math.Max(0, stockDisponible) / stockMinimo;

    private static int Grupo(EstadoStock estado) => estado switch
    {
        EstadoStock.SinStock => 0,
        EstadoStock.BajoMinimo => 1,
        _ => 2
    };
}
