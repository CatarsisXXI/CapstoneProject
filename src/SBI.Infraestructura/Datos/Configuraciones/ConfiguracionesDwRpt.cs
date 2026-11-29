using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SBI.Dominio.Entidades;
using SBI.Infraestructura.Datos.Dw;

namespace SBI.Infraestructura.Datos.Configuraciones;

internal sealed class DimTiempoConfiguracion : IEntityTypeConfiguration<DimTiempo>
{
    public void Configure(EntityTypeBuilder<DimTiempo> b)
    {
        b.ToTable("dim_tiempo", "dw");
        b.HasKey(d => d.IdFecha);
        b.Property(d => d.IdFecha).ValueGeneratedNever();
        b.Property(d => d.NombreMes).HasMaxLength(15).IsRequired();
        b.Property(d => d.NombreDia).HasMaxLength(15).IsRequired();
        b.HasIndex(d => d.Fecha).IsUnique();
    }
}

internal sealed class DimProductoConfiguracion : IEntityTypeConfiguration<DimProducto>
{
    public void Configure(EntityTypeBuilder<DimProducto> b)
    {
        b.ToTable("dim_producto", "dw");
        b.HasKey(d => d.IdProducto);
        b.Property(d => d.IdProducto).ValueGeneratedNever();
        b.Property(d => d.Codigo).HasMaxLength(50).IsRequired();
        b.Property(d => d.Nombre).HasMaxLength(200).IsRequired();
        b.Property(d => d.Categoria).HasMaxLength(100).IsRequired();
        b.Property(d => d.Laboratorio).HasMaxLength(150);
        b.Property(d => d.UnidadMedida).HasMaxLength(50);
        b.Property(d => d.Presentacion).HasMaxLength(100);
    }
}

internal sealed class DimAlmacenConfiguracion : IEntityTypeConfiguration<DimAlmacen>
{
    public void Configure(EntityTypeBuilder<DimAlmacen> b)
    {
        b.ToTable("dim_almacen", "dw");
        b.HasKey(d => d.IdAlmacen);
        b.Property(d => d.IdAlmacen).ValueGeneratedNever();
        b.Property(d => d.Codigo).HasMaxLength(20).IsRequired();
        b.Property(d => d.Nombre).HasMaxLength(100).IsRequired();
        b.Property(d => d.Tipo).HasMaxLength(15).IsUnicode(false);
    }
}

internal sealed class DimProveedorConfiguracion : IEntityTypeConfiguration<DimProveedor>
{
    public void Configure(EntityTypeBuilder<DimProveedor> b)
    {
        b.ToTable("dim_proveedor", "dw");
        b.HasKey(d => d.IdProveedor);
        b.Property(d => d.IdProveedor).ValueGeneratedNever();
        b.Property(d => d.Ruc).HasColumnType("char(11)");
        b.Property(d => d.RazonSocial).HasMaxLength(200).IsRequired();
    }
}

internal sealed class CorteConfiguracion : IEntityTypeConfiguration<Corte>
{
    public void Configure(EntityTypeBuilder<Corte> b)
    {
        b.ToTable("corte", "dw", t => t.HasCheckConstraint("ck_corte_origen", "[origen] IN ('Carga', 'Manual', 'Programado')"));
        b.HasKey(c => c.IdCorte);
        b.Property(c => c.FechaHora).HasDefaultValueSql("SYSDATETIME()");
        b.Property(c => c.Origen).HasMaxLength(10).IsUnicode(false).IsRequired();
        b.Property(c => c.Usuario).HasMaxLength(100);
        b.HasIndex(c => c.IdFecha);
        b.HasOne<DimTiempo>().WithMany().HasForeignKey(c => c.IdFecha).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Carga>().WithMany().HasForeignKey(c => c.IdCarga).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class HechoInventarioConfiguracion : IEntityTypeConfiguration<HechoInventario>
{
    public void Configure(EntityTypeBuilder<HechoInventario> b)
    {
        b.ToTable("hecho_inventario", "dw");
        b.Property(h => h.NumeroLote).HasMaxLength(50).IsRequired();
        b.Property(h => h.EstadoVencimiento).HasMaxLength(15).IsRequired();
        b.Property(h => h.CostoUnitario).HasPrecision(18, 4);
        b.HasIndex(h => h.IdCorte);
        b.HasIndex(h => new { h.IdProducto, h.IdCorte });
        b.HasOne<Corte>().WithMany().HasForeignKey(h => h.IdCorte).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<DimTiempo>().WithMany().HasForeignKey(h => h.IdFecha).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<DimProducto>().WithMany().HasForeignKey(h => h.IdProducto).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<DimAlmacen>().WithMany().HasForeignKey(h => h.IdAlmacen).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<DimProveedor>().WithMany().HasForeignKey(h => h.IdProveedor).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class HechoConteoConfiguracion : IEntityTypeConfiguration<HechoConteo>
{
    public void Configure(EntityTypeBuilder<HechoConteo> b)
    {
        b.ToTable("hecho_conteo", "dw");
        b.Property(h => h.NumeroLote).HasMaxLength(50).IsRequired();
        b.HasIndex(h => h.IdConteo);
        b.HasOne<DimTiempo>().WithMany().HasForeignKey(h => h.IdFecha).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<DimProducto>().WithMany().HasForeignKey(h => h.IdProducto).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<DimAlmacen>().WithMany().HasForeignKey(h => h.IdAlmacen).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ReporteConfiguracion : IEntityTypeConfiguration<Reporte>
{
    public void Configure(EntityTypeBuilder<Reporte> b)
    {
        b.ToTable("reporte", "rpt");
        b.Property(r => r.Codigo).HasColumnType("char(3)").IsRequired();
        b.Property(r => r.Nombre).HasMaxLength(100).IsRequired();
        b.Property(r => r.Descripcion).HasMaxLength(300);
        b.Property(r => r.Ruta).HasMaxLength(100).IsRequired();
        b.Property(r => r.Permiso).HasMaxLength(60).IsRequired();
        b.Property(r => r.Historias).HasMaxLength(50);
        b.HasIndex(r => r.Codigo).IsUnique();
    }
}

internal sealed class ConsultaReporteConfiguracion : IEntityTypeConfiguration<ConsultaReporte>
{
    public void Configure(EntityTypeBuilder<ConsultaReporte> b)
    {
        b.ToTable("consulta", "rpt");
        b.Property(c => c.FechaHora).HasDefaultValueSql("SYSDATETIME()");
        b.Property(c => c.CodigoReporte).HasColumnType("char(3)").IsRequired();
        b.Property(c => c.Filtros).HasMaxLength(1000);
        b.HasIndex(c => new { c.CodigoReporte, c.FechaHora });
    }
}
