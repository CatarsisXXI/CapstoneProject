using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Datos;

namespace SBI.Infraestructura.Consultas;

/// <summary>Filtros del historial de cargas (R06).</summary>
public sealed record FiltroCargas(DateOnly? Desde = null, DateOnly? Hasta = null, TipoCarga? Tipo = null, EstadoCarga? Estado = null)
{
    public bool HayFiltros => Desde is not null || Hasta is not null || Tipo is not null || Estado is not null;
}

public sealed record FilaCarga(Carga Carga, string Usuario);

public sealed record ResumenCargas(DateTime? UltimaCompletada, int FilasLeidas, int FilasCargadas, int FilasRechazadas, decimal PorcentajeRechazo);

/// <summary>Historial y detalle de las cargas de datos (HU13, R06).</summary>
public sealed class CargaConsultaServicio(SbiDbContext db)
{
    /// <summary>Fecha y hora de la última carga completada (no simulada): «Datos actualizados al …» (HU01 CA2, HU13 CA3).</summary>
    public Task<DateTime?> UltimaActualizacionAsync(CancellationToken ct = default) =>
        db.Cargas.Where(c => c.Estado == EstadoCarga.Completada && !c.Simulada)
            .OrderByDescending(c => c.FechaFin).Select(c => c.FechaFin).FirstOrDefaultAsync(ct);

    private IQueryable<Carga> Consulta(FiltroCargas f)
    {
        var consulta = db.Cargas.AsNoTracking();
        if (f.Desde is { } desde)
        {
            consulta = consulta.Where(c => c.FechaInicio >= desde.ToDateTime(TimeOnly.MinValue));
        }

        if (f.Hasta is { } hasta)
        {
            consulta = consulta.Where(c => c.FechaInicio < hasta.AddDays(1).ToDateTime(TimeOnly.MinValue));
        }

        if (f.Tipo is { } tipo)
        {
            consulta = consulta.Where(c => c.Tipo == tipo);
        }

        if (f.Estado is { } estado)
        {
            consulta = consulta.Where(c => c.Estado == estado);
        }

        return consulta;
    }

    public async Task<PaginaResultado<FilaCarga>> HistorialAsync(FiltroCargas f, int pagina, int tamano, CancellationToken ct = default)
    {
        var consulta = Consulta(f);
        var total = await consulta.CountAsync(ct);
        pagina = Math.Clamp(pagina, 1, Math.Max(1, (int)Math.Ceiling(total / (double)tamano)));
        var filas = await (from c in consulta.OrderByDescending(c => c.Id).Skip((pagina - 1) * tamano).Take(tamano)
                           join u in db.Users on c.IdUsuario equals u.Id into usuarios
                           from u in usuarios.DefaultIfEmpty()
                           select new FilaCarga(c, u != null ? u.NombreCompleto : c.UsuarioSistema ?? "Sistema")).ToListAsync(ct);
        return new PaginaResultado<FilaCarga>(filas, total, pagina, tamano);
    }

    public async Task<ResumenCargas> ResumenAsync(FiltroCargas f, CancellationToken ct = default)
    {
        var consulta = Consulta(f).Where(c => !c.Simulada);
        var ultima = await consulta.Where(c => c.Estado == EstadoCarga.Completada).MaxAsync(c => c.FechaFin, ct);
        var totales = await consulta.GroupBy(_ => 1)
            .Select(g => new
            {
                Leidas = g.Sum(c => c.FilasLeidas),
                Cargadas = g.Where(c => c.Estado == EstadoCarga.Completada).Sum(c => c.FilasLeidas - c.FilasRechazadas),
                Rechazadas = g.Sum(c => c.FilasRechazadas)
            }).ToListAsync(ct);
        var t = totales.SingleOrDefault();
        var leidas = t?.Leidas ?? 0;
        var rechazadas = t?.Rechazadas ?? 0;
        return new ResumenCargas(ultima, leidas, t?.Cargadas ?? 0, rechazadas,
            leidas == 0 ? 0 : Math.Round(rechazadas * 100m / leidas, 2));
    }

    public async Task<(Carga Carga, string Usuario)?> CargaAsync(int id, CancellationToken ct = default)
    {
        var fila = await (from c in db.Cargas.AsNoTracking().Where(c => c.Id == id)
                          join u in db.Users on c.IdUsuario equals u.Id into usuarios
                          from u in usuarios.DefaultIfEmpty()
                          select new { c, Usuario = u != null ? u.NombreCompleto : c.UsuarioSistema ?? "Sistema" }).SingleOrDefaultAsync(ct);
        return fila is null ? null : (fila.c, fila.Usuario);
    }

    public Task<List<Rechazo>> RechazosAsync(int idCarga, int maximo = 1000, CancellationToken ct = default) =>
        db.Rechazos.AsNoTracking().Where(r => r.IdCarga == idCarga)
            .OrderBy(r => r.Severidad).ThenBy(r => r.Entidad).ThenBy(r => r.Fila).Take(maximo).ToListAsync(ct);

    public Task<List<Diferencia>> DiferenciasAsync(int idCarga, CancellationToken ct = default) =>
        db.Diferencias.AsNoTracking().Where(d => d.IdCarga == idCarga).OrderBy(d => d.Entidad).ThenBy(d => d.IdRegistro).ThenBy(d => d.Campo).ToListAsync(ct);
}

/// <summary>Catálogo de reportes y registro de consultas (HU20, indicador de tiempo de generación).</summary>
/// <summary>Consultas registradas y duración promedio de un reporte.</summary>
public sealed record TiempoReporte(string Codigo, int Consultas, int PromedioMs);

public sealed class ReporteServicio(SbiDbContext db)
{
    /// <summary>Reportes activos que el usuario puede abrir, en el orden del catálogo (HU20 CA1).</summary>
    public async Task<List<Reporte>> PermitidosAsync(IReadOnlySet<string> permisos, CancellationToken ct = default)
    {
        var activos = await db.Reportes.AsNoTracking().Where(r => r.Activo).OrderBy(r => r.Orden).ToListAsync(ct);
        return activos.Where(r => permisos.Contains(r.Permiso)).ToList();
    }

    /// <summary>Tiempo promedio de generación de cada reporte, desde el registro de consultas (indicador del proyecto, RNF05).</summary>
    public async Task<IReadOnlyList<TiempoReporte>> TiemposAsync(CancellationToken ct = default) =>
        (await db.ConsultasReporte.AsNoTracking()
            .GroupBy(c => c.CodigoReporte)
            .Select(g => new { Codigo = g.Key, Consultas = g.Count(), Promedio = g.Average(c => (double)c.DuracionMs) })
            .ToListAsync(ct))
        .Select(t => new TiempoReporte(t.Codigo, t.Consultas, (int)Math.Round(t.Promedio)))
        .OrderBy(t => t.Codigo, StringComparer.Ordinal)
        .ToList();

    public async Task RegistrarConsultaAsync(string codigo, int? idUsuario, string? filtros, int duracionMs, int filas, CancellationToken ct = default)
    {
        db.ConsultasReporte.Add(new ConsultaReporte
        {
            FechaHora = DateTime.Now,
            IdUsuario = idUsuario,
            CodigoReporte = codigo,
            Filtros = filtros is { Length: > 1000 } ? filtros[..1000] : filtros,
            DuracionMs = duracionMs,
            Filas = filas
        });
        await db.SaveChangesAsync(ct);
    }
}

/// <summary>Lectura de seg.parametro con valor por defecto si falta o no es válido.</summary>
public sealed class ParametroServicio(SbiDbContext db)
{
    public async Task<int> EnteroAsync(string clave, int porDefecto, CancellationToken ct = default)
    {
        var valor = await db.Parametros.AsNoTracking().Where(p => p.Clave == clave).Select(p => p.Valor).SingleOrDefaultAsync(ct);
        return int.TryParse(valor, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) ? n : porDefecto;
    }

    public async Task<decimal> DecimalAsync(string clave, decimal porDefecto, CancellationToken ct = default)
    {
        var valor = await db.Parametros.AsNoTracking().Where(p => p.Clave == clave).Select(p => p.Valor).SingleOrDefaultAsync(ct);
        return decimal.TryParse(valor, NumberStyles.Number, CultureInfo.InvariantCulture, out var n) ? n : porDefecto;
    }
}
