-- SBI-PE · Extracción de lotes desde latgroup (solo lectura).
-- Destino: etl.stg_lote → inv.lote.
-- Lotes con registro de stock en la compañía (karprxla). latgroup no guarda fecha de fabricación.
-- Costo unitario, en este orden:
--   1. COMPRA: costo de compra del lote, promedio ponderado de movicomp en los ingresos del lote;
--   2. PROMEDIO: costo promedio del producto en el último mes cerrado de kardexvsaldo;
--   3. PRODUCTO: precio de compra registrado en el producto (productos.pcompra);
--   4. SIN_COSTO: 0, que la validación informa como advertencia.
-- Proveedor del lote: el del primer movimiento de compra (MCO) externo del lote, si existe.
-- Parámetros: @compania, @tipos.
SELECT CAST(l.idlote AS CHAR)                              AS clave_origen,
       CAST(l.idproducto AS CHAR)                          AS clave_producto,
       TRIM(l.loterefe)                                    AS numero_lote,
       NULL                                                AS fecha_fabricacion,
       DATE_FORMAT(l.fechavencimiento, '%Y-%m-%d')         AS fecha_vencimiento,
       CAST(pl.idpersona AS CHAR)                          AS clave_proveedor,
       CAST(ROUND(COALESCE(cc.costo, ks.precio, NULLIF(p.pcompra, 0), 0), 4) AS CHAR) AS costo_unitario,
       CASE WHEN cc.costo IS NOT NULL THEN 'COMPRA'
            WHEN ks.precio IS NOT NULL THEN 'PROMEDIO'
            WHEN p.pcompra > 0 THEN 'PRODUCTO'
            ELSE 'SIN_COSTO' END                           AS fuente_costo,
       CASE WHEN l.anulado = 'N' THEN 'Activo' ELSE 'Anulado' END AS estado
FROM lotes l
JOIN (SELECT DISTINCT idlote FROM karprxla WHERE idcompania = @compania) k ON k.idlote = l.idlote
JOIN productos p ON p.idproductos = l.idproducto
LEFT JOIN (
    SELECT d.idlote, SUM(m.costo * d.cantidad) / NULLIF(SUM(d.cantidad), 0) AS costo
    FROM movidxl d
    JOIN movicomp m ON m.idcompania1 = d.idcompania AND m.idtransaccion1 = d.idtransaccion
                   AND m.idnumero1 = d.idnumero AND m.nitem = d.nitemproducto AND m.iditem = d.idproducto
    WHERE d.idcompania = @compania AND d.anulado = 'N' AND m.anulado = 'N' AND m.costo > 0
    GROUP BY d.idlote
) cc ON cc.idlote = l.idlote
LEFT JOIN (
    SELECT s.idproducto, s.precio
    FROM kardexvsaldo s
    JOIN (SELECT idproducto, MAX(anho * 100 + mes) AS periodo
          FROM kardexvsaldo
          WHERE idcompania = @compania AND anulado = 'N' AND cerrado = 'S' AND precio > 0
          GROUP BY idproducto) u ON u.idproducto = s.idproducto AND s.anho * 100 + s.mes = u.periodo
    WHERE s.idcompania = @compania AND s.anulado = 'N' AND s.cerrado = 'S' AND s.precio > 0
) ks ON ks.idproducto = l.idproducto
LEFT JOIN (
    SELECT d.idlote, c.idpersona,
           ROW_NUMBER() OVER (PARTITION BY d.idlote ORDER BY c.fecha, c.idnumero) AS orden
    FROM movidxl d
    JOIN movicab c ON c.idcompania = d.idcompania AND c.idtransaccion = d.idtransaccion AND c.idnumero = d.idnumero
    JOIN personas pe ON pe.idpersonas = c.idpersona
    WHERE d.idcompania = @compania AND d.idtransaccion = 19 AND c.anulado = 'N' AND d.anulado = 'N'
      AND pe.idtipdocumento = 3 AND TRIM(pe.numdocumento) LIKE '20%'
      AND TRIM(pe.numdocumento) NOT IN (SELECT co.ruc FROM compania co)
) pl ON pl.idlote = l.idlote AND pl.orden = 1
WHERE FIND_IN_SET(p.tipo, @tipos) > 0
  AND EXISTS (SELECT 1 FROM prodxcompania x WHERE x.idproducto = p.idproductos AND x.idcompania = @compania AND x.anulado = 'N')
