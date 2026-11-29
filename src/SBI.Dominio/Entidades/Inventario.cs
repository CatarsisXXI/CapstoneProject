using SBI.Dominio.Enumeraciones;

namespace SBI.Dominio.Entidades;

/// <summary>inv.producto</summary>
public class Producto : EntidadControlada
{
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public int IdCategoria { get; set; }
    public Categoria? Categoria { get; set; }
    public int? IdLaboratorio { get; set; }
    public Laboratorio? Laboratorio { get; set; }
    public int IdUnidadMedida { get; set; }
    public UnidadMedida? UnidadMedida { get; set; }
    public int? IdProveedor { get; set; }
    public Proveedor? Proveedor { get; set; }
    public string? Presentacion { get; set; }
    public string? Concentracion { get; set; }
    public string? RegistroSanitario { get; set; }
    public string? PrincipioActivo { get; set; }
    public decimal StockMinimo { get; set; }
    /// <summary>Nulo = sin máximo definido: nunca se clasifica como Sobreinventario.</summary>
    public decimal? StockMaximo { get; set; }
    public bool Activo { get; set; } = true;
    /// <summary>Se modificaron en el SBI campos que vienen de la fuente (DD17).</summary>
    public bool ModificadoEnSbi { get; set; }
    public byte[] Version { get; set; } = [];
    public ICollection<Lote> Lotes { get; set; } = [];
}

/// <summary>inv.lote</summary>
public class Lote : EntidadControlada
{
    public int IdProducto { get; set; }
    public Producto? Producto { get; set; }
    public string NumeroLote { get; set; } = string.Empty;
    public DateOnly? FechaFabricacion { get; set; }
    public DateOnly? FechaVencimiento { get; set; }
    public int? IdProveedor { get; set; }
    public Proveedor? Proveedor { get; set; }
    public decimal CostoUnitario { get; set; }
    public EstadoLote Estado { get; set; } = EstadoLote.Activo;
    public string? MotivoAnulacion { get; set; }
    public bool ModificadoEnSbi { get; set; }
    public byte[] Version { get; set; } = [];
    public ICollection<Stock> Stocks { get; set; } = [];
}

/// <summary>inv.stock: un registro por lote y almacén.</summary>
public class Stock
{
    public int Id { get; set; }
    public int IdLote { get; set; }
    public Lote? Lote { get; set; }
    public int IdAlmacen { get; set; }
    public Almacen? Almacen { get; set; }
    public decimal Cantidad { get; set; }
    public DateTime FechaActualizacion { get; set; }
    public OrigenDato Origen { get; set; } = OrigenDato.Sbi;
    public byte[] Version { get; set; } = [];
}

/// <summary>inv.movimiento. Sin datos del cliente: documento_referencia solo identifica el tipo de documento.</summary>
public class Movimiento
{
    public long Id { get; set; }
    public DateTime FechaHora { get; set; }
    public int IdLote { get; set; }
    public Lote? Lote { get; set; }
    public int IdAlmacen { get; set; }
    public Almacen? Almacen { get; set; }
    public TipoMovimiento Tipo { get; set; }
    public decimal Cantidad { get; set; }
    public decimal? StockAnterior { get; set; }
    public decimal? StockNuevo { get; set; }
    public string? Motivo { get; set; }
    public string? DocumentoReferencia { get; set; }
    public int? IdCarga { get; set; }
    public int? IdUsuario { get; set; }
    public OrigenDato Origen { get; set; } = OrigenDato.Sbi;
    public string? IdOrigen { get; set; }
}
