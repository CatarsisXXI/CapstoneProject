using System.Text.RegularExpressions;

namespace SBI.Infraestructura.Latgroup;

/// <summary>Resultado de evaluar los privilegios de la cuenta usada para leer latgroup.</summary>
public sealed record ResultadoPrivilegios(bool EsSoloLectura, IReadOnlyList<string> Grants, IReadOnlyList<string> PrivilegiosNoPermitidos)
{
    public string Mensaje => EsSoloLectura
        ? "La cuenta solo tiene privilegios de lectura."
        : "La cuenta tiene privilegios distintos de SELECT, SHOW VIEW o USAGE: "
          + string.Join(", ", PrivilegiosNoPermitidos)
          + ". Usa la cuenta de solo lectura sbi_lectura (decisión DD15).";
}

/// <summary>
/// Verifica que la cuenta de MySQL solo pueda leer (DD15). Analiza el texto de SHOW GRANTS: cualquier
/// privilegio distinto de SELECT, SHOW VIEW o USAGE, la opción WITH GRANT OPTION o un rol asignado
/// (cuyo contenido no se puede verificar desde aquí) hacen que la cuenta se rechace.
/// </summary>
public static partial class VerificadorPrivilegios
{
    private static readonly HashSet<string> Permitidos = new(StringComparer.OrdinalIgnoreCase)
    {
        "SELECT", "SHOW VIEW", "USAGE"
    };

    public static ResultadoPrivilegios Evaluar(IEnumerable<string> grants)
    {
        var lista = grants.Where(g => !string.IsNullOrWhiteSpace(g)).Select(g => g.Trim()).ToList();
        var noPermitidos = new List<string>();

        foreach (var grant in lista)
        {
            var coincidencia = GrantConObjeto().Match(grant);
            if (!coincidencia.Success)
            {
                // GRANT `rol`@`%` TO ... : un rol puede incluir privilegios de escritura.
                noPermitidos.Add($"rol o privilegio no reconocido ({grant})");
                continue;
            }

            foreach (var privilegio in DividirPrivilegios(coincidencia.Groups["privilegios"].Value))
            {
                if (!Permitidos.Contains(privilegio))
                {
                    noPermitidos.Add(privilegio);
                }
            }

            if (grant.Contains("WITH GRANT OPTION", StringComparison.OrdinalIgnoreCase))
            {
                noPermitidos.Add("WITH GRANT OPTION");
            }
        }

        if (lista.Count == 0)
        {
            noPermitidos.Add("sin información de privilegios");
        }

        var distintos = noPermitidos.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return new ResultadoPrivilegios(distintos.Count == 0, lista, distintos);
    }

    /// <summary>Separa la lista de privilegios ignorando las listas de columnas: SELECT (a, b), INSERT.</summary>
    private static IEnumerable<string> DividirPrivilegios(string texto)
    {
        var sinColumnas = ListaColumnas().Replace(texto, string.Empty);
        return sinColumnas
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(p => EspaciosMultiples().Replace(p, " ").ToUpperInvariant());
    }

    [GeneratedRegex(@"^GRANT\s+(?<privilegios>.+?)\s+ON\s+.+?\s+TO\s+", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex GrantConObjeto();

    [GeneratedRegex(@"\([^)]*\)")]
    private static partial Regex ListaColumnas();

    [GeneratedRegex(@"\s+")]
    private static partial Regex EspaciosMultiples();
}
