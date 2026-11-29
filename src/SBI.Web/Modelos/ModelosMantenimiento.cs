using System.ComponentModel.DataAnnotations;
using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Consultas;
using SBI.Infraestructura.Mantenimiento;

namespace SBI.Web.Modelos;

// ------------------------------------------------------------------ catálogos (HU19)

public sealed class CatalogoFormulario
{
    public int? Id { get; set; }

    [Display(Name = "Nombre")]
    public string? Nombre { get; set; }

    [Display(Name = "Código")]
    public string? Codigo { get; set; }

    [Display(Name = "Descripción")]
    public string? Descripcion { get; set; }

    [Display(Name = "RUC")]
    public string? Ruc { get; set; }

    [Display(Name = "Tipo de almacén")]
    public TipoAlmacen? TipoAlmacen { get; set; }

    [Display(Name = "Cuenta como stock disponible")]
    public bool CuentaDisponible { get; set; } = true;

    [Display(Name = "Activo")]
    public bool Activo { get; set; } = true;

    public DatosCatalogo ADatos() => new(Nombre, Codigo, Descripcion, Ruc, TipoAlmacen, CuentaDisponible, Activo);

    public static CatalogoFormulario Desde(ElementoCatalogo e) => new()
    {
        Id = e.Id, Nombre = e.Nombre, Codigo = e.Codigo, Descripcion = e.Descripcion, Ruc = e.Ruc, TipoAlmacen = e.TipoAlmacen,
        CuentaDisponible = e.CuentaDisponible, Activo = e.Activo
    };
}

public sealed record CatalogoListaModelo(TipoCatalogo Tipo, IReadOnlyList<ElementoCatalogo> Elementos, string? Q, bool IncluirInactivos);

public sealed record CatalogoEdicionModelo(TipoCatalogo Tipo, CatalogoFormulario Formulario, ElementoCatalogo? Actual);

// ------------------------------------------------------------------ productos (HU17)

public sealed class ProductoFormulario
{
    public int? Id { get; set; }

    [Display(Name = "Código")]
    public string? Codigo { get; set; }

    [Display(Name = "Nombre")]
    public string? Nombre { get; set; }

    [Display(Name = "Categoría")]
    public int? IdCategoria { get; set; }

    [Display(Name = "Laboratorio")]
    public int? IdLaboratorio { get; set; }

    [Display(Name = "Unidad de medida")]
    public int? IdUnidadMedida { get; set; }

    [Display(Name = "Proveedor habitual")]
    public int? IdProveedor { get; set; }

    [Display(Name = "Presentación")]
    public string? Presentacion { get; set; }

    [Display(Name = "Concentración")]
    public string? Concentracion { get; set; }

    [Display(Name = "Registro sanitario")]
    public string? RegistroSanitario { get; set; }

    [Display(Name = "Principio activo")]
    public string? PrincipioActivo { get; set; }

    [Display(Name = "Stock mínimo")]
    public decimal? StockMinimo { get; set; }

    [Display(Name = "Stock máximo")]
    public decimal? StockMaximo { get; set; }

    [Display(Name = "Activo")]
    public bool Activo { get; set; } = true;

    /// <summary>rowversion leída al abrir el formulario (concurrencia optimista).</summary>
    public byte[]? Version { get; set; }

    public DatosProducto ADatos() => new(Codigo, Nombre, IdCategoria, IdLaboratorio, IdUnidadMedida, IdProveedor, Presentacion, Concentracion,
        RegistroSanitario, PrincipioActivo, StockMinimo, StockMaximo, Activo, Version);

    public static ProductoFormulario Desde(Producto p) => new()
    {
        Id = p.Id, Codigo = p.Codigo, Nombre = p.Nombre, IdCategoria = p.IdCategoria, IdLaboratorio = p.IdLaboratorio, IdUnidadMedida = p.IdUnidadMedida,
        IdProveedor = p.IdProveedor, Presentacion = p.Presentacion, Concentracion = p.Concentracion, RegistroSanitario = p.RegistroSanitario,
        PrincipioActivo = p.PrincipioActivo, StockMinimo = p.StockMinimo, StockMaximo = p.StockMaximo, Activo = p.Activo, Version = p.Version
    };
}

public sealed record OpcionesProducto(IReadOnlyList<Opcion> Categorias, IReadOnlyList<Opcion> Laboratorios, IReadOnlyList<Opcion> Unidades,
    IReadOnlyList<Opcion> Proveedores);

public sealed record ProductoEdicionModelo(ProductoFormulario Formulario, Producto? Actual, OpcionesProducto Opciones);

public sealed record ProductosModelo(FiltroProductos Filtro, PaginaResultado<FilaProducto> Pagina, IReadOnlyList<Opcion> Categorias,
    IReadOnlyList<Opcion> Laboratorios)
{
    public object Ruta(int pagina) => new { q = Filtro.Texto, categoria = Filtro.IdCategoria, laboratorio = Filtro.IdLaboratorio, estado = Filtro.Estado, pagina };
}

public sealed record ProductoDetalleModelo(Producto Producto, IReadOnlyList<Lote> Lotes, IReadOnlyList<MovimientoFila> Movimientos,
    IReadOnlyList<Auditoria> Auditoria, bool VerCostos, bool VerLotes, bool VerAuditoria);

// ------------------------------------------------------------------ lotes (HU18)

public sealed class LoteFormulario
{
    public int? Id { get; set; }

    [Display(Name = "Número de lote")]
    public string? NumeroLote { get; set; }

    [Display(Name = "Fecha de fabricación")]
    public DateOnly? FechaFabricacion { get; set; }

    [Display(Name = "Fecha de vencimiento")]
    public DateOnly? FechaVencimiento { get; set; }

    [Display(Name = "Proveedor")]
    public int? IdProveedor { get; set; }

    [Display(Name = "Costo unitario (S/)")]
    public decimal? CostoUnitario { get; set; }

    /// <summary>Stock inicial por almacén: StockInicial[idAlmacen] = cantidad.</summary>
    public Dictionary<int, decimal?> StockInicial { get; set; } = [];

    public byte[]? Version { get; set; }

    public DatosLote ADatos() => new(NumeroLote, FechaFabricacion, FechaVencimiento, IdProveedor, CostoUnitario, StockInicial, Version);

    public static LoteFormulario Desde(Lote l) => new()
    {
        Id = l.Id, NumeroLote = l.NumeroLote, FechaFabricacion = l.FechaFabricacion, FechaVencimiento = l.FechaVencimiento, IdProveedor = l.IdProveedor,
        CostoUnitario = l.CostoUnitario, Version = l.Version
    };
}

public sealed record LoteEdicionModelo(LoteFormulario Formulario, Producto Producto, Lote? Actual, IReadOnlyList<Opcion> Proveedores,
    IReadOnlyList<Almacen> Almacenes, bool VerCostos);

public sealed record LoteDetalleModelo(Lote Lote, IReadOnlyList<MovimientoFila> Movimientos, IReadOnlyList<Almacen> Almacenes,
    IReadOnlyList<Auditoria> Auditoria, bool VerCostos, bool VerAuditoria);

public sealed class AjusteFormulario
{
    public int? IdAlmacen { get; set; }

    [Display(Name = "Cantidad que debe quedar")]
    public decimal? CantidadNueva { get; set; }

    [Display(Name = "Motivo del ajuste")]
    public string? Motivo { get; set; }

    /// <summary>rowversion del stock del almacén al abrir el formulario; vacía si el lote no tenía stock allí.</summary>
    public byte[]? Version { get; set; }

    public DatosAjuste ADatos() => new(IdAlmacen ?? 0, CantidadNueva, Motivo, Version);
}

/// <summary>Ajuste de stock de un lote en un almacén; sin almacén elegido se ofrece la lista de almacenes activos.</summary>
public sealed record AjusteModelo(Lote Lote, Almacen? Almacen, decimal StockActual, AjusteFormulario Formulario, IReadOnlyList<Almacen> Almacenes);
