using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Datos;

namespace SBI.Pruebas.Infraestructura;

/// <summary>Creación de datos de prueba con nombres únicos (cada prueba trabaja dentro de una transacción).</summary>
internal sealed class DatosPrueba(SbiDbContext db)
{
    private static string Unico(string prefijo) => $"{prefijo}-{Guid.NewGuid():N}"[..20];

    public async Task<(Categoria Categoria, UnidadMedida Unidad)> CatalogosAsync()
    {
        var categoria = new Categoria { Nombre = Unico("CAT") };
        var unidad = new UnidadMedida { Codigo = Unico("U")[..10], Nombre = "Unidad de prueba" };
        db.AddRange(categoria, unidad);
        await db.SaveChangesAsync();
        return (categoria, unidad);
    }

    public async Task<Almacen> AlmacenAsync(TipoAlmacen tipo = TipoAlmacen.Aprobados, bool? cuentaDisponible = null)
    {
        var almacen = new Almacen
        {
            Codigo = Unico("A"),
            Nombre = Unico("ALMACEN"),
            Tipo = tipo,
            CuentaDisponible = cuentaDisponible ?? SBI.Dominio.Reglas.ReglasStock.CuentaDisponiblePorDefecto(tipo)
        };
        db.Add(almacen);
        await db.SaveChangesAsync();
        return almacen;
    }

    public async Task<Producto> ProductoAsync(Categoria categoria, UnidadMedida unidad, decimal minimo = 0, decimal? maximo = null)
    {
        var producto = new Producto
        {
            Codigo = Unico("P"),
            Nombre = Unico("PRODUCTO"),
            IdCategoria = categoria.Id,
            IdUnidadMedida = unidad.Id,
            StockMinimo = minimo,
            StockMaximo = maximo
        };
        db.Add(producto);
        await db.SaveChangesAsync();
        return producto;
    }

    public async Task<Lote> LoteAsync(Producto producto, Almacen almacen, decimal cantidad, DateOnly? vencimiento = null,
        EstadoLote estado = EstadoLote.Activo, decimal costo = 1.5m)
    {
        var lote = new Lote
        {
            IdProducto = producto.Id,
            NumeroLote = Unico("L"),
            FechaVencimiento = vencimiento,
            CostoUnitario = costo,
            Estado = estado
        };
        db.Add(lote);
        await db.SaveChangesAsync();
        db.Add(new Stock { IdLote = lote.Id, IdAlmacen = almacen.Id, Cantidad = cantidad, FechaActualizacion = DateTime.Now });
        await db.SaveChangesAsync();
        return lote;
    }
}
