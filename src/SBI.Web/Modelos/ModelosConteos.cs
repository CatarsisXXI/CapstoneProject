using System.Text.Json;
using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Conteos;
using SBI.Infraestructura.Consultas;

namespace SBI.Web.Modelos;

// ------------------------------------------------------------------ conteo físico (HU14)

public sealed record ConteosModelo(IReadOnlyList<FilaConteo> Conteos, IReadOnlyList<Opcion> Almacenes, int? Almacen, EstadoConteo? Estado);

public sealed record RegistroConteoModelo(FilaConteo Conteo, IReadOnlyList<LineaRegistro> Lineas);

/// <summary>R05: conteo elegido con sus diferencias y el historial de conteos cerrados (HU14 CA2 y CA3).</summary>
public sealed record ConteosReporteModelo(int? Almacen, IReadOnlyList<Opcion> Almacenes, IReadOnlyList<FilaConteo> Cerrados, ResultadoConteo? Resultado,
    IReadOnlyDictionary<int, decimal?> Exactitudes, decimal Meta);

// ------------------------------------------------------------------ R07 auditoría

public sealed class FiltroAuditoriaModelo
{
    public DateOnly? Desde { get; set; }
    public DateOnly? Hasta { get; set; }
    public string? Usuario { get; set; }
    public string? Entidad { get; set; }
    public AccionAuditoria? Accion { get; set; }
    public int Pagina { get; set; } = 1;

    public bool HayFiltros => Desde is not null || Hasta is not null || !string.IsNullOrWhiteSpace(Usuario) || !string.IsNullOrWhiteSpace(Entidad) || Accion is not null;

    public FiltroAuditoria ADominio() => new(Desde, Hasta, string.IsNullOrWhiteSpace(Usuario) ? null : Usuario, string.IsNullOrWhiteSpace(Entidad) ? null : Entidad, Accion);

    public Dictionary<string, string?> Ruta(object? cambios = null)
    {
        var ruta = new Dictionary<string, string?>
        {
            ["desde"] = Desde?.ToString("yyyy-MM-dd"), ["hasta"] = Hasta?.ToString("yyyy-MM-dd"), ["usuario"] = Usuario, ["entidad"] = Entidad,
            ["accion"] = Accion?.ToString(), ["pagina"] = Pagina > 1 ? Pagina.ToString() : null
        };
        foreach (var p in cambios?.GetType().GetProperties() ?? [])
        {
            ruta[p.Name.ToLowerInvariant()] = p.GetValue(cambios)?.ToString();
        }

        return ruta.Where(r => !string.IsNullOrEmpty(r.Value)).ToDictionary(r => r.Key, r => r.Value);
    }
}

public sealed record AuditoriaReporteModelo(FiltroAuditoriaModelo Filtro, PaginaResultado<Auditoria> Pagina, IReadOnlyList<string> Usuarios,
    IReadOnlyList<string> Entidades, bool VerCostos);

/// <summary>Lee los valores anteriores y nuevos que guarda seg.auditoria (JSON) como una lista de cambios por campo.</summary>
public static class CambiosAuditoria
{
    private static readonly HashSet<string> Ocultos = ["Id", "Version", "FechaCreacion", "FechaModificacion", "Origen", "IdOrigen"];

    public static IEnumerable<(string Campo, string? Antes, string Despues)> Leer(Auditoria a, bool ocultarCostos = false)
    {
        var antes = Valores(a.ValoresAnteriores);
        var despues = Valores(a.ValoresNuevos);
        foreach (var campo in despues.Keys.Union(antes.Keys).Where(c => !Ocultos.Contains(c)))
        {
            if (ocultarCostos && campo.StartsWith("Costo", StringComparison.Ordinal))
            {
                continue;
            }

            yield return (campo, a.Accion == AccionAuditoria.Insertar ? null : antes.GetValueOrDefault(campo) ?? "—", despues.GetValueOrDefault(campo) ?? "—");
        }
    }

    private static Dictionary<string, string?> Valores(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            using var documento = JsonDocument.Parse(json);
            return documento.RootElement.ValueKind != JsonValueKind.Object
                ? new Dictionary<string, string?> { ["Valores"] = json }
                : documento.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.ValueKind switch
                {
                    JsonValueKind.Null => null,
                    JsonValueKind.String => p.Value.GetString(),
                    _ => p.Value.GetRawText()
                });
        }
        catch (JsonException)
        {
            return new Dictionary<string, string?> { ["Valores"] = json };
        }
    }
}
