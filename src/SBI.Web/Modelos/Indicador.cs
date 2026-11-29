using System.Globalization;

namespace SBI.Web.Modelos;

/// <summary>Tono de una tarjeta: el color siempre va acompañado de texto (accesibilidad).</summary>
public enum TonoIndicador
{
    Neutro,
    Critico,
    Alerta,
    Normal,
    Sobre
}

/// <summary>Tarjeta de la franja de indicadores (REQUISITOS §7.1, DD21).</summary>
public sealed record Indicador(
    string Codigo,
    string Titulo,
    string Valor,
    TonoIndicador Tono = TonoIndicador.Neutro,
    string? Detalle = null,
    string? Enlace = null,
    string Icono = "bi-bar-chart");

/// <summary>Formatos de la cultura es-PE: S/ 1,234.56, separador de miles y dd/MM/yyyy.</summary>
public static class Formatos
{
    public static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-PE");

    public static string Soles(decimal valor) => "S/ " + valor.ToString("N2", Cultura);

    public static string Cantidad(decimal valor) =>
        valor == Math.Truncate(valor) ? valor.ToString("N0", Cultura) : valor.ToString("N2", Cultura);

    public static string Entero(int valor) => valor.ToString("N0", Cultura);

    public static string Porcentaje(decimal valor) => valor.ToString("N2", Cultura) + " %";

    public static string Fecha(DateOnly? fecha) => fecha?.ToString("dd/MM/yyyy", Cultura) ?? "—";

    public static string Fecha(DateTime? fecha) => fecha?.ToString("dd/MM/yyyy", Cultura) ?? "—";

    public static string FechaHora(DateTime? fecha) => fecha?.ToString("dd/MM/yyyy HH:mm", Cultura) ?? "—";

    /// <summary>Clase CSS de un estado de stock o de carga: «Bajo mínimo» → «est-bajo-minimo».</summary>
    public static string ClaseEstado(string? estado) =>
        "est-" + (estado ?? string.Empty).ToLowerInvariant().Replace(' ', '-').Replace('í', 'i').Replace('ó', 'o');
}
