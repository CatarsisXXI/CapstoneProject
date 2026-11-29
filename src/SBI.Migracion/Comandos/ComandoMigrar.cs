using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SBI.Dominio.Comun;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Cargas;
using SBI.Infraestructura.Datos;
using SBI.Infraestructura.Latgroup;

namespace SBI.Migracion.Comandos;

/// <summary>
/// migrar --modo completo [--desde AAAA-MM-DD] [--simular]: primera carga; movimientos desde la
/// fecha indicada (12 meses por defecto).
/// migrar --modo incremental [--simular]: misma carga idempotente; movimientos desde la última
/// carga completada.
/// </summary>
internal static class ComandoMigrar
{
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-PE");

    public static async Task<int> EjecutarAsync(IConfiguration configuracion, string[] opciones)
    {
        var modo = Opciones.Valor(opciones, "--modo")?.ToLowerInvariant();
        if (modo is not ("completo" or "incremental"))
        {
            throw new ErrorConfiguracionException("indica --modo completo o --modo incremental.");
        }

        var simular = Opciones.Tiene(opciones, "--simular");
        DateOnly? desde = null;
        if (Opciones.Valor(opciones, "--desde") is { } textoDesde)
        {
            desde = DateOnly.TryParseExact(textoDesde, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                ? d
                : throw new ErrorConfiguracionException($"la fecha --desde «{textoDesde}» no tiene el formato AAAA-MM-DD.");
        }

        var cadenaLatgroup = OpcionesLatgroup.CadenaConexion(configuracion);
        await using var proveedor = ServiciosConsola.Crear(configuracion);
        await using var alcance = proveedor.CreateAsyncScope();
        var db = alcance.ServiceProvider.GetRequiredService<SbiDbContext>();
        await ServiciosConsola.VerificarBaseAsync(db);

        var tipo = modo == "completo" ? TipoCarga.MigracionCompleta : TipoCarga.Sincronizacion;
        if (tipo == TipoCarga.Sincronizacion && desde is null)
        {
            desde = await ConfiguracionLatgroup.DesdeIncrementalAsync(db);
        }

        var parametros = OpcionesLatgroup.Parametros(configuracion, desde);
        var fuente = new FuenteLatgroup(cadenaLatgroup, Path.Combine(AppContext.BaseDirectory, "Consultas"), parametros, tipo);

        using var bitacora = new Bitacora("migrar");
        bitacora.Linea($"Migración {(simular ? "SIMULADA " : string.Empty)}en modo {modo} · compañía {parametros.Compania} · " +
                       $"tipos de ítem {parametros.TiposProducto} · movimientos desde {parametros.Desde.ToString("dd/MM/yyyy", Cultura)}");

        ResumenCarga resumen;
        try
        {
            var servicio = alcance.ServiceProvider.GetRequiredService<CargaServicio>();
            resumen = await servicio.EjecutarAsync(fuente, new OpcionesCarga(simular, UsuarioSistema: $"consola ({Environment.UserName})"));
        }
        catch (Exception ex) when (ex is ErrorFuenteException or CuentaNoSoloLecturaException)
        {
            bitacora.Error(ex.Message);
            return Programa.ErrorConfiguracion;
        }

        Escribir(bitacora, resumen);
        bitacora.Linea($"Bitácora: {bitacora.Ruta}");
        return resumen.Estado is EstadoCarga.Completada or EstadoCarga.Simulada ? Programa.Correcto : Programa.CargaFallida;
    }

    public static void Escribir(Bitacora b, ResumenCarga r)
    {
        b.Linea();
        b.Linea($"Carga {r.IdCarga} · {CodigoBd.Texto(r.Tipo)} · estado: {CodigoBd.Texto(r.Estado)}");
        b.Linea(r.Mensaje ?? string.Empty);
        b.Linea($"Filas leídas {r.FilasLeidas.ToString("N0", Cultura)} · rechazadas {r.FilasRechazadas.ToString("N0", Cultura)} " +
                $"({r.PorcentajeRechazo.ToString("N2", Cultura)} %) · advertencias {r.Advertencias.ToString("N0", Cultura)} · " +
                $"diferencias con el SBI {r.Diferencias.ToString("N0", Cultura)}" + (r.IdCorte is { } c ? $" · corte {c}" : string.Empty));
        b.Linea();
        b.Linea($"{"Entidad",-15}{"Leídas",10}{"Rechazadas",12}{"Insertadas",12}{"Actualizadas",14}");
        foreach (var e in r.Entidades)
        {
            b.Linea($"{e.Entidad,-15}{e.Leidas,10:N0}{e.Rechazadas,12:N0}{e.Insertadas,12:N0}{e.Actualizadas,14:N0}");
        }

        if (r.Motivos.Count > 0)
        {
            b.Linea();
            b.Linea("Rechazos y advertencias por motivo:");
            foreach (var m in r.Motivos)
            {
                b.Linea($"  {CodigoBd.Texto(m.Severidad),-12}{m.Entidad,-15}{m.Cantidad,7:N0}  {m.Motivo}");
            }
        }
    }
}

/// <summary>Lectura simple de opciones de línea de comandos.</summary>
internal static class Opciones
{
    public static string? Valor(string[] opciones, string nombre)
    {
        var i = Array.FindIndex(opciones, o => o.Equals(nombre, StringComparison.OrdinalIgnoreCase));
        return i >= 0 && i + 1 < opciones.Length ? opciones[i + 1] : null;
    }

    public static bool Tiene(string[] opciones, string nombre) =>
        opciones.Any(o => o.Equals(nombre, StringComparison.OrdinalIgnoreCase));
}
