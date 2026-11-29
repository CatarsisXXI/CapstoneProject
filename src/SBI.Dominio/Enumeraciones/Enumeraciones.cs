using SBI.Dominio.Comun;

namespace SBI.Dominio.Enumeraciones;

/// <summary>Estado de la cuenta de un usuario (seg.usuario.estado, tinyint).</summary>
public enum EstadoUsuario : byte
{
    Pendiente = 1,
    Activo = 2,
    Rechazado = 3,
    Inactivo = 4
}

/// <summary>Estado de un lote (inv.lote.estado).</summary>
public enum EstadoLote
{
    [CodigoBd("Activo")] Activo,
    [CodigoBd("Anulado")] Anulado
}

/// <summary>Origen de un registro operativo (DD17).</summary>
public enum OrigenDato
{
    [CodigoBd("LATGROUP", "latgroup")] Latgroup,
    [CodigoBd("ARCHIVO", "Archivo")] Archivo,
    [CodigoBd("SBI", "SBI")] Sbi
}

/// <summary>Tipo de movimiento de inventario (inv.movimiento.tipo).</summary>
public enum TipoMovimiento
{
    [CodigoBd("INGRESO", "Ingreso")] Ingreso,
    [CodigoBd("SALIDA", "Salida")] Salida,
    [CodigoBd("AJUSTE_POSITIVO", "Ajuste positivo")] AjustePositivo,
    [CodigoBd("AJUSTE_NEGATIVO", "Ajuste negativo")] AjusteNegativo,
    [CodigoBd("SINCRONIZACION", "Sincronización")] Sincronizacion
}

/// <summary>Tipo de carga de datos (etl.carga.tipo).</summary>
public enum TipoCarga
{
    [CodigoBd("MIGRACION_COMPLETA", "Migración completa")] MigracionCompleta,
    [CodigoBd("SINCRONIZACION", "Sincronización")] Sincronizacion,
    [CodigoBd("ARCHIVO", "Archivo")] Archivo
}

/// <summary>Estado de una carga de datos (etl.carga.estado).</summary>
public enum EstadoCarga
{
    [CodigoBd("En proceso")] EnProceso,
    [CodigoBd("Completada")] Completada,
    [CodigoBd("Fallida")] Fallida,
    [CodigoBd("Simulada")] Simulada
}

/// <summary>Severidad de una observación de carga (etl.rechazo.severidad).</summary>
public enum Severidad
{
    [CodigoBd("Rechazo")] Rechazo,
    [CodigoBd("Advertencia")] Advertencia
}

/// <summary>Estado de un conteo físico (inv.conteo.estado).</summary>
public enum EstadoConteo
{
    [CodigoBd("Abierto")] Abierto,
    [CodigoBd("Cerrado")] Cerrado
}

/// <summary>Tipo de almacén (DD31). Solo APROBADOS y OTRO cuentan como disponibles por defecto.</summary>
public enum TipoAlmacen
{
    [CodigoBd("APROBADOS", "Aprobados")] Aprobados,
    [CodigoBd("CUARENTENA", "Cuarentena")] Cuarentena,
    [CodigoBd("CONTRAMUESTRA", "Contramuestra")] Contramuestra,
    [CodigoBd("DEVOLUCIONES", "Devoluciones")] Devoluciones,
    [CodigoBd("BAJAS", "Bajas y rechazados")] Bajas,
    [CodigoBd("OTRO", "Otro")] Otro
}

/// <summary>Estado del stock de un producto (REQUISITOS §7.2).</summary>
public enum EstadoStock
{
    [CodigoBd("Sin stock")] SinStock,
    [CodigoBd("Bajo mínimo")] BajoMinimo,
    [CodigoBd("Normal")] Normal,
    [CodigoBd("Sobreinventario")] Sobreinventario
}

/// <summary>Estado de vencimiento de un lote (REQUISITOS §7.4).</summary>
public enum EstadoVencimiento
{
    [CodigoBd("Vencido")] Vencido,
    [CodigoBd("Por vencer")] PorVencer,
    [CodigoBd("Vigente")] Vigente
}

/// <summary>Tipo de reporte del centro de reportes (rpt.reporte.tipo).</summary>
public enum TipoReporte
{
    [CodigoBd("Operativo")] Operativo,
    [CodigoBd("De control")] DeControl,
    [CodigoBd("De administración")] DeAdministracion,
    [CodigoBd("De gestión")] DeGestion
}

/// <summary>Acción registrada en la auditoría (seg.auditoria.accion).</summary>
public enum AccionAuditoria
{
    Insertar,
    Modificar,
    Eliminar,
    Desactivar,
    Anular,
    Aprobar,
    Rechazar,
    CambiarPermisos,
    InicioSesion,
    IntentoFallido,
    Bloqueo
}

/// <summary>Clase de rotación de un producto según sus días de inventario (HU04, DD45).</summary>
public enum ClaseRotacion
{
    [CodigoBd("Alta", "Alta rotación")] Alta,
    [CodigoBd("Media", "Rotación media")] Media,
    [CodigoBd("Baja", "Baja rotación")] Baja,
    [CodigoBd("SinMovimiento", "Sin movimiento")] SinMovimiento
}

/// <summary>Motivo por el que un producto está en sobreinventario (HU05, DD46).</summary>
public enum MotivoSobreinventario
{
    [CodigoBd("SobreMaximo", "Sobre el máximo")] SobreMaximo,
    [CodigoBd("SinVentas", "Sin ventas en el periodo")] SinVentas,
    [CodigoBd("CoberturaExcesiva", "Cobertura excesiva")] CoberturaExcesiva
}
