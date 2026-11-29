using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Datos.Staging;
using SBI.Infraestructura.Identidad;

namespace SBI.Infraestructura.Datos.Configuraciones;

internal sealed class CargaConfiguracion : IEntityTypeConfiguration<Carga>
{
    public void Configure(EntityTypeBuilder<Carga> b)
    {
        b.ToTable("carga", "etl", t =>
        {
            t.HasCheckConstraint("ck_carga_tipo", Control.EnLista<TipoCarga>("tipo"));
            t.HasCheckConstraint("ck_carga_estado", Control.EnLista<EstadoCarga>("estado"));
        });
        b.Property(c => c.Origen).HasMaxLength(255).IsRequired();
        b.Property(c => c.FechaInicio).HasDefaultValueSql("SYSDATETIME()");
        b.Property(c => c.UsuarioSistema).HasMaxLength(100);
        b.Property(c => c.PorcentajeRechazo).HasPrecision(5, 2);
        b.Property(c => c.Mensaje).HasMaxLength(1000);
        b.HasIndex(c => c.FechaInicio);
        b.HasOne<Usuario>().WithMany().HasForeignKey(c => c.IdUsuario).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class RechazoConfiguracion : IEntityTypeConfiguration<Rechazo>
{
    public void Configure(EntityTypeBuilder<Rechazo> b)
    {
        b.ToTable("rechazo", "etl", t => t.HasCheckConstraint("ck_rechazo_severidad", Control.EnLista<Severidad>("severidad")));
        b.Property(r => r.Entidad).HasMaxLength(30).IsRequired();
        b.Property(r => r.ClaveOrigen).HasMaxLength(100);
        b.Property(r => r.Motivo).HasMaxLength(300).IsRequired();
        b.Property(r => r.Valor).HasMaxLength(200);
        b.HasIndex(r => r.IdCarga);
        b.HasOne(r => r.Carga).WithMany(c => c.Rechazos).HasForeignKey(r => r.IdCarga).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class DiferenciaConfiguracion : IEntityTypeConfiguration<Diferencia>
{
    public void Configure(EntityTypeBuilder<Diferencia> b)
    {
        b.ToTable("diferencia", "etl");
        b.Property(d => d.Entidad).HasMaxLength(30).IsRequired();
        b.Property(d => d.IdRegistro).HasMaxLength(50).IsRequired();
        b.Property(d => d.Campo).HasMaxLength(60).IsRequired();
        b.Property(d => d.ValorSbi).HasMaxLength(200);
        b.Property(d => d.ValorFuente).HasMaxLength(200);
        b.HasIndex(d => d.IdCarga);
        b.HasOne<Carga>().WithMany().HasForeignKey(d => d.IdCarga).OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>Tablas de staging: columnas de texto amplias para registrar el valor exacto que se rechaza.</summary>
internal abstract class StagingConfiguracion<T>(string tabla) : IEntityTypeConfiguration<T> where T : FilaStaging
{
    public void Configure(EntityTypeBuilder<T> b)
    {
        b.ToTable(tabla, "etl");
        b.HasKey(s => s.IdStg);
        b.Property(s => s.ClaveOrigen).HasMaxLength(100);
        b.Property(s => s.MotivoRechazo).HasMaxLength(300);
        b.HasIndex(s => new { s.IdCarga, s.ClaveOrigen });
        foreach (var propiedad in b.Metadata.GetDeclaredProperties().Where(p => p.ClrType == typeof(string) && p.GetMaxLength() is null))
        {
            propiedad.SetMaxLength(500);
        }
    }
}

internal sealed class StgInventarioConfiguracion() : StagingConfiguracion<StgInventario>("stg_inventario");
internal sealed class StgCategoriaConfiguracion() : StagingConfiguracion<StgCategoria>("stg_categoria");
internal sealed class StgLaboratorioConfiguracion() : StagingConfiguracion<StgLaboratorio>("stg_laboratorio");
internal sealed class StgUnidadMedidaConfiguracion() : StagingConfiguracion<StgUnidadMedida>("stg_unidad_medida");
internal sealed class StgProveedorConfiguracion() : StagingConfiguracion<StgProveedor>("stg_proveedor");
internal sealed class StgAlmacenConfiguracion() : StagingConfiguracion<StgAlmacen>("stg_almacen");
internal sealed class StgProductoConfiguracion() : StagingConfiguracion<StgProducto>("stg_producto");
internal sealed class StgLoteConfiguracion() : StagingConfiguracion<StgLote>("stg_lote");
internal sealed class StgStockConfiguracion() : StagingConfiguracion<StgStock>("stg_stock");
internal sealed class StgMovimientoConfiguracion() : StagingConfiguracion<StgMovimiento>("stg_movimiento");
