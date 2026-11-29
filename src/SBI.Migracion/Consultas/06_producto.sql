-- SBI-PE · Extracción de productos desde latgroup (solo lectura).
-- Destino: etl.stg_producto → inv.producto.
-- Productos asignados a la compañía con tipo de ítem en @tipos (1 Producto, 3 Suministro, 6 Empaque).
-- Proveedor habitual: el de la orden de compra más reciente que incluye el producto.
-- Sin precio de venta, precio mínimo ni costos (el costo va en el lote).
-- Parámetros: @compania, @tipos.
SELECT CAST(p.idproductos AS CHAR)                         AS clave_origen,
       TRIM(p.codigo)                                      AS codigo,
       REGEXP_REPLACE(TRIM(p.descripcion), ' {2,}', ' ')   AS nombre,
       CASE WHEN c.idcategoria IS NOT NULL THEN CAST(c.idcategoria AS CHAR)
            ELSE CONCAT('TIPO-', CASE WHEN p.tipo IN (3, 6) THEN p.tipo ELSE 1 END) END AS clave_categoria,
       CAST(l.idlaboratorio AS CHAR)                       AS clave_laboratorio,
       CAST(p.idumedida AS CHAR)                           AS clave_unidad_medida,
       CAST(oc.idproveedor AS CHAR)                        AS clave_proveedor,
       NULLIF(REGEXP_REPLACE(TRIM(p.presentacion), ' {2,}', ' '), '') AS presentacion,
       NULL                                                AS concentracion,
       NULLIF(TRIM(p.rsanitario), '')                      AS registro_sanitario,
       NULLIF(REGEXP_REPLACE(TRIM(p.principio_activo), ' {2,}', ' '), '') AS principio_activo,
       CAST(p.stock_minimo AS CHAR)                        AS stock_minimo,
       NULL                                                AS stock_maximo,
       CASE WHEN p.anulado = 'N' THEN '1' ELSE '0' END     AS activo
FROM productos p
JOIN (SELECT DISTINCT idproducto FROM prodxcompania WHERE idcompania = @compania AND anulado = 'N') x
     ON x.idproducto = p.idproductos
LEFT JOIN categoria c ON c.idcategoria = p.idcategoria
LEFT JOIN laboratorio l ON l.idlaboratorio = p.idlaboratorio
LEFT JOIN (
    SELECT d.iditem, o.idproveedor,
           ROW_NUMBER() OVER (PARTITION BY d.iditem ORDER BY o.femision DESC, o.idnumero DESC) AS orden
    FROM ocomprad d
    JOIN ocomprac o ON o.idcompania = d.idcompania AND o.idtransaccion = d.idtransaccion AND o.idnumero = d.idnumero
    WHERE d.idcompania = @compania AND d.anulado = 'N' AND o.anulado = 'N' AND d.idtipoitem = 1
) oc ON oc.iditem = p.idproductos AND oc.orden = 1
WHERE FIND_IN_SET(p.tipo, @tipos) > 0
