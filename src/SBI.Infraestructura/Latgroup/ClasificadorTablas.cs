namespace SBI.Infraestructura.Latgroup;

/// <summary>Clasificación de una tabla de latgroup según su relación con el inventario.</summary>
public enum ClaseTabla
{
    Producto,
    Lote,
    Stock,
    Almacen,
    Catalogo,
    Proveedor,
    Movimiento,
    Compania,
    Sensible,
    VentasYFinanzas,
    Otra
}

/// <summary>
/// Clasifica las tablas de latgroup. Primero aplica el resultado de la lectura humana del esquema
/// (Fase 1, ver docs/ANALISIS_LATGROUP.md) y después, para tablas nuevas, coincidencias por nombre.
/// </summary>
public static class ClasificadorTablas
{
    /// <summary>Tablas revisadas una por una durante el análisis de la Fase 1.</summary>
    private static readonly Dictionary<string, ClaseTabla> Revisadas = new(StringComparer.OrdinalIgnoreCase)
    {
        ["productos"] = ClaseTabla.Producto,
        ["prodxcompania"] = ClaseTabla.Producto,
        ["lotes"] = ClaseTabla.Lote,
        ["loteactivoventa"] = ClaseTabla.Lote,
        ["karprxla"] = ClaseTabla.Stock,
        ["karprod"] = ClaseTabla.Stock,
        ["karprxl"] = ClaseTabla.Stock,
        ["kardexvsaldo"] = ClaseTabla.Stock,
        ["kardexvsaldo2"] = ClaseTabla.Stock,
        ["stock_mensual"] = ClaseTabla.Stock,
        ["saldo_stock_rin"] = ClaseTabla.Stock,
        ["rotacionstockinicial"] = ClaseTabla.Stock,
        ["almacen"] = ClaseTabla.Almacen,
        ["almacenxcompania"] = ClaseTabla.Almacen,
        ["almacendire"] = ClaseTabla.Almacen,
        ["almacenxserie"] = ClaseTabla.Almacen,
        ["categoria"] = ClaseTabla.Catalogo,
        ["laboratorio"] = ClaseTabla.Catalogo,
        ["umedida"] = ClaseTabla.Catalogo,
        ["tipoitem"] = ClaseTabla.Catalogo,
        ["transaccion"] = ClaseTabla.Catalogo,
        ["ocomprac"] = ClaseTabla.Proveedor,
        ["ocomprad"] = ClaseTabla.Proveedor,
        ["movicab"] = ClaseTabla.Movimiento,
        ["movidet"] = ClaseTabla.Movimiento,
        ["movidxl"] = ClaseTabla.Movimiento,
        ["movicomp"] = ClaseTabla.Movimiento,
        ["transfalmacenes"] = ClaseTabla.Movimiento,
        // Kardex valorizado: guarda el nombre de la persona de cada movimiento (npersona).
        ["kardexv"] = ClaseTabla.Sensible,
        ["kardexv2"] = ClaseTabla.Sensible,
        ["compania"] = ClaseTabla.Compania,
        ["personas"] = ClaseTabla.Sensible,
        ["vedetlt"] = ClaseTabla.VentasYFinanzas
    };

    /// <summary>Columnas que identifican a una persona (cliente, médico, paciente, empleado).</summary>
    private static readonly HashSet<string> ColumnasPersonales = new(StringComparer.OrdinalIgnoreCase)
    {
        "idpersona", "idpersonas", "npersona", "idcliente", "nombres", "apellidos", "dni", "celular", "tcelular",
        "tcasa", "email", "idpaciente", "idmedico", "idempleado", "idvendedor"
    };

    private static readonly string[] PalabrasSensibles =
    [
        "persona", "pers", "usuario", "usu", "cliente", "empleado", "contacto", "medico", "paciente",
        "vende", "planilla", "rhdato", "cobrador", "record_", "visita", "llamada", "target", "clinica",
        "policlinico", "receta", "reclamo", "seguro", "comision", "privilegio", "menuusuario",
        "farmacovigilancia", "medisalud", "consultorio", "despacho", "entrega", "solapa", "ddt"
    ];

    private static readonly string[] PalabrasVentasYFinanzas =
    [
        "vecab", "vedet", "pedi", "felectronica", "nota", "anula", "guia", "fac", "listaprecio", "venta",
        "canje", "plancob", "pago", "aplic", "anticipo", "serie", "numrelativo", "corre", "banco", "caja",
        "conta", "gasto", "movilidad", "detraccion", "moneda", "tipocambio", "condpago", "igv", "cta",
        "promocion", "regven", "riprod", "rinprod", "rotacion", "compfelec", "companiatransf"
    ];

    private static readonly (string Palabra, ClaseTabla Clase)[] PalabrasInventario =
    [
        ("lote", ClaseTabla.Lote), ("batch", ClaseTabla.Lote), ("vencim", ClaseTabla.Lote),
        ("stock", ClaseTabla.Stock), ("existencia", ClaseTabla.Stock), ("saldo", ClaseTabla.Stock),
        ("kardex", ClaseTabla.Movimiento), ("movi", ClaseTabla.Movimiento), ("ingreso", ClaseTabla.Movimiento),
        ("salida", ClaseTabla.Movimiento), ("almacen", ClaseTabla.Almacen), ("deposito", ClaseTabla.Almacen),
        ("sucursal", ClaseTabla.Almacen), ("producto", ClaseTabla.Producto), ("articulo", ClaseTabla.Producto),
        ("medicamento", ClaseTabla.Producto), ("categoria", ClaseTabla.Catalogo), ("familia", ClaseTabla.Catalogo),
        ("laboratorio", ClaseTabla.Catalogo), ("marca", ClaseTabla.Catalogo), ("unidad", ClaseTabla.Catalogo),
        ("medida", ClaseTabla.Catalogo), ("proveedor", ClaseTabla.Proveedor), ("compra", ClaseTabla.Proveedor)
    ];

    /// <summary>
    /// Clasifica una tabla por su nombre y, si se conocen, por sus columnas: una tabla no revisada que
    /// tiene columnas que identifican a una persona se considera sensible.
    /// </summary>
    public static ClaseTabla Clasificar(string tabla, IEnumerable<string>? columnas = null)
    {
        if (Revisadas.TryGetValue(tabla, out var revisada))
        {
            return revisada;
        }

        var nombre = tabla.ToLowerInvariant();
        if (PalabrasSensibles.Any(nombre.Contains) || (columnas?.Any(ColumnasPersonales.Contains) ?? false))
        {
            return ClaseTabla.Sensible;
        }

        if (PalabrasVentasYFinanzas.Any(nombre.Contains))
        {
            return ClaseTabla.VentasYFinanzas;
        }

        foreach (var (palabra, clase) in PalabrasInventario)
        {
            if (nombre.Contains(palabra))
            {
                return clase;
            }
        }

        return ClaseTabla.Otra;
    }

    /// <summary>Las tablas candidatas son las relacionadas con el inventario.</summary>
    public static bool EsCandidata(ClaseTabla clase) =>
        clase is not (ClaseTabla.Otra or ClaseTabla.VentasYFinanzas or ClaseTabla.Sensible);

    /// <summary>Se cuentan con COUNT(*) exacto las candidatas y las sensibles (de estas solo se documentan estructura y filas).</summary>
    public static bool SeCuentaExacto(ClaseTabla clase) => EsCandidata(clase) || clase == ClaseTabla.Sensible;

    public static string Nombre(ClaseTabla clase) => clase switch
    {
        ClaseTabla.Producto => "Producto",
        ClaseTabla.Lote => "Lote",
        ClaseTabla.Stock => "Stock",
        ClaseTabla.Almacen => "Almacén",
        ClaseTabla.Catalogo => "Catálogo",
        ClaseTabla.Proveedor => "Proveedor",
        ClaseTabla.Movimiento => "Movimiento",
        ClaseTabla.Compania => "Compañía",
        ClaseTabla.Sensible => "Sensible",
        ClaseTabla.VentasYFinanzas => "Ventas y finanzas",
        _ => "Otra"
    };
}
