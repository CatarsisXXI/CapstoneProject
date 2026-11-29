using Microsoft.AspNetCore.Mvc;
using SBI.Dominio.Parametros;
using SBI.Dominio.Seguridad;
using SBI.Infraestructura.Administracion;
using SBI.Infraestructura.Consultas;
using SBI.Infraestructura.Mantenimiento;
using SBI.Web.Modelos;
using SBI.Web.Seguridad;

namespace SBI.Web.Controllers;

/// <summary>Mantenimiento › Productos (HU17): listado, registro, edición, detalle, eliminación y reactivación.</summary>
[RequierePermiso(Permisos.ProductosVer)]
public sealed class ProductosController(
    ProductoServicio servicio,
    CatalogoServicio catalogos,
    ParametroServicio parametros,
    PermisosUsuario permisos) : Controller
{
    public async Task<IActionResult> Index(string? q, int? categoria, int? laboratorio, string? estado = "activos", int pagina = 1, CancellationToken ct = default)
    {
        var filtro = new FiltroProductos(q, categoria, laboratorio, estado is "inactivos" or "todos" ? estado : "activos");
        var tamano = await parametros.EnteroAsync(ParametrosSistema.TamanoPagina, 25, ct);
        var resultado = await servicio.ListarAsync(filtro, pagina, tamano, ct);
        return View(new ProductosModelo(filtro, resultado, await catalogos.OpcionesAsync(TipoCatalogo.Categorias, categoria, ct),
            await catalogos.OpcionesAsync(TipoCatalogo.Laboratorios, laboratorio, ct)));
    }

    public async Task<IActionResult> Detalle(int id, CancellationToken ct)
    {
        var producto = await servicio.ObtenerAsync(id, ct);
        if (producto is null)
        {
            return NotFound();
        }

        var verLotes = await permisos.TieneAsync(Permisos.LotesVer);
        var verAuditoria = await permisos.TieneAsync(Permisos.AuditoriaVer);
        return View(new ProductoDetalleModelo(producto,
            verLotes ? await servicio.LotesAsync(id, ct) : [],
            verLotes ? await servicio.MovimientosAsync(id, null, 50, ct) : [],
            verAuditoria ? await servicio.AuditoriaAsync("producto", id, ct) : [],
            await permisos.TieneAsync(Permisos.StockVerCostos), verLotes, verAuditoria));
    }

    [RequierePermiso(Permisos.ProductosCrear)]
    public async Task<IActionResult> Crear(CancellationToken ct) =>
        View("Formulario", new ProductoEdicionModelo(new ProductoFormulario { StockMinimo = 0 }, null, await OpcionesAsync(null, ct)));

    [HttpPost]
    [RequierePermiso(Permisos.ProductosCrear)]
    public async Task<IActionResult> Crear(ProductoFormulario formulario, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return View("Formulario", new ProductoEdicionModelo(formulario, null, await OpcionesAsync(null, ct)));
        }

        var resultado = await servicio.CrearAsync(formulario.ADatos(), ct);
        if (resultado.Exito)
        {
            TempData["Exito"] = resultado.Mensaje;
            return RedirectToAction(nameof(Detalle), new { id = resultado.Id });
        }

        Copiar(resultado);
        return View("Formulario", new ProductoEdicionModelo(formulario, null, await OpcionesAsync(null, ct)));
    }

    [RequierePermiso(Permisos.ProductosEditar)]
    public async Task<IActionResult> Editar(int id, CancellationToken ct)
    {
        var producto = await servicio.ObtenerAsync(id, ct);
        return producto is null
            ? NotFound()
            : View("Formulario", new ProductoEdicionModelo(ProductoFormulario.Desde(producto), producto, await OpcionesAsync(producto, ct)));
    }

    [HttpPost]
    [RequierePermiso(Permisos.ProductosEditar)]
    public async Task<IActionResult> Editar(int id, ProductoFormulario formulario, CancellationToken ct)
    {
        var producto = await servicio.ObtenerAsync(id, ct);
        if (producto is null)
        {
            return NotFound();
        }

        formulario.Id = id;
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

        return View("Formulario", new ProductoEdicionModelo(formulario, producto, await OpcionesAsync(producto, ct)));
    }

    [HttpPost]
    [RequierePermiso(Permisos.ProductosEliminar)]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct)
    {
        var resultado = await servicio.EliminarAsync(id, ct);
        TempData[resultado.Exito ? "Exito" : "Error"] = resultado.Resumen;
        return resultado.Id is { } existente ? RedirectToAction(nameof(Detalle), new { id = existente }) : RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [RequierePermiso(Permisos.ProductosEditar)]
    public async Task<IActionResult> Reactivar(int id, CancellationToken ct)
    {
        var resultado = await servicio.ReactivarAsync(id, ct);
        TempData[resultado.Exito ? "Exito" : "Error"] = resultado.Resumen;
        return RedirectToAction(nameof(Detalle), new { id });
    }

    private async Task<OpcionesProducto> OpcionesAsync(SBI.Dominio.Entidades.Producto? actual, CancellationToken ct) => new(
        await catalogos.OpcionesAsync(TipoCatalogo.Categorias, actual?.IdCategoria, ct),
        await catalogos.OpcionesAsync(TipoCatalogo.Laboratorios, actual?.IdLaboratorio, ct),
        await catalogos.OpcionesAsync(TipoCatalogo.Unidades, actual?.IdUnidadMedida, ct),
        await catalogos.OpcionesAsync(TipoCatalogo.Proveedores, actual?.IdProveedor, ct));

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
