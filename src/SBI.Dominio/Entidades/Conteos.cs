using SBI.Dominio.Enumeraciones;

namespace SBI.Dominio.Entidades;

/// <summary>inv.conteo: conteo físico ciego de un almacén (DD27). Cerrado es inmutable.</summary>
public class Conteo
{
    public int Id { get; set; }
    public DateOnly FechaConteo { get; set; }
    public int IdAlmacen { get; set; }
    public Almacen? Almacen { get; set; }
    public EstadoConteo Estado { get; set; } = EstadoConteo.Abierto;
    public string? Observacion { get; set; }
    public int IdUsuarioResponsable { get; set; }
    public DateTime FechaApertura { get; set; }
    public DateTime? FechaCierre { get; set; }
    public int? IdUsuarioCierre { get; set; }
    public ICollection<ConteoDetalle> Detalles { get; set; } = [];
}

/// <summary>inv.conteo_detalle: el stock del sistema se fija al abrir el conteo.</summary>
public class ConteoDetalle
{
    public int Id { get; set; }
    public int IdConteo { get; set; }
    public Conteo? Conteo { get; set; }
    public int IdLote { get; set; }
    public Lote? Lote { get; set; }
    public decimal StockSistema { get; set; }
    public decimal? CantidadContada { get; set; }
    /// <summary>Columna calculada persistida: cantidad_contada − stock_sistema.</summary>
    public decimal? Diferencia { get; private set; }
    public string? Observacion { get; set; }
}
