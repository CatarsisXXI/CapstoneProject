using SBI.Dominio.Enumeraciones;

namespace SBI.Dominio.Entidades;

/// <summary>inv.categoria</summary>
public class Categoria : EntidadControlada
{
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Activo { get; set; } = true;
    public ICollection<Producto> Productos { get; set; } = [];
}

/// <summary>inv.laboratorio</summary>
public class Laboratorio : EntidadControlada
{
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
    public ICollection<Producto> Productos { get; set; } = [];
}

/// <summary>inv.unidad_medida</summary>
public class UnidadMedida : EntidadControlada
{
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
    public ICollection<Producto> Productos { get; set; } = [];
}

/// <summary>inv.proveedor. Sin teléfonos, correos ni contactos personales.</summary>
public class Proveedor : EntidadControlada
{
    public string? Ruc { get; set; }
    public string RazonSocial { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
}

/// <summary>inv.almacen. El tipo y si cuenta como disponible se agregaron por DD31.</summary>
public class Almacen : EntidadControlada
{
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public TipoAlmacen Tipo { get; set; } = TipoAlmacen.Aprobados;
    public bool CuentaDisponible { get; set; } = true;
    public bool Activo { get; set; } = true;
}
