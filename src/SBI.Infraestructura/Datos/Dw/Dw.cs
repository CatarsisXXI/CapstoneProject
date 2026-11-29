namespace SBI.Infraestructura.Datos.Dw;

/// <summary>dw.dim_tiempo (DD08): calendario del 01/01/2024 al 31/12/2028.</summary>
public class DimTiempo
{
    public int IdFecha { get; set; }
    public DateOnly Fecha { get; set; }
    public byte Dia { get; set; }
    public byte Mes { get; set; }
    public string NombreMes { get; set; } = string.Empty;
    public byte Trimestre { get; set; }
    public short Anio { get; set; }
    public byte DiaSemana { get; set; }
    public string NombreDia { get; set; } = string.Empty;
    public bool EsFinDeSemana { get; set; }
}

/// <summary>dw.dim_producto (tipo 1): id_producto = inv.producto.id.</summary>
public class DimProducto
{
    public int IdProducto { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public string? Laboratorio { get; set; }
    public string? UnidadMedida { get; set; }
    public string? Presentacion { get; set; }
    public bool Activo { get; set; }
}

public class DimAlmacen
{
    public int IdAlmacen { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Tipo { get; set; }
}

public class DimProveedor
{
    public int IdProveedor { get; set; }
    public string? Ruc { get; set; }
    public string RazonSocial { get; set; } = string.Empty;
}

/// <summary>dw.corte: fotografía del inventario vigente (DD22).</summary>
public class Corte
{
    public int IdCorte { get; set; }
    public DateTime FechaHora { get; set; }
    public int IdFecha { get; set; }
    public int? IdCarga { get; set; }
    public string Origen { get; set; } = "Carga";
    public string? Usuario { get; set; }
}

/// <summary>dw.hecho_inventario: una fila por lote y almacén en cada corte.</summary>
public class HechoInventario
{
    public long Id { get; set; }
    public int IdCorte { get; set; }
    public int IdFecha { get; set; }
    public int IdProducto { get; set; }
    public int IdAlmacen { get; set; }
    public int? IdProveedor { get; set; }
    public string NumeroLote { get; set; } = string.Empty;
    public DateOnly? FechaVencimiento { get; set; }
    public string EstadoVencimiento { get; set; } = string.Empty;
    public decimal Cantidad { get; set; }
    /// <summary>Cantidad que cuenta como disponible (no vencida y en almacén disponible, DD26 y DD31).</summary>
    public decimal CantidadDisponible { get; set; }
    public decimal StockMinimo { get; set; }
    public decimal? StockMaximo { get; set; }
    public decimal CostoUnitario { get; set; }
    public decimal Valor { get; set; }
}

/// <summary>dw.hecho_conteo: detalle de cada conteo cerrado.</summary>
public class HechoConteo
{
    public long Id { get; set; }
    public int IdConteo { get; set; }
    public int IdFecha { get; set; }
    public int IdProducto { get; set; }
    public int IdAlmacen { get; set; }
    public string NumeroLote { get; set; } = string.Empty;
    public decimal StockSistema { get; set; }
    public decimal CantidadContada { get; set; }
    public decimal DiferenciaAbsoluta { get; set; }
}
