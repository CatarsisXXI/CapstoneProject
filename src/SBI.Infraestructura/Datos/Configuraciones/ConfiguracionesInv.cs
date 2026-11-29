using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SBI.Dominio.Comun;
using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Identidad;

namespace SBI.Infraestructura.Datos.Configuraciones;

/// <summary>Columnas de control comunes y restricciones de valores permitidos.</summary>
internal static class Control
{
    public static void Aplicar<T>(EntityTypeBuilder<T> b, string tabla) where T : EntidadControlada
    {
        b.Property(e => e.IdOrigen).HasMaxLength(50);
        b.Property(e => e.FechaCreacion).HasDefaultValueSql("SYSDATETIME()");
        b.HasIndex(e => new { e.Origen, e.IdOrigen }).IsUnique().HasFilter("[id_origen] IS NOT NULL");
        b.ToTable(t => t.HasCheckConstraint($"ck_{tabla}_origen", EnLista<OrigenDato>("origen")));
    }

    /// <summary>[columna] IN ('A', 'B', ...) con los códigos de la enumeración.</summary>
    public static string EnLista<T>(string columna) where T : struct, Enum =>
        $"[{columna}] IN ({string.Join(", ", CodigoBd.Codigos<T>().Select(c => $"'{c}'"))})";
}

internal sealed class CategoriaConfiguracion : IEntityTypeConfiguration<Categoria>
{
    public void Configure(EntityTypeBuilder<Categoria> b)
    {
        b.ToTable("categoria", "inv");
        Control.Aplicar(b, "categoria");
        b.Property(c => c.Nombre).HasMaxLength(100).IsRequired();
        b.Property(c => c.Descripcion).HasMaxLength(200);
        b.HasIndex(c => c.Nombre).IsUnique();
    }
}

internal sealed class LaboratorioConfiguracion : IEntityTypeConfiguration<Laboratorio>
{
    public void Configure(EntityTypeBuilder<Laboratorio> b)
    {
        b.ToTable("laboratorio", "inv");
        Control.Aplicar(b, "laboratorio");
        b.Property(l => l.Nombre).HasMaxLength(150).IsRequired();
        b.HasIndex(l => l.Nombre).IsUnique();
    }
}

internal sealed class UnidadMedidaConfiguracion : IEntityTypeConfiguration<UnidadMedida>
{
    public void Configure(EntityTypeBuilder<UnidadMedida> b)
    {
        b.ToTable("unidad_medida", "inv");
        Control.Aplicar(b, "unidad_medida");
        b.Property(u => u.Codigo).HasMaxLength(10).IsRequired();
        b.Property(u => u.Nombre).HasMaxLength(50).IsRequired();
        b.HasIndex(u => u.Codigo).IsUnique();
    }
}

internal sealed class ProveedorConfiguracion : IEntityTypeConfiguration<Proveedor>
{
    public void Configure(EntityTypeBuilder<Proveedor> b)
    {
        b.ToTable("proveedor", "inv", t => t.HasCheckConstraint("ck_proveedor_ruc",
            "[ruc] IS NULL OR (LEN([ruc]) = 11 AND [ruc] NOT LIKE '%[^0-9]%')"));
        Control.Aplicar(b, "proveedor");
        b.Property(p => p.Ruc).HasColumnType("char(11)");
        b.Property(p => p.RazonSocial).HasMaxLength(200).IsRequired();
        b.HasIndex(p => p.Ruc).IsUnique().HasFilter("[ruc] IS NOT NULL");
    }
}

internal sealed class AlmacenConfiguracion : IEntityTypeConfiguration<Almacen>
{
    public void Configure(EntityTypeBuilder<Almacen> b)
    {
        b.ToTable("almacen", "inv", t => t.HasCheckConstraint("ck_almacen_tipo", Control.EnLista<TipoAlmacen>("tipo")));
        Control.Aplicar(b, "almacen");
        b.Property(a => a.Codigo).HasMaxLength(20).IsRequired();
        b.Property(a => a.Nombre).HasMaxLength(100).IsRequired();
        b.HasIndex(a => a.Codigo).IsUnique();
        b.HasIndex(a => a.Nombre).IsUnique();
    }
}

internal sealed class ProductoConfiguracion : IEntityTypeConfiguration<Producto>
{
    public void Configure(EntityTypeBuilder<Producto> b)
    {
        b.ToTable("producto", "inv", t =>
        {
            t.HasCheckConstraint("ck_producto_stock_minimo", "[stock_minimo] >= 0");
            t.HasCheckConstraint("ck_producto_stock_maximo", "[stock_maximo] IS NULL OR [stock_maximo] >= [stock_minimo]");
        });
        Control.Aplicar(b, "producto");
        b.Property(p => p.Codigo).HasMaxLength(50).IsRequired();
        b.Property(p => p.Nombre).HasMaxLength(200).IsRequired();
        b.Property(p => p.Presentacion).HasMaxLength(100);
        b.Property(p => p.Concentracion).HasMaxLength(100);
        b.Property(p => p.RegistroSanitario).HasMaxLength(30);
        b.Property(p => p.PrincipioActivo).HasMaxLength(200);
        b.Property(p => p.Version).IsRowVersion();
        b.HasIndex(p => p.Codigo).IsUnique();
        b.HasIndex(p => p.Nombre);
        b.HasOne(p => p.Categoria).WithMany(c => c.Productos).HasForeignKey(p => p.IdCategoria).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(p => p.Laboratorio).WithMany(l => l.Productos).HasForeignKey(p => p.IdLaboratorio).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(p => p.UnidadMedida).WithMany(u => u.Productos).HasForeignKey(p => p.IdUnidadMedida).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(p => p.Proveedor).WithMany().HasForeignKey(p => p.IdProveedor).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class LoteConfiguracion : IEntityTypeConfiguration<Lote>
{
    public void Configure(EntityTypeBuilder<Lote> b)
    {
        b.ToTable("lote", "inv", t =>
        {
            t.HasCheckConstraint("ck_lote_vencimiento", "[fecha_vencimiento] IS NULL OR [fecha_fabricacion] IS NULL OR [fecha_vencimiento] >= [fecha_fabricacion]");
            t.HasCheckConstraint("ck_lote_costo", "[costo_unitario] >= 0");
            t.HasCheckConstraint("ck_lote_estado", Control.EnLista<EstadoLote>("estado"));
        });
        Control.Aplicar(b, "lote");
        b.Property(l => l.NumeroLote).HasMaxLength(50).IsRequired();
        b.Property(l => l.CostoUnitario).HasPrecision(18, 4);
        b.Property(l => l.MotivoAnulacion).HasMaxLength(300);
        b.Property(l => l.Version).IsRowVersion();
        b.HasIndex(l => new { l.IdProducto, l.NumeroLote }).IsUnique();
        b.HasIndex(l => l.FechaVencimiento);
        b.HasOne(l => l.Producto).WithMany(p => p.Lotes).HasForeignKey(l => l.IdProducto).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(l => l.Proveedor).WithMany().HasForeignKey(l => l.IdProveedor).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class StockConfiguracion : IEntityTypeConfiguration<Stock>
{
    public void Configure(EntityTypeBuilder<Stock> b)
    {
        b.ToTable("stock", "inv", t =>
        {
            t.HasCheckConstraint("ck_stock_cantidad", "[cantidad] >= 0");
            t.HasCheckConstraint("ck_stock_origen", Control.EnLista<OrigenDato>("origen"));
        });
        b.Property(s => s.FechaActualizacion).HasDefaultValueSql("SYSDATETIME()");
        b.Property(s => s.Version).IsRowVersion();
        b.HasIndex(s => new { s.IdLote, s.IdAlmacen }).IsUnique();
        b.HasIndex(s => s.IdAlmacen);
        b.HasOne(s => s.Lote).WithMany(l => l.Stocks).HasForeignKey(s => s.IdLote).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(s => s.Almacen).WithMany().HasForeignKey(s => s.IdAlmacen).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class MovimientoConfiguracion : IEntityTypeConfiguration<Movimiento>
{
    public void Configure(EntityTypeBuilder<Movimiento> b)
    {
        b.ToTable("movimiento", "inv", t =>
        {
            t.HasCheckConstraint("ck_movimiento_cantidad", "[cantidad] > 0");
            t.HasCheckConstraint("ck_movimiento_tipo", Control.EnLista<TipoMovimiento>("tipo"));
            t.HasCheckConstraint("ck_movimiento_origen", Control.EnLista<OrigenDato>("origen"));
        });
        b.Property(m => m.FechaHora).HasDefaultValueSql("SYSDATETIME()");
        b.Property(m => m.Motivo).HasMaxLength(300);
        b.Property(m => m.DocumentoReferencia).HasMaxLength(50);
        b.Property(m => m.IdOrigen).HasMaxLength(50);
        b.HasIndex(m => new { m.IdLote, m.FechaHora });
        b.HasIndex(m => m.FechaHora);
        b.HasIndex(m => new { m.Origen, m.IdOrigen }).IsUnique().HasFilter("[id_origen] IS NOT NULL");
        b.HasOne(m => m.Lote).WithMany().HasForeignKey(m => m.IdLote).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(m => m.Almacen).WithMany().HasForeignKey(m => m.IdAlmacen).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Carga>().WithMany().HasForeignKey(m => m.IdCarga).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Usuario>().WithMany().HasForeignKey(m => m.IdUsuario).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ConteoConfiguracion : IEntityTypeConfiguration<Conteo>
{
    public void Configure(EntityTypeBuilder<Conteo> b)
    {
        b.ToTable("conteo", "inv", t =>
        {
            t.HasCheckConstraint("ck_conteo_estado", Control.EnLista<EstadoConteo>("estado"));
            t.HasTrigger("tr_conteo_inmutable");
        });
        b.Property(c => c.Observacion).HasMaxLength(300);
        b.Property(c => c.FechaApertura).HasDefaultValueSql("SYSDATETIME()");
        b.HasIndex(c => new { c.IdAlmacen, c.FechaConteo });
        b.HasOne(c => c.Almacen).WithMany().HasForeignKey(c => c.IdAlmacen).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Usuario>().WithMany().HasForeignKey(c => c.IdUsuarioResponsable).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Usuario>().WithMany().HasForeignKey(c => c.IdUsuarioCierre).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ConteoDetalleConfiguracion : IEntityTypeConfiguration<ConteoDetalle>
{
    public void Configure(EntityTypeBuilder<ConteoDetalle> b)
    {
        b.ToTable("conteo_detalle", "inv", t =>
        {
            t.HasCheckConstraint("ck_conteo_detalle_cantidad", "[cantidad_contada] IS NULL OR [cantidad_contada] >= 0");
            t.HasTrigger("tr_conteo_detalle_inmutable");
        });
        b.Property(d => d.Diferencia).HasComputedColumnSql("[cantidad_contada] - [stock_sistema]", stored: true);
        b.Property(d => d.Observacion).HasMaxLength(200);
        b.HasIndex(d => new { d.IdConteo, d.IdLote }).IsUnique();
        b.HasOne(d => d.Conteo).WithMany(c => c.Detalles).HasForeignKey(d => d.IdConteo).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(d => d.Lote).WithMany().HasForeignKey(d => d.IdLote).OnDelete(DeleteBehavior.Restrict);
    }
}
