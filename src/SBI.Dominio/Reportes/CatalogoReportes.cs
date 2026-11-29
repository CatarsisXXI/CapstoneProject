using SBI.Dominio.Enumeraciones;

namespace SBI.Dominio.Reportes;

/// <summary>Definición de un reporte del catálogo (rpt.reporte), REQUISITOS §6.</summary>
public sealed record DefinicionReporte(
    string Codigo,
    string Nombre,
    string Descripcion,
    TipoReporte Tipo,
    string Ruta,
    byte Sprint,
    int Orden,
    bool Activo,
    string Historias)
{
    public string Permiso => Seguridad.Permisos.VerReporte(Codigo);
}

/// <summary>Catálogo de reportes que el inicializador siembra y actualiza en rpt.reporte.</summary>
public static class CatalogoReportes
{
    /// <summary>Código con el que el panel de inicio se registra en rpt.consulta para medir su tiempo de carga.</summary>
    public const string CodigoPanel = "PAN";

    public static IReadOnlyList<DefinicionReporte> Todos { get; } =
    [
        new("R01", "Stock consolidado", "Stock actual de todos los productos con filtros por categoría, proveedor, laboratorio, almacén, estado y fecha de corte.",
            TipoReporte.Operativo, "/Reportes/Stock", 1, 1, true, "HU01, HU11"),
        new("R02", "Productos bajo mínimo y sin stock", "Productos sin stock o por debajo del mínimo, ordenados del más crítico al menos crítico.",
            TipoReporte.Operativo, "/Reportes/BajoMinimo", 2, 2, true, "HU02"),
        new("R03", "Vencimientos", "Lotes vencidos y por vencer dentro del horizonte de días elegido.",
            TipoReporte.Operativo, "/Reportes/Vencimientos", 2, 3, true, "HU03"),
        new("R04", "Disponibilidad de productos", "Consulta rápida del stock disponible de un producto por código o nombre.",
            TipoReporte.Operativo, "/Reportes/Disponibilidad", 2, 4, true, "HU07"),
        new("R05", "Conteo físico y exactitud", "Diferencias entre el stock del sistema y el contado, y exactitud del inventario.",
            TipoReporte.DeControl, "/Reportes/Conteos", 2, 5, true, "HU14"),
        new("R06", "Historial de cargas", "Sincronizaciones con latgroup e importaciones de archivos con sus rechazos.",
            TipoReporte.DeControl, "/Reportes/Cargas", 1, 6, true, "HU13, HU21"),
        new("R07", "Auditoría de cambios", "Inserciones, modificaciones y eliminaciones con valores anteriores y nuevos.",
            TipoReporte.DeAdministracion, "/Reportes/Auditoria", 2, 7, true, "RNF10"),
        new("R08", "Usuarios y perfiles", "Usuarios con su perfil y estado de la cuenta.",
            TipoReporte.DeAdministracion, "/Reportes/Usuarios", 2, 8, true, "HU15, HU16"),
        new("R09", "Rotación de inventario", "Consumo, días de inventario y rotación (alta, media, baja o sin movimiento) de cada producto en el periodo elegido.",
            TipoReporte.DeGestion, "/Reportes/Rotacion", 3, 9, true, "HU04"),
        new("R10", "Sobreinventario", "Productos por encima del máximo, sin ventas en el periodo o con cobertura excesiva, con el valor inmovilizado.",
            TipoReporte.DeGestion, "/Reportes/Sobreinventario", 3, 10, true, "HU05"),
        new("R11", "Sugerencia de reposición", "Qué productos reponer y en qué cantidad, con el stock, el mínimo y el consumo promedio del periodo.",
            TipoReporte.DeGestion, "/Reportes/Reposicion", 3, 11, true, "HU06"),
        new("R12", "Tablero de indicadores de gestión", "Quiebres de stock del periodo, exactitud del inventario, sobreinventario, rotación, alertas y tiempo de los reportes en una sola pantalla.",
            TipoReporte.DeGestion, "/Reportes/Indicadores", 4, 12, true, "HU08, HU09, HU10")
    ];

    public static DefinicionReporte? Buscar(string codigo) => Todos.FirstOrDefault(r => r.Codigo == codigo);
}
