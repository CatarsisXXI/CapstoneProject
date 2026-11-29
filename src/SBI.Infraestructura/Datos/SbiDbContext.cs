using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Consultas;
using SBI.Infraestructura.Datos.Convenciones;
using SBI.Infraestructura.Datos.Dw;
using SBI.Infraestructura.Datos.Staging;
using SBI.Infraestructura.Identidad;

namespace SBI.Infraestructura.Datos;

/// <summary>
/// Contexto de la base PharmaElite_SBI con sus cinco esquemas: seg, inv, etl, dw y rpt.
/// Collation de base Modern_Spanish_CI_AI: búsquedas sin distinguir mayúsculas ni tildes.
/// </summary>
public class SbiDbContext(DbContextOptions<SbiDbContext> opciones)
    : IdentityDbContext<Usuario, Rol, int, IdentityUserClaim<int>, IdentityUserRole<int>, IdentityUserLogin<int>,
        IdentityRoleClaim<int>, IdentityUserToken<int>>(opciones)
{
    public const string Collation = "Modern_Spanish_CI_AI";

    // seg
    public DbSet<Parametro> Parametros => Set<Parametro>();
    public DbSet<Auditoria> Auditorias => Set<Auditoria>();

    // inv
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Laboratorio> Laboratorios => Set<Laboratorio>();
    public DbSet<UnidadMedida> UnidadesMedida => Set<UnidadMedida>();
    public DbSet<Proveedor> Proveedores => Set<Proveedor>();
    public DbSet<Almacen> Almacenes => Set<Almacen>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<Lote> Lotes => Set<Lote>();
    public DbSet<Stock> Stocks => Set<Stock>();
    public DbSet<Movimiento> Movimientos => Set<Movimiento>();
    public DbSet<Conteo> Conteos => Set<Conteo>();
    public DbSet<ConteoDetalle> ConteoDetalles => Set<ConteoDetalle>();

    // etl
    public DbSet<Carga> Cargas => Set<Carga>();
    public DbSet<Rechazo> Rechazos => Set<Rechazo>();
    public DbSet<Diferencia> Diferencias => Set<Diferencia>();
    public DbSet<StgInventario> StgInventario => Set<StgInventario>();
    public DbSet<StgCategoria> StgCategorias => Set<StgCategoria>();
    public DbSet<StgLaboratorio> StgLaboratorios => Set<StgLaboratorio>();
    public DbSet<StgUnidadMedida> StgUnidadesMedida => Set<StgUnidadMedida>();
    public DbSet<StgProveedor> StgProveedores => Set<StgProveedor>();
    public DbSet<StgAlmacen> StgAlmacenes => Set<StgAlmacen>();
    public DbSet<StgProducto> StgProductos => Set<StgProducto>();
    public DbSet<StgLote> StgLotes => Set<StgLote>();
    public DbSet<StgStock> StgStocks => Set<StgStock>();
    public DbSet<StgMovimiento> StgMovimientos => Set<StgMovimiento>();

    // dw
    public DbSet<DimTiempo> DimTiempo => Set<DimTiempo>();
    public DbSet<DimProducto> DimProductos => Set<DimProducto>();
    public DbSet<DimAlmacen> DimAlmacenes => Set<DimAlmacen>();
    public DbSet<DimProveedor> DimProveedores => Set<DimProveedor>();
    public DbSet<Corte> Cortes => Set<Corte>();
    public DbSet<HechoInventario> HechosInventario => Set<HechoInventario>();
    public DbSet<HechoConteo> HechosConteo => Set<HechoConteo>();

    // rpt
    public DbSet<Reporte> Reportes => Set<Reporte>();
    public DbSet<ConsultaReporte> ConsultasReporte => Set<ConsultaReporte>();

    // Vistas de consulta (no las crean las migraciones: vienen de database/sql)
    public DbSet<StockProductoFila> StockProductos => Set<StockProductoFila>();
    public DbSet<StockLoteFila> StockLotes => Set<StockLoteFila>();

    /// <summary>inv.fn_stock_producto(@id_almacen): con almacén, el cálculo por producto se limita a ese almacén.</summary>
    public IQueryable<StockProductoFila> StockProductosDeAlmacen(int? idAlmacen) => FromExpression(() => StockProductosDeAlmacen(idAlmacen));

    protected override void ConfigureConventions(ModelConfigurationBuilder configuracion)
    {
        configuracion.Properties<decimal>().HavePrecision(18, 2);
        configuracion.Properties<DateTime>().HaveColumnType("datetime2(0)");

        configuracion.Properties<OrigenDato>().HaveConversion<ConvertidorCodigo<OrigenDato>>().HaveMaxLength(10).AreUnicode(false);
        configuracion.Properties<EstadoLote>().HaveConversion<ConvertidorCodigo<EstadoLote>>().HaveMaxLength(10).AreUnicode(false);
        configuracion.Properties<TipoMovimiento>().HaveConversion<ConvertidorCodigo<TipoMovimiento>>().HaveMaxLength(20).AreUnicode(false);
        configuracion.Properties<TipoCarga>().HaveConversion<ConvertidorCodigo<TipoCarga>>().HaveMaxLength(20).AreUnicode(false);
        configuracion.Properties<EstadoCarga>().HaveConversion<ConvertidorCodigo<EstadoCarga>>().HaveMaxLength(15).AreUnicode(false);
        configuracion.Properties<Severidad>().HaveConversion<ConvertidorCodigo<Severidad>>().HaveMaxLength(12).AreUnicode(false);
        configuracion.Properties<EstadoConteo>().HaveConversion<ConvertidorCodigo<EstadoConteo>>().HaveMaxLength(10).AreUnicode(false);
        configuracion.Properties<TipoAlmacen>().HaveConversion<ConvertidorCodigo<TipoAlmacen>>().HaveMaxLength(15).AreUnicode(false);
        configuracion.Properties<TipoReporte>().HaveConversion<ConvertidorCodigo<TipoReporte>>().HaveMaxLength(30);
        configuracion.Properties<AccionAuditoria>().HaveConversion<string>().HaveMaxLength(30).AreUnicode(false);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.UseCollation(Collation);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SbiDbContext).Assembly);
        modelBuilder.HasDbFunction(typeof(SbiDbContext).GetMethod(nameof(StockProductosDeAlmacen), [typeof(int?)])!)
            .HasName("fn_stock_producto").HasSchema("inv");

        // Al final, para que la convención alcance también a las tablas de Identity.
        ConvencionNombres.Aplicar(modelBuilder);
    }
}
