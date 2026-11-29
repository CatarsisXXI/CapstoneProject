using SBI.Dominio.Enumeraciones;

namespace SBI.Dominio.Reglas;

/// <summary>Estado de vencimiento de un lote (REQUISITOS §7.4).</summary>
public static class ReglasVencimiento
{
    /// <summary>Horizonte por defecto del parámetro DiasAlertaVencimiento.</summary>
    public const int HorizontePorDefecto = 90;

    /// <summary>Vencido si la fecha es anterior a hoy; por vencer si faltan entre 0 y el horizonte; si no, vigente.
    /// Un lote sin fecha de vencimiento se considera vigente.</summary>
    public static EstadoVencimiento Estado(DateOnly? fechaVencimiento, DateOnly hoy, int horizonteDias = HorizontePorDefecto)
    {
        if (fechaVencimiento is not { } fecha)
        {
            return EstadoVencimiento.Vigente;
        }

        var dias = DiasRestantes(fecha, hoy);
        if (dias < 0)
        {
            return EstadoVencimiento.Vencido;
        }

        return dias <= horizonteDias ? EstadoVencimiento.PorVencer : EstadoVencimiento.Vigente;
    }

    public static int DiasRestantes(DateOnly fechaVencimiento, DateOnly hoy) => fechaVencimiento.DayNumber - hoy.DayNumber;

    /// <summary>Un lote está vencido si su fecha es anterior a hoy; no cuenta como disponible (DD26).</summary>
    public static bool EstaVencido(DateOnly? fechaVencimiento, DateOnly hoy) => fechaVencimiento is { } f && f < hoy;
}
