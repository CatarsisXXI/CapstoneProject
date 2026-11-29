namespace SBI.Dominio.Reglas;

/// <summary>Validación del RUC peruano (REQUISITOS §7.5).</summary>
public static class Ruc
{
    private static readonly int[] Factores = [5, 4, 3, 2, 7, 6, 5, 4, 3, 2];
    private static readonly string[] Prefijos = ["10", "15", "16", "17", "20"];

    /// <summary>Regla mínima de las cargas: 11 dígitos.</summary>
    public static bool TieneOnceDigitos(string? ruc) => ruc is { Length: 11 } && ruc.All(char.IsAsciiDigit);

    /// <summary>
    /// Validación completa (HU19 CA2): 11 dígitos, prefijo 10, 15, 16, 17 o 20 y dígito verificador
    /// con factores 5, 4, 3, 2, 7, 6, 5, 4, 3, 2; dígito = 11 − (suma mod 11), con 10 → 0 y 11 → 1.
    /// </summary>
    public static bool EsValido(string? ruc)
    {
        if (!TieneOnceDigitos(ruc) || !Prefijos.Contains(ruc![..2]))
        {
            return false;
        }

        var suma = 0;
        for (var i = 0; i < Factores.Length; i++)
        {
            suma += (ruc[i] - '0') * Factores[i];
        }

        var digito = 11 - suma % 11;
        digito = digito switch { 10 => 0, 11 => 1, _ => digito };
        return digito == ruc[10] - '0';
    }
}
