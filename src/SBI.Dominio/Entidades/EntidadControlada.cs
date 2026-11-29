using SBI.Dominio.Enumeraciones;

namespace SBI.Dominio.Entidades;

/// <summary>
/// Columnas de control de las tablas operativas (MODELO_DATOS «Convenciones físicas»): origen del
/// registro, clave en la fuente y fechas de creación y modificación.
/// </summary>
public abstract class EntidadControlada
{
    public int Id { get; set; }
    public OrigenDato Origen { get; set; } = OrigenDato.Sbi;
    public string? IdOrigen { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }
}
