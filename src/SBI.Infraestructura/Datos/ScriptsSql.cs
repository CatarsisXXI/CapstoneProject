using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore.Migrations;

namespace SBI.Infraestructura.Datos;

/// <summary>
/// Scripts de database/sql incrustados como recursos (vistas, funciones, procedimientos y
/// disparadores). Las migraciones los ejecutan lote por lote, separados por «GO».
/// </summary>
public static partial class ScriptsSql
{
    private const string Prefijo = "SBI.Sql.";

    /// <summary>Objetos programables creados por los scripts, en el orden en que se eliminan.</summary>
    public static readonly IReadOnlyList<(string Tipo, string Nombre)> Objetos =
    [
        ("TRIGGER", "inv.tr_conteo_detalle_inmutable"),
        ("TRIGGER", "inv.tr_conteo_inmutable"),
        ("VIEW", "dw.vw_exactitud_conteo"),
        ("VIEW", "dw.vw_historico_stock"),
        ("VIEW", "dw.vw_stock_vigente"),
        ("PROCEDURE", "dw.usp_registrar_conteo"),
        ("PROCEDURE", "dw.usp_generar_corte"),
        ("PROCEDURE", "dw.usp_actualizar_dimensiones"),
        ("FUNCTION", "dw.fn_calendario"),
        ("PROCEDURE", "etl.usp_aplicar_carga"),
        ("PROCEDURE", "etl.usp_distribuir_archivo"),
        ("PROCEDURE", "etl.usp_validar_carga"),
        ("FUNCTION", "etl.fn_limpiar"),
        ("FUNCTION", "etl.fn_ruc_valido"),
        ("FUNCTION", "etl.fn_a_fecha"),
        ("FUNCTION", "etl.fn_a_decimal"),
        ("VIEW", "inv.vw_stock_producto"),
        ("FUNCTION", "inv.fn_stock_producto"),
        ("VIEW", "inv.vw_stock_lote")
    ];

    public static string Leer(string archivo)
    {
        var ensamblado = typeof(ScriptsSql).Assembly;
        using var flujo = ensamblado.GetManifestResourceStream(Prefijo + archivo)
            ?? throw new InvalidOperationException($"No se encontró el script incrustado {archivo}.");
        using var lector = new StreamReader(flujo);
        return lector.ReadToEnd();
    }

    /// <summary>Lotes del script, separados por líneas que solo contienen «GO».</summary>
    public static IReadOnlyList<string> Lotes(string archivo) =>
        SeparadorGo().Split(Leer(archivo))
            .Select(l => l.Trim())
            .Where(l => l.Length > 0 && !SoloComentarios(l))
            .ToList();

    /// <summary>
    /// Ejecuta los scripts indicados dentro de una migración. Cada lote va en EXEC(N'…') porque el
    /// script idempotente para SSMS lo coloca dentro de un bloque IF, donde CREATE VIEW, FUNCTION,
    /// PROCEDURE o TRIGGER no pueden ir directamente.
    /// </summary>
    public static void Aplicar(MigrationBuilder migrationBuilder, params string[] archivos)
    {
        foreach (var archivo in archivos)
        {
            foreach (var lote in Lotes(archivo))
            {
                migrationBuilder.Sql(EnExec(lote));
            }
        }
    }

    public static string EnExec(string lote) => $"EXEC(N'{lote.Replace("'", "''")}');";

    /// <summary>Elimina los objetos programables (para el Down de la migración inicial).</summary>
    public static void Eliminar(MigrationBuilder migrationBuilder)
    {
        foreach (var (tipo, nombre) in Objetos)
        {
            migrationBuilder.Sql($"DROP {tipo} IF EXISTS {nombre};");
        }
    }

    public static IReadOnlyList<string> Archivos() =>
        typeof(ScriptsSql).Assembly.GetManifestResourceNames()
            .Where(n => n.StartsWith(Prefijo, StringComparison.Ordinal))
            .Select(n => n[Prefijo.Length..])
            .Order(StringComparer.Ordinal)
            .ToList();

    private static bool SoloComentarios(string lote) =>
        lote.Split('\n').All(l => l.TrimStart().StartsWith("--", StringComparison.Ordinal) || l.Trim().Length == 0);

    [GeneratedRegex(@"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex SeparadorGo();
}
