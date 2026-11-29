using SBI.Dominio.Enumeraciones;

namespace SBI.Dominio.Entidades;

/// <summary>seg.parametro</summary>
public class Parametro
{
    public string Clave { get; set; } = string.Empty;
    public string Valor { get; set; } = string.Empty;
    public string Tipo { get; set; } = "texto";
    public string? Descripcion { get; set; }
    public DateTime FechaModificacion { get; set; }
    public string? ModificadoPor { get; set; }
}

/// <summary>seg.auditoria (RNF10). Nunca guarda hashes de contraseña ni sellos de seguridad.</summary>
public class Auditoria
{
    public long Id { get; set; }
    public DateTime FechaHora { get; set; }
    public int? IdUsuario { get; set; }
    public string? NombreUsuario { get; set; }
    public AccionAuditoria Accion { get; set; }
    public string Entidad { get; set; } = string.Empty;
    public string? IdRegistro { get; set; }
    public string? ValoresAnteriores { get; set; }
    public string? ValoresNuevos { get; set; }
    public string? DireccionIp { get; set; }
}

/// <summary>etl.carga</summary>
public class Carga
{
    public int Id { get; set; }
    public TipoCarga Tipo { get; set; }
    public string Origen { get; set; } = string.Empty;
    public bool Simulada { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
    public int? IdUsuario { get; set; }
    public string? UsuarioSistema { get; set; }
    public int FilasLeidas { get; set; }
    public int FilasInsertadas { get; set; }
    public int FilasActualizadas { get; set; }
    public int FilasRechazadas { get; set; }
    public int Advertencias { get; set; }
    public decimal PorcentajeRechazo { get; set; }
    /// <summary>Productos devueltos por la fuente; base del control de extracción incompleta (DD24).</summary>
    public int? ProductosFuente { get; set; }
    public EstadoCarga Estado { get; set; } = EstadoCarga.EnProceso;
    public string? Mensaje { get; set; }
    public ICollection<Rechazo> Rechazos { get; set; } = [];
}

/// <summary>etl.rechazo: rechazos y advertencias de una carga.</summary>
public class Rechazo
{
    public long Id { get; set; }
    public int IdCarga { get; set; }
    public Carga? Carga { get; set; }
    public string Entidad { get; set; } = string.Empty;
    public int Fila { get; set; }
    public string? ClaveOrigen { get; set; }
    public Severidad Severidad { get; set; } = Severidad.Rechazo;
    public string Motivo { get; set; } = string.Empty;
    public string? Valor { get; set; }
}

/// <summary>etl.diferencia: campo modificado en el SBI que la fuente trae distinto (DD17).</summary>
public class Diferencia
{
    public long Id { get; set; }
    public int IdCarga { get; set; }
    public string Entidad { get; set; } = string.Empty;
    public string IdRegistro { get; set; } = string.Empty;
    public string Campo { get; set; } = string.Empty;
    public string? ValorSbi { get; set; }
    public string? ValorFuente { get; set; }
}

/// <summary>rpt.reporte: catálogo de reportes.</summary>
public class Reporte
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public TipoReporte Tipo { get; set; }
    public string Ruta { get; set; } = string.Empty;
    public string Permiso { get; set; } = string.Empty;
    public byte Sprint { get; set; }
    public int Orden { get; set; }
    public bool Activo { get; set; }
    public string? Historias { get; set; }
}

/// <summary>rpt.consulta: registro de cada consulta de reporte (tiempo de generación).</summary>
public class ConsultaReporte
{
    public long Id { get; set; }
    public DateTime FechaHora { get; set; }
    public int? IdUsuario { get; set; }
    public string CodigoReporte { get; set; } = string.Empty;
    public string? Filtros { get; set; }
    public int DuracionMs { get; set; }
    public int Filas { get; set; }
}
