using Microsoft.AspNetCore.Mvc;
using SBI.Dominio.Seguridad;
using SBI.Infraestructura.Cargas;
using SBI.Infraestructura.Consultas;
using SBI.Infraestructura.Datos;
using SBI.Infraestructura.Latgroup;
using SBI.Web.Modelos;
using SBI.Web.Seguridad;

namespace SBI.Web.Controllers;

/// <summary>
/// Cargas de datos (HU13): «Sincronizar con latgroup» (modo incremental de HU21) e «Importar archivo»
/// (.xlsx o .csv con la plantilla del Sprint 1). Ambos usan el mismo proceso (CargaServicio).
/// </summary>
[RequierePermiso(Permisos.CargasVer)]
public sealed class CargasController(
    CargaServicio cargaServicio,
    CargaConsultaServicio cargas,
    SbiDbContext db,
    IConfiguration configuracion,
    PermisosUsuario permisos,
    ILogger<CargasController> log) : Controller
{
    public const string ClaveResultado = "IdCargaResultado";
    private const string TipoXlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private int TamanoMaximoMb => configuracion.GetValue("Cargas:TamanoMaximoMb", 10);

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var recientes = await cargas.HistorialAsync(new FiltroCargas(), 1, 5, ct);
        DetalleCargaModelo? resultado = null;
        if (TempData[ClaveResultado] is int id)
        {
            resultado = await ReportesController.DetalleCargaAsync(cargas, cargaServicio, id, ct);
        }

        return View(new CargasModelo(recientes.Filas, resultado, await permisos.TieneAsync(Permisos.CargasEjecutar),
            await permisos.TieneAsync(Permisos.VerReporte("R06")), TamanoMaximoMb));
    }

    [HttpPost]
    [RequierePermiso(Permisos.CargasEjecutar)]
    public async Task<IActionResult> Sincronizar(bool simular, CancellationToken ct)
    {
        try
        {
            var fuente = await ConfiguracionLatgroup.FuenteIncrementalAsync(configuracion, db, Path.Combine(AppContext.BaseDirectory, "Consultas"), ct);
            var resumen = await cargaServicio.EjecutarAsync(fuente, new OpcionesCarga(simular, User.Id()), ct);
            return Resultado(resumen);
        }
        catch (Exception ex) when (ex is ErrorFuenteException or CuentaNoSoloLecturaException or ConfiguracionFaltanteException)
        {
            log.LogWarning(ex, "No se pudo sincronizar con latgroup");
            TempData["Error"] = $"No se pudo sincronizar con latgroup: {ex.Message} Los datos anteriores no se modificaron.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [RequierePermiso(Permisos.CargasEjecutar)]
    [RequestSizeLimit(12 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 12 * 1024 * 1024)]
    public async Task<IActionResult> Importar(IFormFile? archivo, CancellationToken ct)
    {
        if (ValidarArchivo(archivo) is { } error)
        {
            TempData["Error"] = error + " Los datos anteriores no se modificaron.";
            return RedirectToAction(nameof(Index));
        }

        byte[] contenido;
        using (var memoria = new MemoryStream())
        {
            await archivo!.CopyToAsync(memoria, ct);
            contenido = memoria.ToArray();
        }

        if (ValidarContenido(archivo.FileName, contenido) is { } errorContenido)
        {
            TempData["Error"] = errorContenido + " Los datos anteriores no se modificaron.";
            return RedirectToAction(nameof(Index));
        }

        var resumen = await cargaServicio.EjecutarAsync(new FuenteArchivo(contenido, archivo.FileName), new OpcionesCarga(false, User.Id()), ct);
        return Resultado(resumen);
    }

    [HttpGet]
    public IActionResult Plantilla()
    {
        var ruta = Path.Combine(AppContext.BaseDirectory, "Plantillas", "plantilla_carga_inventario.xlsx");
        return PhysicalFile(ruta, TipoXlsx, "plantilla_carga_inventario.xlsx");
    }

    private IActionResult Resultado(ResumenCarga resumen)
    {
        TempData[ClaveResultado] = resumen.IdCarga;
        if (resumen.Estado is Dominio.Enumeraciones.EstadoCarga.Fallida)
        {
            TempData["Error"] = $"{resumen.Mensaje} Los datos anteriores no se modificaron.";
        }
        else
        {
            TempData["Exito"] = resumen.Mensaje;
        }

        return RedirectToAction(nameof(Index));
    }

    private string? ValidarArchivo(IFormFile? archivo)
    {
        if (archivo is null || archivo.Length == 0)
        {
            return "Selecciona un archivo .xlsx o .csv.";
        }

        var extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();
        if (extension is not (".xlsx" or ".csv"))
        {
            return "Formato no admitido. Usa un archivo .xlsx o .csv.";
        }

        return archivo.Length > TamanoMaximoMb * 1024L * 1024L ? $"El archivo supera los {TamanoMaximoMb} MB permitidos." : null;
    }

    /// <summary>El contenido debe corresponder a la extensión: .xlsx es un ZIP («PK») y .csv es texto sin bytes nulos.</summary>
    public static string? ValidarContenido(string nombre, byte[] contenido)
    {
        var extension = Path.GetExtension(nombre).ToLowerInvariant();
        if (extension == ".xlsx" && (contenido.Length < 4 || contenido[0] != 0x50 || contenido[1] != 0x4B || contenido[2] != 0x03 || contenido[3] != 0x04))
        {
            return "El archivo no es un Excel .xlsx válido.";
        }

        if (extension == ".csv" && contenido.AsSpan(0, Math.Min(contenido.Length, 8192)).IndexOf((byte)0) >= 0)
        {
            return "El archivo .csv no es un archivo de texto.";
        }

        return null;
    }
}
