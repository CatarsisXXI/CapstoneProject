-- SBI-PE · Extracción de movimientos desde latgroup (solo lectura), para la rotación del Sprint 3.
-- Destino: etl.stg_movimiento → inv.movimiento.
-- Agregados por día, lote, almacén y tipo de transacción. Sin cliente, persona ni número de
-- documento: documento_referencia guarda solo el código de la transacción (MSV venta, MDC
-- devolución de cliente, NIN nota de ingreso, NS nota de salida, MCO compra, GRA guía).
-- Parámetros: @compania, @tipos, @desde (fecha inicial, AAAA-MM-DD).
SELECT CONCAT(DATE_FORMAT(c.fecha, '%Y%m%d'), '-', d.idlote, '-', d.idalmacen, '-', t.codigo) AS clave_origen,
       DATE_FORMAT(c.fecha, '%Y-%m-%d')                    AS fecha,
       CAST(d.idlote AS CHAR)                              AS clave_lote,
       CAST(d.idalmacen AS CHAR)                           AS clave_almacen,
       CASE t.signo WHEN 'S' THEN 'INGRESO' ELSE 'SALIDA' END AS tipo,
       CAST(SUM(d.cantidad) AS CHAR)                       AS cantidad,
       t.codigo                                            AS documento_referencia
FROM movidxl d
JOIN movicab c ON c.idcompania = d.idcompania AND c.idtransaccion = d.idtransaccion AND c.idnumero = d.idnumero
JOIN transaccion t ON t.idtransaccion = d.idtransaccion
JOIN productos p ON p.idproductos = d.idproducto
WHERE d.idcompania = @compania
  AND c.anulado = 'N' AND d.anulado = 'N'
  AND t.signo IN ('S', 'R')
  AND c.fecha >= @desde
  AND FIND_IN_SET(p.tipo, @tipos) > 0
GROUP BY c.fecha, d.idlote, d.idalmacen, t.codigo, t.signo
HAVING SUM(d.cantidad) > 0
