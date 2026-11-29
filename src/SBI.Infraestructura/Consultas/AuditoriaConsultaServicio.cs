using Microsoft.EntityFrameworkCore;
using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Datos;

namespace SBI.Infraestructura.Consultas;

public sealed record FiltroAuditoria(DateOnly? Desde = null, DateOnly? Hasta = null, string? Usuario = null, string? Entidad = null, AccionAuditoria? Accion = null);

public sealed record ResumenAuditoria(int Hoy, int UltimosSieteDias, int Eliminaciones, int DesactivacionesYAnulaciones);

/// <summary>R07 Auditoría de cambios (RNF10): seg.auditoria con filtros de fechas, usuario, entidad y acción.</summary>
public sealed class AuditoriaConsultaServicio(SbiDbContext db)
{
    private IQueryable<Auditoria> Consulta(FiltroAuditoria f)
    {
        var consulta = db.Auditorias.AsNoTracking();
        if (f.Desde is { } desde)
        {
            var inicio = desde.ToDateTime(TimeOnly.MinValue);
            consulta = consulta.Where(a => a.FechaHora >= inicio);
        }

        if (f.Hasta is { } hasta)
        {
            var fin = hasta.AddDays(1).ToDateTime(TimeOnly.MinValue);
            consulta = consulta.Where(a => a.FechaHora < fin);
        }

        if (!string.IsNullOrWhiteSpace(f.Usuario))
        {
            consulta = consulta.Where(a => a.NombreUsuario == f.Usuario);
        }

        if (!string.IsNullOrWhiteSpace(f.Entidad))
        {
            consulta = consulta.Where(a => a.Entidad == f.Entidad);
        }

        if (f.Accion is { } accion)
        {
            consulta = consulta.Where(a => a.Accion == accion);
        }

        return consulta;
    }

    public async Task<PaginaResultado<Auditoria>> PaginaAsync(FiltroAuditoria f, int pagina, int tamano, CancellationToken ct = default)
    {
        var consulta = Consulta(f);
        var total = await consulta.CountAsync(ct);
        pagina = Math.Clamp(pagina, 1, Math.Max(1, (int)Math.Ceiling(total / (double)tamano)));
        var filas = await consulta.OrderByDescending(a => a.FechaHora).ThenByDescending(a => a.Id).Skip((pagina - 1) * tamano).Take(tamano).ToListAsync(ct);
        return new PaginaResultado<Auditoria>(filas, total, pagina, tamano);
    }

    /// <summary>Indicadores de R07 con los mismos filtros, salvo el rango de fechas en «hoy» y «7 días».</summary>
    public async Task<ResumenAuditoria> ResumenAsync(FiltroAuditoria f, CancellationToken ct = default)
    {
        var hoy = DateTime.Today;
        var sinFechas = Consulta(f with { Desde = null, Hasta = null });
        var conFechas = Consulta(f);
        return new ResumenAuditoria(
            await sinFechas.CountAsync(a => a.FechaHora >= hoy, ct),
            await sinFechas.CountAsync(a => a.FechaHora >= hoy.AddDays(-6), ct),
            await conFechas.CountAsync(a => a.Accion == AccionAuditoria.Eliminar, ct),
            await conFechas.CountAsync(a => a.Accion == AccionAuditoria.Desactivar || a.Accion == AccionAuditoria.Anular, ct));
    }

    public Task<List<string>> EntidadesAsync(CancellationToken ct = default) =>
        db.Auditorias.AsNoTracking().Select(a => a.Entidad).Distinct().OrderBy(e => e).ToListAsync(ct);

    public async Task<List<string>> UsuariosAsync(CancellationToken ct = default) =>
        (await db.Auditorias.AsNoTracking().Where(a => a.NombreUsuario != null).Select(a => a.NombreUsuario!).Distinct().OrderBy(u => u).ToListAsync(ct));
}
