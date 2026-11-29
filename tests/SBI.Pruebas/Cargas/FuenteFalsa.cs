using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Cargas;

namespace SBI.Pruebas.Cargas;

/// <summary>
/// Doble de prueba de latgroup: devuelve tablas con las mismas columnas que las consultas de
/// extracción (Consultas/*.sql). Cada prueba arma su propio juego de datos.
/// </summary>
internal sealed class FuenteFalsa(TipoCarga tipo = TipoCarga.MigracionCompleta) : IFuenteInventario
{
    public static readonly string[] ColCategoria = ["clave_origen", "nombre", "descripcion", "activo"];
    public static readonly string[] ColLaboratorio = ["clave_origen", "nombre", "activo"];
    public static readonly string[] ColUnidad = ["clave_origen", "codigo", "nombre", "activo"];
    public static readonly string[] ColProveedor = ["clave_origen", "ruc", "razon_social", "activo"];
    public static readonly string[] ColAlmacen = ["clave_origen", "codigo", "nombre", "tipo", "activo"];
    public static readonly string[] ColProducto =
    [
        "clave_origen", "codigo", "nombre", "clave_categoria", "clave_laboratorio", "clave_unidad_medida", "clave_proveedor",
        "presentacion", "concentracion", "registro_sanitario", "principio_activo", "stock_minimo", "stock_maximo", "activo"
    ];
    public static readonly string[] ColLote =
    [
        "clave_origen", "clave_producto", "numero_lote", "fecha_fabricacion", "fecha_vencimiento", "clave_proveedor",
        "costo_unitario", "fuente_costo", "estado"
    ];
    public static readonly string[] ColStock = ["clave_origen", "clave_lote", "clave_almacen", "cantidad"];
    public static readonly string[] ColMovimiento = ["clave_origen", "fecha", "clave_lote", "clave_almacen", "tipo", "cantidad", "documento_referencia"];

    public string Descripcion => "fuente falsa";

    public TipoCarga Tipo { get; } = tipo;

    public DatosFuente Datos { get; } = new();

    public Task<DatosFuente> LeerAsync(CancellationToken ct = default) => Task.FromResult(Datos);

    public TablaFuente Tabla(string entidad) => Datos.Entidades[entidad];

    /// <summary>
    /// Catálogos (2 categorías, 1 laboratorio, 1 unidad, 1 proveedor, almacén aprobado «1» y en
    /// cuarentena «2») y <paramref name="productos"/> productos con un lote cada uno: lote 100+i con
    /// 10·i unidades en el almacén 1 y un movimiento de salida.
    /// </summary>
    public static FuenteFalsa Basica(int productos = 10, TipoCarga tipo = TipoCarga.MigracionCompleta)
    {
        var f = new FuenteFalsa(tipo);
        f.Agregar("categoria", ColCategoria, ["1", "Farmacos", "Medicamentos", "1"], ["TIPO-1", "Sin clasificar", null, "1"]);
        f.Agregar("laboratorio", ColLaboratorio, ["10", "LABORATORIO UNO SAC", "1"]);
        f.Agregar("unidad_medida", ColUnidad, ["1", "UND", "UNIDAD", "1"]);
        f.Agregar("proveedor", ColProveedor, ["500", "20131312955", "PROVEEDOR UNO SAC", "1"]);
        f.Agregar("almacen", ColAlmacen, ["1", "ALM-001", "ALMACEN DROGUERIA APROBADOS", "APROBADOS", "1"],
            ["2", "ALM-002", "ALMACEN DROGUERIA CUARENTENA", "CUARENTENA", "1"]);
        f.Agregar("producto", ColProducto);
        f.Agregar("lote", ColLote);
        f.Agregar("stock", ColStock);
        f.Agregar("movimiento", ColMovimiento);
        for (var i = 1; i <= productos; i++)
        {
            f.Producto(i);
            f.Lote(100 + i, i, $"L{i:000}");
            f.Stock(100 + i, 1, 10 * i);
            f.Movimiento("2026-05-01", 100 + i, 1, "SALIDA", 3, "MSV");
        }

        return f;
    }

    public void Agregar(string entidad, string[] columnas, params string?[][] filas)
    {
        if (!Datos.Entidades.TryGetValue(entidad, out var tabla))
        {
            tabla = new TablaFuente(columnas);
            Datos.Entidades[entidad] = tabla;
        }

        foreach (var fila in filas)
        {
            tabla.Agregar(tabla.Filas.Count + 1, fila);
        }
    }

    public void Producto(int id, string? nombre = null, string minimo = "5", string? maximo = null, string categoria = "1", string? codigo = null) =>
        Agregar("producto", ColProducto,
            [id.ToString(), codigo ?? $"COD{id:000}", nombre ?? $"PRODUCTO {id}", categoria, "10", "1", "500",
             null, null, $"RS-{id}", "PARACETAMOL", minimo, maximo, "1"]);

    public void Lote(int id, int producto, string numero, string? vence = "2027-12-31", string costo = "2.5") =>
        Agregar("lote", ColLote, [id.ToString(), producto.ToString(), numero, null, vence, null, costo, "COMPRA", "Activo"]);

    public void Stock(int lote, int almacen, decimal cantidad) =>
        Agregar("stock", ColStock, [$"{lote}-{almacen}", lote.ToString(), almacen.ToString(),
            cantidad.ToString(System.Globalization.CultureInfo.InvariantCulture)]);

    public void Movimiento(string fecha, int lote, int almacen, string tipo, decimal cantidad, string documento) =>
        Agregar("movimiento", ColMovimiento,
            [$"{fecha.Replace("-", string.Empty)}-{lote}-{almacen}-{documento}", fecha, lote.ToString(), almacen.ToString(), tipo,
             cantidad.ToString(System.Globalization.CultureInfo.InvariantCulture), documento]);

    public void QuitarFilas(string entidad, Func<string?[], bool> condicion) =>
        Tabla(entidad).Filas.RemoveAll(f => condicion(f.Valores));
}
