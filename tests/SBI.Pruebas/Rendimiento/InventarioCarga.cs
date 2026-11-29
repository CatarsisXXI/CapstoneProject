using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Pruebas.Infraestructura;

namespace SBI.Pruebas.Rendimiento;

/// <summary>Inventario del tamaño del migrado de latgroup y pantallas que consultan las pruebas de carga y de estrés.</summary>
internal static class InventarioCarga
{
    public const int Productos = 150;
    public const int LotesPorProducto = 2;
    public const int Almacenes = 10;

    public static readonly string[] Rutas =
    [
        "/",
        "/Reportes/Stock",
        "/Reportes/Stock?estado=Sin%20stock&orden=valor&desc=true",
        "/Reportes/BajoMinimo",
        "/Reportes/Vencimientos",
        "/Reportes/Disponibilidad?q=carga%201"
    ];

    public static string Descripcion => $"{Productos} productos, {Productos * LotesPorProducto} lotes, {Productos * LotesPorProducto * 2} registros de stock, {Almacenes} almacenes";

    /// <summary>Inventario parecido al real: 150 productos, 300 lotes y 600 registros de stock en 10 almacenes.</summary>
    public static async Task SembrarAsync(BaseDatosPrueba bd)
    {
        var azar = new Random(2026);
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        await using var db = bd.CrearContexto();
        var categorias = Enumerable.Range(1, 8).Select(i => new Categoria { Nombre = $"Categoría de carga {i}" }).ToList();
        var unidad = new UnidadMedida { Codigo = "UNDC", Nombre = "Unidad (carga)" };
        var almacenes = Enumerable.Range(1, Almacenes)
            .Select(i => new Almacen { Codigo = $"ALC-{i:00}", Nombre = $"Almacén de carga {i:00}", Tipo = TipoAlmacen.Aprobados, CuentaDisponible = true })
            .ToList();
        db.AddRange(categorias);
        db.Add(unidad);
        db.AddRange(almacenes);
        await db.SaveChangesAsync();

        var productos = Enumerable.Range(1, Productos).Select(i => new Producto
        {
            Codigo = $"CARGA-{i:000}", Nombre = $"Producto de carga {i:000}", IdCategoria = categorias[i % categorias.Count].Id,
            IdUnidadMedida = unidad.Id, StockMinimo = azar.Next(0, 60), StockMaximo = 400
        }).ToList();
        db.AddRange(productos);
        await db.SaveChangesAsync();

        var lotes = productos.SelectMany(p => Enumerable.Range(1, LotesPorProducto).Select(j => new Lote
        {
            IdProducto = p.Id, NumeroLote = $"LC-{j}", FechaVencimiento = hoy.AddDays(azar.Next(-60, 720)), CostoUnitario = azar.Next(1, 120)
        })).ToList();
        db.AddRange(lotes);
        await db.SaveChangesAsync();

        db.AddRange(lotes.SelectMany(l => Enumerable.Range(0, 2).Select(k => new Stock
        {
            IdLote = l.Id, IdAlmacen = almacenes[(l.Id + k) % Almacenes].Id, Cantidad = azar.Next(0, 150), FechaActualizacion = DateTime.Now
        })));
        await db.SaveChangesAsync();
    }

    public static long Percentil(IReadOnlyList<long> ordenados, double p) =>
        ordenados.Count == 0 ? 0 : ordenados[Math.Max(0, (int)Math.Ceiling(p * ordenados.Count) - 1)];
}
