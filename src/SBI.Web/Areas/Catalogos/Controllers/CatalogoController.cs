using Microsoft.AspNetCore.Mvc;
using SBI.Dominio.Seguridad;
using SBI.Infraestructura.Administracion;
using SBI.Infraestructura.Mantenimiento;
using SBI.Web.Modelos;
using SBI.Web.Seguridad;

namespace SBI.Web.Areas.Catalogos.Controllers;

/// <summary>
/// Catálogos de clasificación (HU19). Un controlador por catálogo (/Catalogos/Proveedores, ...) con las
/// mismas acciones y vistas compartidas en Areas/Catalogos/Views/Shared.
/// </summary>
[Area("Catalogos")]
[RequierePermiso(Permisos.CatalogosVer)]
public abstract class CatalogoController(CatalogoServicio servicio, TipoCatalogo tipo) : Controller
{
    public async Task<IActionResult> Index(string? q, bool inactivos = true, CancellationToken ct = default) =>
        View("Index", new CatalogoListaModelo(tipo, await servicio.ListarAsync(tipo, q, inactivos, ct), q, inactivos));

    [RequierePermiso(Permisos.CatalogosCrear)]
    public IActionResult Crear() => View("Formulario", new CatalogoEdicionModelo(tipo, new CatalogoFormulario(), null));

    [HttpPost]
    [RequierePermiso(Permisos.CatalogosCrear)]
    public async Task<IActionResult> Crear(CatalogoFormulario formulario, CancellationToken ct)
    {
        var resultado = await servicio.CrearAsync(tipo, formulario.ADatos(), ct);
        if (resultado.Exito)
        {
            TempData["Exito"] = resultado.Mensaje;
            return RedirectToAction(nameof(Index));
        }

        Copiar(resultado);
        return View("Formulario", new CatalogoEdicionModelo(tipo, formulario, null));
    }

    [RequierePermiso(Permisos.CatalogosEditar)]
    public async Task<IActionResult> Editar(int id, CancellationToken ct)
    {
        var elemento = await servicio.ObtenerAsync(tipo, id, ct);
        return elemento is null ? NotFound() : View("Formulario", new CatalogoEdicionModelo(tipo, CatalogoFormulario.Desde(elemento), elemento));
    }

    [HttpPost]
    [RequierePermiso(Permisos.CatalogosEditar)]
    public async Task<IActionResult> Editar(int id, CatalogoFormulario formulario, CancellationToken ct)
    {
        var elemento = await servicio.ObtenerAsync(tipo, id, ct);
        if (elemento is null)
        {
            return NotFound();
        }

        var resultado = await servicio.EditarAsync(tipo, id, formulario.ADatos(), ct);
        if (resultado.Exito)
        {
            TempData["Exito"] = resultado.Mensaje;
            return RedirectToAction(nameof(Index));
        }

        Copiar(resultado);
        formulario.Id = id;
        return View("Formulario", new CatalogoEdicionModelo(tipo, formulario, elemento));
    }

    [HttpPost]
    [RequierePermiso(Permisos.CatalogosEliminar)]
    public async Task<IActionResult> Eliminar(int id, CancellationToken ct) => Volver(await servicio.EliminarAsync(tipo, id, ct));

    [HttpPost]
    [RequierePermiso(Permisos.CatalogosEditar)]
    public async Task<IActionResult> Reactivar(int id, CancellationToken ct) => Volver(await servicio.ReactivarAsync(tipo, id, ct));

    private RedirectToActionResult Volver(Resultado resultado)
    {
        TempData[resultado.Exito ? "Exito" : "Error"] = resultado.Resumen;
        return RedirectToAction(nameof(Index));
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

public sealed class CategoriasController(CatalogoServicio servicio) : CatalogoController(servicio, TipoCatalogo.Categorias);

public sealed class LaboratoriosController(CatalogoServicio servicio) : CatalogoController(servicio, TipoCatalogo.Laboratorios);

public sealed class UnidadesController(CatalogoServicio servicio) : CatalogoController(servicio, TipoCatalogo.Unidades);

public sealed class ProveedoresController(CatalogoServicio servicio) : CatalogoController(servicio, TipoCatalogo.Proveedores);

public sealed class AlmacenesController(CatalogoServicio servicio) : CatalogoController(servicio, TipoCatalogo.Almacenes);
