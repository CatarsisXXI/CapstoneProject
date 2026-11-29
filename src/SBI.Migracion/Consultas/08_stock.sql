-- SBI-PE · Extracción del stock por lote y almacén desde latgroup (solo lectura).
-- Destino: etl.stg_stock → inv.stock.
-- Fuente de verdad: karprxla (compañía, almacén, producto, lote). Coincide con el kardex
-- recalculado desde movidxl en 1510 de 1511 combinaciones (análisis de la Fase 1).
-- Se omiten las filas con almacén 0 (no existe en la tabla almacen; todas con stock 0).
-- Parámetros: @compania, @tipos.
SELECT CONCAT(k.idlote, '-', k.idalmacen)                  AS clave_origen,
       CAST(k.idlote AS CHAR)                              AS clave_lote,
       CAST(k.idalmacen AS CHAR)                           AS clave_almacen,
       CAST(k.stock AS CHAR)                               AS cantidad
FROM karprxla k
JOIN almacen a ON a.idalmacen = k.idalmacen
JOIN lotes l ON l.idlote = k.idlote
JOIN productos p ON p.idproductos = k.idproducto
WHERE k.idcompania = @compania
  AND FIND_IN_SET(p.tipo, @tipos) > 0
  AND EXISTS (SELECT 1 FROM prodxcompania x WHERE x.idproducto = p.idproductos AND x.idcompania = @compania AND x.anulado = 'N')
