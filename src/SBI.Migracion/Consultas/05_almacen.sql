-- SBI-PE · Extracción de almacenes desde latgroup (solo lectura).
-- Destino: etl.stg_almacen → inv.almacen.
-- Almacenes asignados a la compañía. El tipo se deduce del nombre (APROBADOS, CUARENTENA, ...).
-- Parámetros: @compania.
SELECT CAST(a.idalmacen AS CHAR)                         AS clave_origen,
       CONCAT('ALM-', LPAD(a.idalmacen, 3, '0'))         AS codigo,
       REGEXP_REPLACE(TRIM(a.descripcion), ' {2,}', ' ') AS nombre,
       CASE WHEN a.descripcion LIKE '%APROBADOS%'     THEN 'APROBADOS'
            WHEN a.descripcion LIKE '%CUARENTENA%'    THEN 'CUARENTENA'
            WHEN a.descripcion LIKE '%CONTRAMUESTRA%' THEN 'CONTRAMUESTRA'
            WHEN a.descripcion LIKE '%DEVOLUCION%'    THEN 'DEVOLUCIONES'
            WHEN a.descripcion LIKE '%BAJAS%'
              OR a.descripcion LIKE '%RECHAZADOS%'    THEN 'BAJAS'
            ELSE 'OTRO' END                              AS tipo,
       CASE WHEN a.anulado = 'N' AND a.estado = 1 THEN '1' ELSE '0' END AS activo
FROM almacen a
JOIN almacenxcompania x ON x.idalmacen = a.idalmacen AND x.idcompania = @compania AND x.anulado = 'N'
