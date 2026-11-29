using Microsoft.EntityFrameworkCore;
using SBI.Infraestructura.Datos;

namespace SBI.Infraestructura.Consultas;

public sealed record Opcion(int Id, string Nombre);

/// <summary>Opciones de los filtros: catálogos que tienen al menos un producto o lote (y los activos).</summary>
public sealed record OpcionesFiltro(
    IReadOnlyList<Opcion> Categorias,
    IReadOnlyList<Opcion> Proveedores,
    IReadOnlyList<Opcion> Laboratorios,
    IReadOnlyList<Opcion> Almacenes);

public sealed class OpcionesFiltroServicio(SbiDbContext db)
{
    public async Task<OpcionesFiltro> ObtenerAsync(CancellationToken ct = default)
    {
        var categorias = await db.Categorias.AsNoTracking().Where(c => c.Activo || c.Productos.Any())
            .OrderBy(c => c.Nombre).Select(c => new Opcion(c.Id, c.Nombre)).ToListAsync(ct);
        var proveedores = await db.Proveedores.AsNoTracking().Where(p => p.Activo)
            .OrderBy(p => p.RazonSocial).Select(p => new Opcion(p.Id, p.RazonSocial)).ToListAsync(ct);
        var laboratorios = await db.Laboratorios.AsNoTracking().Where(l => l.Activo || l.Productos.Any())
            .OrderBy(l => l.Nombre).Select(l => new Opcion(l.Id, l.Nombre)).ToListAsync(ct);
        // Almacenes con stock registrado o activos: la lista de latgroup tiene 61, muchos vacíos.
        var conStock = db.Stocks.Where(s => s.Cantidad != 0).Select(s => s.IdAlmacen);
        var almacenes = await db.Almacenes.AsNoTracking().Where(a => conStock.Contains(a.Id) || a.Origen != SBI.Dominio.Enumeraciones.OrigenDato.Latgroup)
            .OrderBy(a => a.Nombre).Select(a => new Opcion(a.Id, a.Nombre)).ToListAsync(ct);
        return new OpcionesFiltro(categorias, proveedores, laboratorios, almacenes);
    }
}
