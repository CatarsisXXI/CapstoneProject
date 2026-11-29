namespace SBI.Infraestructura.Datos.Staging;

/// <summary>
/// Columnas comunes de las tablas etl.stg_*: todo el contenido de negocio es texto para que la
/// validación (etl.usp_validar_carga) registre el motivo exacto de cada rechazo.
/// </summary>
public abstract class FilaStaging
{
    public long IdStg { get; set; }
    public int IdCarga { get; set; }
    public int Fila { get; set; }
    public string? ClaveOrigen { get; set; }
    public string? MotivoRechazo { get; set; }
    /// <summary>Registro de inv que corresponde a la fila (lo resuelve etl.usp_aplicar_carga).</summary>
    public int? IdDestino { get; set; }
}

/// <summary>etl.stg_inventario: formato plano del archivo del Sprint 1 (16 columnas).</summary>
public class StgInventario : FilaStaging
{
    public string? CodigoProducto { get; set; }
    public string? NombreProducto { get; set; }
    public string? Categoria { get; set; }
    public string? Presentacion { get; set; }
    public string? UnidadMedida { get; set; }
    public string? Laboratorio { get; set; }
    public string? CodigoProveedor { get; set; }
    public string? Proveedor { get; set; }
    public string? RucProveedor { get; set; }
    public string? Almacen { get; set; }
    public string? Lote { get; set; }
    public string? FechaVencimiento { get; set; }
    public string? StockActual { get; set; }
    public string? StockMinimo { get; set; }
    public string? StockMaximo { get; set; }
    public string? CostoUnitario { get; set; }
}

public class StgCategoria : FilaStaging
{
    public string? Nombre { get; set; }
    public string? Descripcion { get; set; }
    public string? Activo { get; set; }
}

public class StgLaboratorio : FilaStaging
{
    public string? Nombre { get; set; }
    public string? Activo { get; set; }
}

public class StgUnidadMedida : FilaStaging
{
    public string? Codigo { get; set; }
    public string? Nombre { get; set; }
    public string? Activo { get; set; }
}

public class StgProveedor : FilaStaging
{
    public string? Ruc { get; set; }
    public string? RazonSocial { get; set; }
    public string? Activo { get; set; }
}

public class StgAlmacen : FilaStaging
{
    public string? Codigo { get; set; }
    public string? Nombre { get; set; }
    public string? Tipo { get; set; }
    public string? Activo { get; set; }
}

public class StgProducto : FilaStaging
{
    public string? Codigo { get; set; }
    public string? Nombre { get; set; }
    public string? ClaveCategoria { get; set; }
    public string? ClaveLaboratorio { get; set; }
    public string? ClaveUnidadMedida { get; set; }
    public string? ClaveProveedor { get; set; }
    public string? Presentacion { get; set; }
    public string? Concentracion { get; set; }
    public string? RegistroSanitario { get; set; }
    public string? PrincipioActivo { get; set; }
    public string? StockMinimo { get; set; }
    public string? StockMaximo { get; set; }
    public string? Activo { get; set; }
}

public class StgLote : FilaStaging
{
    public string? ClaveProducto { get; set; }
    public string? NumeroLote { get; set; }
    public string? FechaFabricacion { get; set; }
    public string? FechaVencimiento { get; set; }
    public string? ClaveProveedor { get; set; }
    public string? CostoUnitario { get; set; }
    public string? FuenteCosto { get; set; }
    public string? Estado { get; set; }
}

public class StgStock : FilaStaging
{
    public string? ClaveLote { get; set; }
    public string? ClaveAlmacen { get; set; }
    public string? Cantidad { get; set; }
}

public class StgMovimiento : FilaStaging
{
    public string? Fecha { get; set; }
    public string? ClaveLote { get; set; }
    public string? ClaveAlmacen { get; set; }
    public string? Tipo { get; set; }
    public string? Cantidad { get; set; }
    public string? DocumentoReferencia { get; set; }
}
