using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SBI.Infraestructura.Consultas;

/// <summary>Fila de inv.vw_stock_producto o de inv.fn_stock_producto(@id_almacen).</summary>
public sealed class StockProductoFila
{
    public int IdProducto { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public int IdCategoria { get; set; }
    public string Categoria { get; set; } = string.Empty;
    public int? IdLaboratorio { get; set; }
    public string? Laboratorio { get; set; }
    public int IdUnidadMedida { get; set; }
    public string UnidadMedida { get; set; } = string.Empty;
    public string NombreUnidadMedida { get; set; } = string.Empty;
    public int? IdProveedor { get; set; }
    public string? Proveedor { get; set; }
    public string? Presentacion { get; set; }
    public string? PrincipioActivo { get; set; }
    public decimal StockMinimo { get; set; }
    public decimal? StockMaximo { get; set; }
    public string Origen { get; set; } = string.Empty;
    public decimal StockTotal { get; set; }
    public decimal StockDisponible { get; set; }
    public decimal ValorTotal { get; set; }
    public decimal ValorDisponible { get; set; }
    public string Estado { get; set; } = string.Empty;
    public DateOnly? VencePrimero { get; set; }
    public int Lotes { get; set; }
}

/// <summary>Fila de inv.vw_stock_lote: un lote activo en un almacén.</summary>
public sealed class StockLoteFila
{
    public int IdStock { get; set; }
    public int IdLote { get; set; }
    public int IdProducto { get; set; }
    public string CodigoProducto { get; set; } = string.Empty;
    public string NombreProducto { get; set; } = string.Empty;
    public bool ProductoActivo { get; set; }
    public int IdCategoria { get; set; }
    public string Categoria { get; set; } = string.Empty;
    public int? IdLaboratorio { get; set; }
    public string? Laboratorio { get; set; }
    public int IdUnidadMedida { get; set; }
    public string UnidadMedida { get; set; } = string.Empty;
    public int? IdProveedor { get; set; }
    public string? Proveedor { get; set; }
    public int IdAlmacen { get; set; }
    public string CodigoAlmacen { get; set; } = string.Empty;
    public string Almacen { get; set; } = string.Empty;
    public string TipoAlmacen { get; set; } = string.Empty;
    public bool AlmacenDisponible { get; set; }
    public string NumeroLote { get; set; } = string.Empty;
    public DateOnly? FechaFabricacion { get; set; }
    public DateOnly? FechaVencimiento { get; set; }
    public int? DiasRestantes { get; set; }
    public string EstadoVencimiento { get; set; } = string.Empty;
    public decimal Cantidad { get; set; }
    public decimal CantidadDisponible { get; set; }
    public decimal CostoUnitario { get; set; }
    public decimal Valor { get; set; }
    public string Origen { get; set; } = string.Empty;
    public DateTime FechaActualizacion { get; set; }
}

internal sealed class StockProductoFilaConfiguracion : IEntityTypeConfiguration<StockProductoFila>
{
    public void Configure(EntityTypeBuilder<StockProductoFila> b)
    {
        b.HasNoKey();
        b.ToView("vw_stock_producto", "inv");
        b.Property(f => f.StockMaximo).HasPrecision(18, 2);
    }
}

internal sealed class StockLoteFilaConfiguracion : IEntityTypeConfiguration<StockLoteFila>
{
    public void Configure(EntityTypeBuilder<StockLoteFila> b)
    {
        b.HasNoKey();
        b.ToView("vw_stock_lote", "inv");
        b.Property(f => f.CostoUnitario).HasPrecision(18, 4);
    }
}
