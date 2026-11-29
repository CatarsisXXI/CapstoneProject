using static SBI.Dominio.Seguridad.Permisos;

namespace SBI.Dominio.Seguridad;

/// <summary>Perfil del sistema (rol de Identity) con su matriz de permisos por defecto.</summary>
public sealed record DefinicionPerfil(string Nombre, string Descripcion, int Orden, IReadOnlySet<string> PermisosPorDefecto);

/// <summary>Los seis perfiles de REQUISITOS §5.1 y la matriz por defecto de §5.2.</summary>
public static class Perfiles
{
    public const string Administrador = "Administrador";
    public const string JefeAlmacen = "Jefe de Almacén";
    public const string ResponsableCompras = "Responsable de Compras";
    public const string ResponsableVentas = "Responsable de Ventas";
    public const string GerenteOperaciones = "Gerente de Operaciones";
    public const string Consulta = "Consulta";

    public static IReadOnlyList<DefinicionPerfil> Todos { get; } =
    [
        new(Administrador, "Encargado de TI: usuarios, perfiles, parámetros, auditoría y todo lo demás", 1,
            Conjunto(Permisos.Todos.Select(p => p.Codigo).Where(c => !EsReporteInactivo(c)))),
        new(JefeAlmacen, "Responsable designado: mantenimiento de datos, cargas, conteos y reportes operativos", 2, Conjunto(
            PanelVer, StockVer, StockVerCostos,
            ProductosVer, ProductosCrear, ProductosEditar, ProductosEliminar,
            LotesVer, LotesCrear, LotesEditar, LotesAnular, LotesAjustarStock,
            CatalogosVer, CatalogosCrear, CatalogosEditar, CatalogosEliminar,
            CargasVer, CargasEjecutar, ConteosVer, ConteosRegistrar, ConteosCerrar,
            VerReporte("R01"), VerReporte("R02"), VerReporte("R03"), VerReporte("R04"), VerReporte("R05"), VerReporte("R06"),
            VerReporte("R09"), VerReporte("R10"), VerReporte("R11"), VerReporte("R12"))),
        new(ResponsableCompras, "Compras: consulta de stock, alertas, vencimientos, rotación y reposición con costos", 3, Conjunto(
            PanelVer, StockVer, StockVerCostos, ProductosVer, LotesVer, CatalogosVer,
            VerReporte("R01"), VerReporte("R02"), VerReporte("R03"), VerReporte("R04"),
            VerReporte("R09"), VerReporte("R10"), VerReporte("R11"))),
        new(ResponsableVentas, "Ventas: disponibilidad y vencimientos, sin costos", 4, Conjunto(
            PanelVer, StockVer, ProductosVer,
            VerReporte("R01"), VerReporte("R03"), VerReporte("R04"))),
        new(GerenteOperaciones, "Gerencia: consulta de todo, incluida la auditoría, sin modificar", 5, Conjunto(
            PanelVer, StockVer, StockVerCostos, ProductosVer, LotesVer, CatalogosVer, CargasVer, ConteosVer, AuditoriaVer,
            VerReporte("R01"), VerReporte("R02"), VerReporte("R03"), VerReporte("R04"), VerReporte("R05"), VerReporte("R06"),
            VerReporte("R07"), VerReporte("R09"), VerReporte("R10"), VerReporte("R11"), VerReporte("R12"))),
        new(Consulta, "Cualquier colaborador aprobado: panel, stock y disponibilidad, sin costos", 6, Conjunto(
            PanelVer, StockVer, VerReporte("R01"), VerReporte("R04")))
    ];

    public static DefinicionPerfil? Buscar(string nombre) => Todos.FirstOrDefault(p => p.Nombre == nombre);

    private static bool EsReporteInactivo(string permiso) =>
        Reportes.CatalogoReportes.Todos.Any(r => !r.Activo && r.Permiso == permiso);

    private static HashSet<string> Conjunto(params IEnumerable<string> codigos) => new(codigos);
}
