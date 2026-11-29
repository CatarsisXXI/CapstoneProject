using Microsoft.AspNetCore.Mvc;
using SBI.Dominio.Enumeraciones;
using SBI.Dominio.Seguridad;
using SBI.Infraestructura.Administracion;
using SBI.Infraestructura.Mantenimiento;
using SBI.Web.Modelos;
using SBI.Web.Seguridad;

namespace SBI.Web.Controllers;

/// <summary>Mantenimiento › Lotes y stock (HU18): registro con stock inicial, edición, ajuste, anulación y eliminación.</summary>
[RequierePermiso(Permisos.LotesVer)]
public sealed class LotesController(
    LoteServicio servicio,
    ProductoServicio productos,
    CatalogoServicio catalogos,
    PermisosUsuario permisos) : Controller
{
    public async Task<IActionResult> Detalle(int id, CancellationToken ct)
    {
        var lote = await servicio.ObtenerAsync(id, ct);
        if (lote is null)
        {
            return NotFound();
        }

        var verAuditoria = await permisos.TieneAsync(Permisos.AuditoriaVer);
        return View(new LoteDetalleModelo(lote, await productos.MovimientosAsync(null, id, 200, ct), await servicio.AlmacenesAsync(ct),
            verAuditoria ? await productos.AuditoriaAsync("lote", id, ct) : [], await permisos.TieneAsync(Permisos.StockVerCostos), verAuditoria));
    }

    [RequierePermiso(Permisos.LotesCrear)]
    public async Task<IActionResult> Crear(int producto, CancellationToken ct)
    {
        var p = await productos.ObtenerAsync(producto, ct);
        return p is null ? NotFound() : View("Formulario", await ModeloAsync(new LoteFormulario { CostoUnitario = 0 }, p, null, ct));
    }

    [HttpPost]
    [RequierePermiso(Permisos.LotesCrear)]
    public async Task<IActionResult> Crear(int producto, LoteFormulario formulario, CancellationToken ct)
    {
        var p = await productos.ObtenerAsync(producto, ct);
        if (p is null)
        {
            return NotFound();
        }

        if (!await permisos.TieneAsync(Permisos.StockVerCostos))
        {
            formulario.CostoUnitario = 0;
        }

        if (ModelState.IsValid)
        {
            var resultado = await servicio.CrearAsync(producto, formulario.ADatos(), ct);
            if (resultado.Exito)
            {
                TempData["Exito"] = resultado.Mensaje;
                return RedirectToAction(nameof(Detalle), new { id = resultado.Id });
            }

            Copiar(resultado);
        }

        return View("Formulario", await ModeloAsync(formulario, p, null, ct));
    }

    [RequierePermiso(Permisos.LotesEditar)]
    public async Task<IActionResult> Editar(int id, CancellationToken ct)
    {
        var lote = await servicio.ObtenerAsync(id, ct);
        return lote is null ? NotFound() : View("Formulario", await ModeloAsync(LoteFormulario.Desde(lote), lote.Producto!, lote, ct));
    }

    [HttpPost]
    [RequierePermiso(Permisos.LotesEditar)]
    public async Task<IActionResult> Editar(int id, LoteFormulario formulario, CancellationToken ct)
    {
        var lote = await servicio.ObtenerAsync(id, ct);
        if (lote is null)
        {
            return NotFound();
        }

        formulario.Id = id;
        formulario.StockInicial = [];
        if (!await permisos.TieneAsync(Permisos.StockVerCostos))
        {
            formulario.CostoUnitario = lote.CostoUnitario;
        }

        if (ModelState.IsValid)
        {
            var resultado = await servicio.EditarAsync(id, formulario.ADatos(), ct);
            if (resultado.Exito)
            {
                TempData["Exito"] = resultado.Mensaje;
                return RedirectToAction(nameof(Detalle), new { id });
            }

            Copiar(resultado);
        }

        return View("Formulario", await ModeloAsync(formulario, lote.Producto!, lote, ct));
    }

    /// <summary>HU18 CA4: un lote de latgroup no se ajusta; se explica por qué en lugar de mostrar el formulario.</summary>
    [RequierePermiso(Permisos.LotesAjustarStock)]
    public async Task<IActionResult> Ajustar(int id, int? almacen, CancellationToken ct)
    {
        var lote = await servicio.ObtenerAsync(id, ct);
        if (lote is null)
        {
            return NotFound();
        }

        if (lote.Origen == OrigenDato.Latgroup || lote.Estado == EstadoLote.Anulado)
        {
            TempData["Info"] = lote.Origen == OrigenDato.Latgroup ? LoteServicio.MensajeLatgroup : "El lote está anulado: su stock ya no se puede ajustar.";
            return RedirectToAction(nameof(Detalle), new { id });
        }

        var stock = lote.Stocks.SingleOrDefault(s => s.IdAlmacen == almacen);
        var formulario = new AjusteFormulario { IdAlmacen = almacen, CantidadNueva = stock?.Cantidad, Version = stock?.Version };
        return View(await AjusteAsync(lote, formulario, ct));
    }

    [HttpPost]
    [RequierePermiso(Permisos.LotesAjustarStock)]
    public async Task<IActionResult> Ajustar(int id, AjusteFormulario formulario, CancellationToken ct)
    {
        var lote = await servicio.ObtenerAsync(id, ct);
        if (lote is null)
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var resultado = await servicio.AjustarStockAsync(id, formulario.ADatos(), ct);
            if (resultado.Exito)
            {
                TempData["Exito"] = resultado.Mensaje;
                return RedirectToAction(nameof(Detalle), new { id });
            }

            if (lote.Origen == OrigenDato.Latgroup)
            {
                TempData["Info"] = resultado.Resumen;
                return RedirectToAction(nameof(Detalle), new { id });
            }

            Copiar(resultado);
        }

        return View(await AjusteAsync(lote, formulario, ct));
    }

    [HttpPost]
    [RequierePermiso(Permisos.LotesAnular)]
    public async Task<IActionResult> Anular(int id, string? motivo, CancellationToken ct)
    {
        var resultado = await servicio.AnularAsync(id, motivo, ct);
        TempData[resultado.Exito ? "Exito" : "Error"] = resultado.Resumen;
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HttpPost]
    [RequierePermiso(Permisos.LotesAnular)]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var lote = await servicio.ObtenerAsync(id, ct);
        if (lote is null)
        {
            return NotFound();
        }

        var resultado = await servicio.EliminarAsync(id, ct);
        TempData[resultado.Exito ? "Exito" : "Error"] = resultado.Resumen;
        return resultado.Id is null && resultado.Exito
            ? RedirectToAction(nameof(ProductosController.Detalle), "Productos", new { id = lote.IdProducto })
            : RedirectToAction(nameof(Detalle), new { id });
    }

    private async Task<LoteEdicionModelo> ModeloAsync(LoteFormulario formulario, SBI.Dominio.Entidades.Producto producto, SBI.Dominio.Entidades.Lote? actual,
        CancellationToken ct) =>
        new(formulario, producto, actual, await catalogos.OpcionesAsync(TipoCatalogo.Proveedores, actual?.IdProveedor, ct),
            actual is null ? await servicio.AlmacenesAsync(ct) : [], await permisos.TieneAsync(Permisos.StockVerCostos));

    private async Task<AjusteModelo> AjusteAsync(SBI.Dominio.Entidades.Lote lote, AjusteFormulario formulario, CancellationToken ct)
    {
        var almacenes = await servicio.AlmacenesAsync(ct);
        var stock = lote.Stocks.SingleOrDefault(s => s.IdAlmacen == formulario.IdAlmacen);
        var almacen = stock?.Almacen ?? almacenes.SingleOrDefault(a => a.Id == formulario.IdAlmacen);
        return new AjusteModelo(lote, almacen, stock?.Cantidad ?? 0, formulario, almacenes);
    }

    private void Copiar(Resultado resultado)
    {
        foreach (var (campo, mensajes) in resultado.Errores)
        {
            foreach (var mensaje in mensajes)
            {
                ModelState.AddModelError(campo, mensaje);
            }
        }
    }
}
