namespace SBI.Dominio.Seguridad;

/// <summary>Definición de un permiso para la matriz de permisos (HU20).</summary>
public sealed record DefinicionPermiso(string Codigo, string Modulo, string Descripcion);

/// <summary>
/// Códigos de permiso (REQUISITOS §5.2). Se guardan como claims de rol con tipo <see cref="TipoClaim"/>
/// y se exigen con la política «Permiso:&lt;código&gt;» en cada acción del servidor.
/// </summary>
public static class Permisos
{
    public const string TipoClaim = "permiso";
    public const string PrefijoPolitica = "Permiso:";

    public const string PanelVer = "Panel.Ver";
    public const string StockVer = "Stock.Ver";
    public const string StockVerCostos = "Stock.VerCostos";

    public const string ProductosVer = "Productos.Ver";
    public const string ProductosCrear = "Productos.Crear";
    public const string ProductosEditar = "Productos.Editar";
    public const string ProductosEliminar = "Productos.Eliminar";

    public const string LotesVer = "Lotes.Ver";
    public const string LotesCrear = "Lotes.Crear";
    public const string LotesEditar = "Lotes.Editar";
    public const string LotesAnular = "Lotes.Anular";
    public const string LotesAjustarStock = "Lotes.AjustarStock";

    public const string CatalogosVer = "Catalogos.Ver";
    public const string CatalogosCrear = "Catalogos.Crear";
    public const string CatalogosEditar = "Catalogos.Editar";
    public const string CatalogosEliminar = "Catalogos.Eliminar";

    public const string CargasVer = "Cargas.Ver";
    public const string CargasEjecutar = "Cargas.Ejecutar";

    public const string ConteosVer = "Conteos.Ver";
    public const string ConteosRegistrar = "Conteos.Registrar";
    public const string ConteosCerrar = "Conteos.Cerrar";

    public const string UsuariosVer = "Usuarios.Ver";
    public const string UsuariosCrear = "Usuarios.Crear";
    public const string UsuariosEditar = "Usuarios.Editar";
    public const string UsuariosAprobar = "Usuarios.Aprobar";
    public const string UsuariosEliminar = "Usuarios.Eliminar";
    public const string PerfilesGestionar = "Perfiles.Gestionar";
    public const string ParametrosGestionar = "Parametros.Gestionar";
    public const string AuditoriaVer = "Auditoria.Ver";

    /// <summary>Permiso de lectura de un reporte: «Reportes.R01.Ver».</summary>
    public static string VerReporte(string codigoReporte) => $"Reportes.{codigoReporte}.Ver";

    /// <summary>Permisos que el perfil Administrador conserva siempre (la matriz no permite quitárselos).</summary>
    public static readonly IReadOnlySet<string> ProtegidosAdministrador = new HashSet<string>
    {
        UsuariosVer, UsuariosCrear, UsuariosEditar, UsuariosAprobar, UsuariosEliminar, PerfilesGestionar
    };

    /// <summary>Todos los permisos agrupados por módulo, incluidos los de los reportes del catálogo.</summary>
    public static IReadOnlyList<DefinicionPermiso> Todos { get; } = Construir();

    private static List<DefinicionPermiso> Construir()
    {
        var lista = new List<DefinicionPermiso>
        {
            new(PanelVer, "General", "Ver el panel de inicio"),
            new(StockVer, "General", "Consultar el stock"),
            new(StockVerCostos, "General", "Ver costos y valores en soles"),
            new(ProductosVer, "Productos", "Consultar productos"),
            new(ProductosCrear, "Productos", "Registrar productos"),
            new(ProductosEditar, "Productos", "Modificar productos"),
            new(ProductosEliminar, "Productos", "Eliminar o desactivar productos"),
            new(LotesVer, "Lotes", "Consultar lotes y su stock"),
            new(LotesCrear, "Lotes", "Registrar lotes"),
            new(LotesEditar, "Lotes", "Modificar lotes"),
            new(LotesAnular, "Lotes", "Anular o eliminar lotes"),
            new(LotesAjustarStock, "Lotes", "Ajustar el stock de lotes registrados en el SBI"),
            new(CatalogosVer, "Catálogos", "Consultar catálogos"),
            new(CatalogosCrear, "Catálogos", "Registrar elementos de catálogo"),
            new(CatalogosEditar, "Catálogos", "Modificar elementos de catálogo"),
            new(CatalogosEliminar, "Catálogos", "Eliminar o desactivar elementos de catálogo"),
            new(CargasVer, "Cargas", "Consultar las cargas de datos"),
            new(CargasEjecutar, "Cargas", "Sincronizar con latgroup e importar archivos"),
            new(ConteosVer, "Conteos", "Consultar los conteos físicos"),
            new(ConteosRegistrar, "Conteos", "Abrir conteos y registrar cantidades"),
            new(ConteosCerrar, "Conteos", "Cerrar conteos físicos"),
            new(UsuariosVer, "Administración", "Consultar usuarios"),
            new(UsuariosCrear, "Administración", "Registrar usuarios"),
            new(UsuariosEditar, "Administración", "Modificar usuarios"),
            new(UsuariosAprobar, "Administración", "Aprobar o rechazar solicitudes de cuenta"),
            new(UsuariosEliminar, "Administración", "Eliminar o desactivar usuarios"),
            new(PerfilesGestionar, "Administración", "Editar la matriz de permisos"),
            new(ParametrosGestionar, "Administración", "Editar los parámetros del sistema"),
            new(AuditoriaVer, "Administración", "Consultar la auditoría de cambios")
        };
        lista.AddRange(Reportes.CatalogoReportes.Todos.Select(r =>
            new DefinicionPermiso(r.Permiso, "Reportes", $"{r.Codigo} {r.Nombre}")));
        return lista;
    }
}
