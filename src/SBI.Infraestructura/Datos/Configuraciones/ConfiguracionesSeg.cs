using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SBI.Dominio.Entidades;
using SBI.Infraestructura.Identidad;

namespace SBI.Infraestructura.Datos.Configuraciones;

internal sealed class UsuarioConfiguracion : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> b)
    {
        b.ToTable("usuario", "seg", t => t.HasCheckConstraint("ck_usuario_estado", "[estado] BETWEEN 1 AND 4"));
        b.Property(u => u.NombreCompleto).HasMaxLength(120).IsRequired();
        b.Property(u => u.Area).HasMaxLength(80);
        b.Property(u => u.Cargo).HasMaxLength(80);
        b.Property(u => u.MotivoSolicitud).HasMaxLength(300);
        b.Property(u => u.MotivoRechazo).HasMaxLength(300);
        b.Property(u => u.FechaRegistro).HasDefaultValueSql("SYSDATETIME()");
        // Correo único (HU16 CA5); Identity crea el índice sin unicidad.
        b.HasIndex(u => u.NormalizedEmail).IsUnique().HasFilter("[normalized_email] IS NOT NULL");
        b.HasIndex(u => u.Estado);
        b.HasOne<Usuario>().WithMany().HasForeignKey(u => u.IdAprobadoPor).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class RolConfiguracion : IEntityTypeConfiguration<Rol>
{
    public void Configure(EntityTypeBuilder<Rol> b)
    {
        b.ToTable("rol", "seg");
        b.Property(r => r.Descripcion).HasMaxLength(200);
    }
}

internal sealed class UsuarioRolConfiguracion : IEntityTypeConfiguration<IdentityUserRole<int>>
{
    public void Configure(EntityTypeBuilder<IdentityUserRole<int>> b) => b.ToTable("usuario_rol", "seg");
}

internal sealed class RolClaimConfiguracion : IEntityTypeConfiguration<IdentityRoleClaim<int>>
{
    public void Configure(EntityTypeBuilder<IdentityRoleClaim<int>> b)
    {
        b.ToTable("rol_claim", "seg");
        b.Property(c => c.ClaimType).HasMaxLength(50);
        b.Property(c => c.ClaimValue).HasMaxLength(100);
        b.HasIndex(c => new { c.RoleId, c.ClaimType, c.ClaimValue });
    }
}

internal sealed class UsuarioClaimConfiguracion : IEntityTypeConfiguration<IdentityUserClaim<int>>
{
    public void Configure(EntityTypeBuilder<IdentityUserClaim<int>> b) => b.ToTable("usuario_claim", "seg");
}

internal sealed class UsuarioLoginConfiguracion : IEntityTypeConfiguration<IdentityUserLogin<int>>
{
    public void Configure(EntityTypeBuilder<IdentityUserLogin<int>> b) => b.ToTable("usuario_login", "seg");
}

internal sealed class UsuarioTokenConfiguracion : IEntityTypeConfiguration<IdentityUserToken<int>>
{
    public void Configure(EntityTypeBuilder<IdentityUserToken<int>> b) => b.ToTable("usuario_token", "seg");
}

internal sealed class ParametroConfiguracion : IEntityTypeConfiguration<Parametro>
{
    public void Configure(EntityTypeBuilder<Parametro> b)
    {
        b.ToTable("parametro", "seg", t => t.HasCheckConstraint("ck_parametro_tipo", "[tipo] IN ('entero', 'decimal', 'texto')"));
        b.HasKey(p => p.Clave);
        b.Property(p => p.Clave).HasMaxLength(50);
        b.Property(p => p.Valor).HasMaxLength(200).IsRequired();
        b.Property(p => p.Tipo).HasMaxLength(10).IsUnicode(false).IsRequired();
        b.Property(p => p.Descripcion).HasMaxLength(200);
        b.Property(p => p.FechaModificacion).HasDefaultValueSql("SYSDATETIME()");
        b.Property(p => p.ModificadoPor).HasMaxLength(100);
    }
}

internal sealed class AuditoriaConfiguracion : IEntityTypeConfiguration<Auditoria>
{
    public void Configure(EntityTypeBuilder<Auditoria> b)
    {
        b.ToTable("auditoria", "seg");
        b.Property(a => a.FechaHora).HasDefaultValueSql("SYSDATETIME()");
        b.Property(a => a.NombreUsuario).HasMaxLength(100);
        b.Property(a => a.Entidad).HasMaxLength(60).IsRequired();
        b.Property(a => a.IdRegistro).HasMaxLength(50);
        b.Property(a => a.DireccionIp).HasMaxLength(45).IsUnicode(false);
        b.HasIndex(a => a.FechaHora);
        b.HasIndex(a => new { a.Entidad, a.IdRegistro });
    }
}
