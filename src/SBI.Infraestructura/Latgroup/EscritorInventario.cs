using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace SBI.Infraestructura.Latgroup;

/// <summary>Escribe el inventario del esquema en Markdown y JSON. Solo estructura y cantidades.</summary>
public static class EscritorInventario
{
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-PE");

    private static readonly JsonSerializerOptions OpcionesJson = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static string AJson(InventarioEsquema inventario) => JsonSerializer.Serialize(inventario, OpcionesJson);

    public static string AMarkdown(InventarioEsquema inv)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Inventario del esquema `latgroup`");
        sb.AppendLine();
        sb.AppendLine("> Generado por `dotnet run --project src/SBI.Migracion -- analizar`. Contiene solo estructura");
        sb.AppendLine("> (INFORMATION_SCHEMA) y cantidades de filas; ningún dato de negocio ni personal.");
        sb.AppendLine();
        sb.AppendLine($"- Fecha del análisis: {inv.FechaAnalisis.ToString("dd/MM/yyyy HH:mm", Cultura)}");
        sb.AppendLine($"- Versión de MySQL: {inv.VersionMySql}");
        sb.AppendLine($"- Base: `{inv.Base}` · juego de caracteres `{inv.JuegoCaracteres}` · collation `{inv.Collation}`");
        sb.AppendLine($"- Cuenta usada: `{inv.Cuenta}`");
        sb.AppendLine("- Privilegios (`SHOW GRANTS FOR CURRENT_USER()`):");
        foreach (var grant in inv.Grants)
        {
            sb.AppendLine($"  - `{grant}`");
        }

        sb.AppendLine($"- Tablas: {inv.Tablas.Count(t => t.Tipo == "BASE TABLE")} · vistas: {inv.Vistas.Count} · " +
                      $"procedimientos y funciones: {inv.Rutinas.Count} · disparadores: {inv.Disparadores.Count}");
        sb.AppendLine();

        sb.AppendLine("## 1. Resumen por clasificación");
        sb.AppendLine();
        sb.AppendLine("| Clasificación | Tablas | Filas (estimadas) |");
        sb.AppendLine("|---|---:|---:|");
        foreach (var grupo in inv.Tablas.GroupBy(t => t.Clasificacion).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            sb.AppendLine($"| {grupo.Key} | {grupo.Count()} | {Numero(grupo.Sum(t => t.FilasEstimadas))} |");
        }

        sb.AppendLine();
        sb.AppendLine("## 2. Tablas candidatas para el inventario");
        sb.AppendLine();
        sb.AppendLine("Cantidad exacta con `COUNT(*)`.");
        sb.AppendLine();
        sb.AppendLine("| Tabla | Clasificación | Filas exactas | Columnas | Clave primaria |");
        sb.AppendLine("|---|---|---:|---:|---|");
        var candidatas = inv.Tablas.Where(t => t.Candidata).OrderBy(t => t.Clasificacion).ThenBy(t => t.Nombre).ToList();
        foreach (var t in candidatas)
        {
            sb.AppendLine($"| `{t.Nombre}` | {t.Clasificacion} | {Numero(t.FilasExactas ?? t.FilasEstimadas)} | {t.Columnas.Count} | {string.Join(", ", t.ClavePrimaria)} |");
        }

        sb.AppendLine();
        sb.AppendLine("## 3. Estructura de las tablas candidatas");
        foreach (var t in candidatas)
        {
            EscribirTabla(sb, t);
        }

        sb.AppendLine();
        sb.AppendLine("## 4. Tablas sensibles (solo estructura y cantidad de filas)");
        sb.AppendLine();
        sb.AppendLine("Clientes, personas, usuarios, médicos, pacientes, vendedores y otros datos personales. No se migran");
        sb.AppendLine("y de ellas no se copia ningún valor. `personas` solo se lee para obtener RUC y razón social de los");
        sb.AppendLine("proveedores que son personas jurídicas (ver `04_proveedor.sql`).");
        sb.AppendLine();
        sb.AppendLine("| Tabla | Filas exactas | Columnas |");
        sb.AppendLine("|---|---:|---|");
        foreach (var t in inv.Tablas.Where(t => t.Clasificacion == ClasificadorTablas.Nombre(ClaseTabla.Sensible)).OrderBy(t => t.Nombre))
        {
            sb.AppendLine($"| `{t.Nombre}` | {Numero(t.FilasExactas ?? t.FilasEstimadas)} | {string.Join(", ", t.Columnas.Select(c => c.Nombre))} |");
        }

        sb.AppendLine();
        sb.AppendLine("## 5. Otras tablas (ventas, finanzas y módulos no relacionados con el inventario)");
        sb.AppendLine();
        sb.AppendLine("| Tabla | Clasificación | Filas (estimadas) | Columnas |");
        sb.AppendLine("|---|---|---:|---:|");
        foreach (var t in inv.Tablas.Where(t => !t.Candidata && t.Clasificacion != ClasificadorTablas.Nombre(ClaseTabla.Sensible))
                     .OrderBy(t => t.Clasificacion).ThenBy(t => t.Nombre))
        {
            sb.AppendLine($"| `{t.Nombre}` | {t.Clasificacion} | {Numero(t.FilasEstimadas)} | {t.Columnas.Count} |");
        }

        sb.AppendLine();
        sb.AppendLine("## 6. Vistas, procedimientos y disparadores");
        sb.AppendLine();
        sb.AppendLine("Solo se listan los nombres; nunca se ejecutan.");
        sb.AppendLine();
        sb.AppendLine($"- Vistas: {(inv.Vistas.Count == 0 ? "ninguna" : string.Join(", ", inv.Vistas.Select(v => $"`{v}`")))}");
        sb.AppendLine($"- Procedimientos y funciones: {(inv.Rutinas.Count == 0 ? "ninguno" : string.Join(", ", inv.Rutinas.Select(r => $"`{r.Nombre}` ({r.Tipo})")))}");
        sb.AppendLine($"- Disparadores: {(inv.Disparadores.Count == 0 ? "ninguno" : string.Join(", ", inv.Disparadores.Select(d => $"`{d.Nombre}` ({d.Momento} {d.Evento} en `{d.Tabla}`)")))}");

        return sb.ToString();
    }

    private static void EscribirTabla(StringBuilder sb, TablaEsquema t)
    {
        sb.AppendLine();
        sb.AppendLine($"### `{t.Nombre}` · {t.Clasificacion}");
        sb.AppendLine();
        sb.AppendLine($"Motor {t.Motor ?? "—"} · filas exactas {Numero(t.FilasExactas ?? t.FilasEstimadas)} · collation {t.Collation ?? "—"}" +
                      (t.Comentario is null ? string.Empty : $" · {t.Comentario}"));
        sb.AppendLine();
        sb.AppendLine("| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |");
        sb.AppendLine("|---:|---|---|:-:|:-:|---|---|---|");
        foreach (var c in t.Columnas)
        {
            sb.AppendLine($"| {c.Posicion} | `{c.Nombre}` | {c.Tipo} | {(c.Nulo ? "Sí" : "No")} | {c.Clave} | {Escapar(c.ValorPorDefecto)} | {Escapar(c.Extra)} | {Escapar(c.Comentario)} |");
        }

        if (t.ClavesForaneas.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("Claves foráneas: " + string.Join("; ", t.ClavesForaneas.Select(f => $"`{f.Columna}` → `{f.TablaReferenciada}.{f.ColumnaReferenciada}`")));
        }

        var indices = t.Indices.Where(i => i.Nombre != "PRIMARY").ToList();
        if (indices.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("Índices: " + string.Join("; ", indices.Select(i => $"`{i.Nombre}`{(i.Unico ? " (único)" : string.Empty)} ({string.Join(", ", i.Columnas)})")));
        }
    }

    private static string Numero(long valor) => valor.ToString("N0", Cultura);

    private static string Escapar(string? texto) => texto is null ? string.Empty : texto.Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ");
}
