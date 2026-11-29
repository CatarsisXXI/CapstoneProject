using Microsoft.EntityFrameworkCore;
using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Dominio.Reglas;
using SBI.Infraestructura.Administracion;
using SBI.Infraestructura.Consultas;
using SBI.Infraestructura.Datos;

namespace SBI.Infraestructura.Mantenimiento;

public enum TipoCatalogo
{
    Categorias,
    Laboratorios,
    Unidades,
    Proveedores,
    Almacenes
}

/// <summary>Elemento de cualquier catálogo; los campos que no aplican quedan vacíos.</summary>
public sealed record ElementoCatalogo(
    int Id,
    string Nombre,
    string? Codigo,
    string? Descripcion,
    string? Ruc,
    TipoAlmacen? TipoAlmacen,
    bool CuentaDisponible,
    bool Activo,
    OrigenDato Origen,
    int Usos);

public sealed record DatosCatalogo(
    string? Nombre,
    string? Codigo = null,
    string? Descripcion = null,
    string? Ruc = null,
    TipoAlmacen? TipoAlmacen = null,
    bool CuentaDisponible = true,
    bool Activo = true);

/// <summary>
/// Catálogos de clasificación (HU19): nombre o código único (CA1), RUC con dígito verificador (CA2) y
/// desactivación cuando el elemento está en uso (CA3, DD18). Un elemento inactivo deja de ofrecerse en
/// los formularios nuevos pero se conserva en los registros existentes.
/// </summary>
public sealed class CatalogoServicio(SbiDbContext db)
{
    public static string Titulo(TipoCatalogo t) => t switch
    {
        TipoCatalogo.Categorias => "Categorías",
        TipoCatalogo.Laboratorios => "Laboratorios",
        TipoCatalogo.Unidades => "Unidades de medida",
        TipoCatalogo.Proveedores => "Proveedores",
        _ => "Almacenes"
    };

    public static string Singular(TipoCatalogo t) => t switch
    {
        TipoCatalogo.Categorias => "categoría",
        TipoCatalogo.Laboratorios => "laboratorio",
        TipoCatalogo.Unidades => "unidad de medida",
        TipoCatalogo.Proveedores => "proveedor",
        _ => "almacén"
    };

    // ------------------------------------------------------------------ consultas

    public async Task<List<ElementoCatalogo>> ListarAsync(TipoCatalogo tipo, string? texto = null, bool incluirInactivos = true, CancellationToken ct = default)
    {
        var lista = await Consulta(tipo).ToListAsync(ct);
        if (!incluirInactivos)
        {
            lista = lista.Where(e => e.Activo).ToList();
        }

        if (!string.IsNullOrWhiteSpace(texto))
        {
            var t = texto.Trim();
            lista = lista.Where(e => Contiene(e.Nombre, t) || Contiene(e.Codigo, t) || Contiene(e.Ruc, t)).ToList();
        }

        return lista.OrderByDescending(e => e.Activo).ThenBy(e => e.Nombre, StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("es-PE"), true)).ToList();
    }

    public async Task<ElementoCatalogo?> ObtenerAsync(TipoCatalogo tipo, int id, CancellationToken ct = default) =>
        await Consulta(tipo, id).SingleOrDefaultAsync(ct);

    /// <summary>Opciones para los formularios: solo activos, más el valor actual del registro aunque esté inactivo (CA3).</summary>
    public async Task<List<Opcion>> OpcionesAsync(TipoCatalogo tipo, int? actual = null, CancellationToken ct = default)
    {
        var filas = tipo switch
        {
            TipoCatalogo.Categorias => db.Categorias.Where(c => c.Activo || c.Id == actual).Select(c => new { c.Id, c.Nombre, c.Activo }),
            TipoCatalogo.Laboratorios => db.Laboratorios.Where(l => l.Activo || l.Id == actual).Select(l => new { l.Id, l.Nombre, l.Activo }),
            TipoCatalogo.Unidades => db.UnidadesMedida.Where(u => u.Activo || u.Id == actual).Select(u => new { u.Id, Nombre = u.Codigo + " · " + u.Nombre, u.Activo }),
            TipoCatalogo.Proveedores => db.Proveedores.Where(p => p.Activo || p.Id == actual).Select(p => new { p.Id, Nombre = p.RazonSocial, p.Activo }),
            _ => db.Almacenes.Where(a => a.Activo || a.Id == actual).Select(a => new { a.Id, a.Nombre, a.Activo })
        };
        return (await filas.AsNoTracking().OrderBy(f => f.Nombre).ToListAsync(ct))
            .Select(f => new Opcion(f.Id, f.Activo ? f.Nombre : $"{f.Nombre} (inactivo)")).ToList();
    }

    /// <summary>Elementos con sus usos; el filtro por id va antes de la proyección para que EF lo traduzca.</summary>
    private IQueryable<ElementoCatalogo> Consulta(TipoCatalogo tipo, int? id = null) => tipo switch
    {
        TipoCatalogo.Categorias => db.Categorias.AsNoTracking().Where(c => id == null || c.Id == id).Select(c => new ElementoCatalogo(c.Id, c.Nombre, null, c.Descripcion, null, null, true, c.Activo, c.Origen,
            c.Productos.Count)),
        TipoCatalogo.Laboratorios => db.Laboratorios.AsNoTracking().Where(l => id == null || l.Id == id).Select(l => new ElementoCatalogo(l.Id, l.Nombre, null, null, null, null, true, l.Activo, l.Origen,
            l.Productos.Count)),
        TipoCatalogo.Unidades => db.UnidadesMedida.AsNoTracking().Where(u => id == null || u.Id == id).Select(u => new ElementoCatalogo(u.Id, u.Nombre, u.Codigo, null, null, null, true, u.Activo, u.Origen,
            u.Productos.Count)),
        TipoCatalogo.Proveedores => db.Proveedores.AsNoTracking().Where(p => id == null || p.Id == id).Select(p => new ElementoCatalogo(p.Id, p.RazonSocial, null, null, p.Ruc, null, true, p.Activo, p.Origen,
            db.Productos.Count(x => x.IdProveedor == p.Id) + db.Lotes.Count(x => x.IdProveedor == p.Id))),
        _ => db.Almacenes.AsNoTracking().Where(a => id == null || a.Id == id).Select(a => new ElementoCatalogo(a.Id, a.Nombre, a.Codigo, null, null, a.Tipo, a.CuentaDisponible, a.Activo, a.Origen,
            db.Stocks.Count(s => s.IdAlmacen == a.Id) + db.Movimientos.Count(m => m.IdAlmacen == a.Id) + db.Conteos.Count(c => c.IdAlmacen == a.Id)))
    };

    // ------------------------------------------------------------------ escritura

    public async Task<Resultado> CrearAsync(TipoCatalogo tipo, DatosCatalogo d, CancellationToken ct = default)
    {
        var validacion = await ValidarAsync(tipo, null, d, ct);
        if (!validacion.Exito)
        {
            return validacion;
        }

        EntidadControlada entidad = tipo switch
        {
            TipoCatalogo.Categorias => new Categoria { Nombre = d.Nombre!.Trim(), Descripcion = Vacio(d.Descripcion), Activo = d.Activo },
            TipoCatalogo.Laboratorios => new Laboratorio { Nombre = d.Nombre!.Trim(), Activo = d.Activo },
            TipoCatalogo.Unidades => new UnidadMedida { Codigo = d.Codigo!.Trim().ToUpperInvariant(), Nombre = d.Nombre!.Trim(), Activo = d.Activo },
            TipoCatalogo.Proveedores => new Proveedor { RazonSocial = d.Nombre!.Trim(), Ruc = Vacio(d.Ruc), Activo = d.Activo },
            _ => new Almacen
            {
                Codigo = d.Codigo!.Trim().ToUpperInvariant(), Nombre = d.Nombre!.Trim(), Tipo = d.TipoAlmacen ?? TipoAlmacen.Aprobados,
                CuentaDisponible = d.CuentaDisponible, Activo = d.Activo
            }
        };
        entidad.Origen = OrigenDato.Sbi;
        entidad.FechaCreacion = DateTime.Now;
        db.Add(entidad);
        await db.SaveChangesAsync(ct);
        return Resultado.Correcto($"Se registró {Singular(tipo)} «{d.Nombre!.Trim()}».", entidad.Id);
    }

    public async Task<Resultado> EditarAsync(TipoCatalogo tipo, int id, DatosCatalogo d, CancellationToken ct = default)
    {
        var entidad = await BuscarAsync(tipo, id, ct);
        if (entidad is null)
        {
            return Resultado.Error($"No existe {Singular(tipo)} indicado.");
        }

        var validacion = await ValidarAsync(tipo, id, d, ct);
        if (!validacion.Exito)
        {
            return validacion;
        }

        switch (entidad)
        {
            case Categoria c:
                c.Nombre = d.Nombre!.Trim();
                c.Descripcion = Vacio(d.Descripcion);
                c.Activo = d.Activo;
                break;
            case Laboratorio l:
                l.Nombre = d.Nombre!.Trim();
                l.Activo = d.Activo;
                break;
            case UnidadMedida u:
                u.Codigo = d.Codigo!.Trim().ToUpperInvariant();
                u.Nombre = d.Nombre!.Trim();
                u.Activo = d.Activo;
                break;
            case Proveedor p:
                p.RazonSocial = d.Nombre!.Trim();
                p.Ruc = Vacio(d.Ruc);
                p.Activo = d.Activo;
                break;
            case Almacen a:
                a.Codigo = d.Codigo!.Trim().ToUpperInvariant();
                a.Nombre = d.Nombre!.Trim();
                a.Tipo = d.TipoAlmacen ?? a.Tipo;
                a.CuentaDisponible = d.CuentaDisponible;
                a.Activo = d.Activo;
                break;
        }

        entidad.FechaModificacion = DateTime.Now;
        await db.SaveChangesAsync(ct);
        return Resultado.Correcto($"Se guardaron los cambios de {Singular(tipo)} «{d.Nombre!.Trim()}».", id);
    }

    /// <summary>Elimina si no está en uso; si lo está, lo desactiva y explica el motivo (HU19 CA3).</summary>
    public async Task<Resultado> EliminarAsync(TipoCatalogo tipo, int id, CancellationToken ct = default)
    {
        var elemento = await ObtenerAsync(tipo, id, ct);
        var entidad = await BuscarAsync(tipo, id, ct);
        if (elemento is null || entidad is null)
        {
            return Resultado.Error($"No existe {Singular(tipo)} indicado.");
        }

        if (elemento.Usos > 0)
        {
            if (!elemento.Activo)
            {
                return Resultado.Correcto($"{Mayuscula(Singular(tipo))} «{elemento.Nombre}» ya estaba inactivo.");
            }

            Desactivar(entidad);
            await db.SaveChangesAsync(ct);
            return Resultado.Correcto($"{Mayuscula(Singular(tipo))} «{elemento.Nombre}» está en uso en {elemento.Usos} registro(s): se desactivó en lugar de " +
                                      "eliminarse. Ya no se ofrecerá en los formularios nuevos y se conserva en los registros existentes.", id);
        }

        db.Remove(entidad);
        await db.SaveChangesAsync(ct);
        return Resultado.Correcto($"Se eliminó {Singular(tipo)} «{elemento.Nombre}».");
    }

    public async Task<Resultado> ReactivarAsync(TipoCatalogo tipo, int id, CancellationToken ct = default)
    {
        var entidad = await BuscarAsync(tipo, id, ct);
        if (entidad is null)
        {
            return Resultado.Error($"No existe {Singular(tipo)} indicado.");
        }

        switch (entidad)
        {
            case Categoria c: c.Activo = true; break;
            case Laboratorio l: l.Activo = true; break;
            case UnidadMedida u: u.Activo = true; break;
            case Proveedor p: p.Activo = true; break;
            case Almacen a: a.Activo = true; break;
        }

        entidad.FechaModificacion = DateTime.Now;
        await db.SaveChangesAsync(ct);
        return Resultado.Correcto($"{Mayuscula(Singular(tipo))} se reactivó.", id);
    }

    // ------------------------------------------------------------------ validación

    private async Task<Resultado> ValidarAsync(TipoCatalogo tipo, int? id, DatosCatalogo d, CancellationToken ct)
    {
        var r = new Resultado();
        var nombre = d.Nombre?.Trim();
        var maximo = tipo switch { TipoCatalogo.Categorias or TipoCatalogo.Almacenes => 100, TipoCatalogo.Laboratorios => 150, TipoCatalogo.Unidades => 50, _ => 200 };
        if (string.IsNullOrWhiteSpace(nombre))
        {
            r.Agregar("Nombre", tipo == TipoCatalogo.Proveedores ? "Escribe la razón social." : "Escribe el nombre.");
        }
        else if (nombre.Length > maximo)
        {
            r.Agregar("Nombre", $"El nombre no puede superar los {maximo} caracteres.");
        }

        if (tipo is TipoCatalogo.Unidades or TipoCatalogo.Almacenes)
        {
            var codigo = d.Codigo?.Trim();
            var largo = tipo == TipoCatalogo.Unidades ? 10 : 20;
            if (string.IsNullOrWhiteSpace(codigo))
            {
                r.Agregar("Codigo", "Escribe el código.");
            }
            else if (codigo.Length > largo)
            {
                r.Agregar("Codigo", $"El código no puede superar los {largo} caracteres.");
            }
            else if (await CodigoUsadoAsync(tipo, id, codigo, ct))
            {
                r.Agregar("Codigo", $"Ya existe {Singular(tipo)} con el código «{codigo.ToUpperInvariant()}».");
            }
        }

        if (tipo == TipoCatalogo.Categorias && d.Descripcion?.Trim().Length > 200)
        {
            r.Agregar("Descripcion", "La descripción no puede superar los 200 caracteres.");
        }

        if (tipo == TipoCatalogo.Proveedores && !string.IsNullOrWhiteSpace(d.Ruc))
        {
            var ruc = d.Ruc.Trim();
            if (!Ruc.TieneOnceDigitos(ruc))
            {
                r.Agregar("Ruc", "El RUC debe tener 11 dígitos.");
            }
            else if (!Ruc.EsValido(ruc))
            {
                r.Agregar("Ruc", "El RUC no es válido: revisa el prefijo (10, 15, 16, 17 o 20) y el dígito verificador.");
            }
            else if (await db.Proveedores.AnyAsync(p => p.Ruc == ruc && p.Id != id, ct))
            {
                r.Agregar("Ruc", $"Ya existe un proveedor con el RUC {ruc}.");
            }
        }

        if (!string.IsNullOrWhiteSpace(nombre) && tipo != TipoCatalogo.Proveedores && tipo != TipoCatalogo.Unidades && await NombreUsadoAsync(tipo, id, nombre, ct))
        {
            r.Agregar("Nombre", $"Ya existe {Singular(tipo)} con el nombre «{nombre}».");
        }

        return r;
    }

    private Task<bool> NombreUsadoAsync(TipoCatalogo tipo, int? id, string nombre, CancellationToken ct) => tipo switch
    {
        TipoCatalogo.Categorias => db.Categorias.AnyAsync(c => c.Nombre == nombre && c.Id != id, ct),
        TipoCatalogo.Laboratorios => db.Laboratorios.AnyAsync(l => l.Nombre == nombre && l.Id != id, ct),
        _ => db.Almacenes.AnyAsync(a => a.Nombre == nombre && a.Id != id, ct)
    };

    private Task<bool> CodigoUsadoAsync(TipoCatalogo tipo, int? id, string codigo, CancellationToken ct) => tipo == TipoCatalogo.Unidades
        ? db.UnidadesMedida.AnyAsync(u => u.Codigo == codigo && u.Id != id, ct)
        : db.Almacenes.AnyAsync(a => a.Codigo == codigo && a.Id != id, ct);

    private async Task<EntidadControlada?> BuscarAsync(TipoCatalogo tipo, int id, CancellationToken ct) => tipo switch
    {
        TipoCatalogo.Categorias => await db.Categorias.FindAsync([id], ct),
        TipoCatalogo.Laboratorios => await db.Laboratorios.FindAsync([id], ct),
        TipoCatalogo.Unidades => await db.UnidadesMedida.FindAsync([id], ct),
        TipoCatalogo.Proveedores => await db.Proveedores.FindAsync([id], ct),
        _ => await db.Almacenes.FindAsync([id], ct)
    };

    private static void Desactivar(EntidadControlada entidad)
    {
        switch (entidad)
        {
            case Categoria c: c.Activo = false; break;
            case Laboratorio l: l.Activo = false; break;
            case UnidadMedida u: u.Activo = false; break;
            case Proveedor p: p.Activo = false; break;
            case Almacen a: a.Activo = false; break;
        }

        entidad.FechaModificacion = DateTime.Now;
    }

    private static bool Contiene(string? texto, string buscado) =>
        texto is not null && System.Globalization.CultureInfo.GetCultureInfo("es-PE").CompareInfo
            .IndexOf(texto, buscado, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0;

    private static string? Vacio(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

    private static string Mayuscula(string texto) => char.ToUpperInvariant(texto[0]) + texto[1..];
}
