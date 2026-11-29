-- =====================================================================================
-- SBI-PE · 010 · Vistas y funciones del esquema inv (datos vigentes)
-- =====================================================================================
-- inv.vw_stock_lote      una fila por registro de stock de un lote activo (lote × almacén)
-- inv.fn_stock_producto  una fila por producto activo; @id_almacen NULL = todos los almacenes
-- inv.vw_stock_producto  inv.fn_stock_producto(NULL)
--
-- Reglas (REQUISITOS §7.2 y §7.4, DD26, DD31):
--   * stock total      = suma de los lotes activos
--   * stock disponible = sin lotes vencidos y solo en almacenes activos que cuentan como disponibles
--   * estado           = Sin stock (<= 0) · Bajo mínimo (< mínimo) · Sobreinventario (> máximo
--                        definido) · Normal. Idéntico a SBI.Dominio.Reglas.ReglasStock.Estado.
--   * vencimiento      = Vencido (< hoy) · Por vencer (0 a DiasAlertaVencimiento días) · Vigente
-- =====================================================================================

CREATE OR ALTER VIEW inv.vw_stock_lote
AS
SELECT s.id                                  AS id_stock,
       l.id                                  AS id_lote,
       p.id                                  AS id_producto,
       p.codigo                              AS codigo_producto,
       p.nombre                              AS nombre_producto,
       p.activo                              AS producto_activo,
       p.id_categoria,
       c.nombre                              AS categoria,
       p.id_laboratorio,
       lab.nombre                            AS laboratorio,
       p.id_unidad_medida,
       u.codigo                              AS unidad_medida,
       COALESCE(l.id_proveedor, p.id_proveedor) AS id_proveedor,
       pr.razon_social                       AS proveedor,
       a.id                                  AS id_almacen,
       a.codigo                              AS codigo_almacen,
       a.nombre                              AS almacen,
       a.tipo                                AS tipo_almacen,
       CAST(CASE WHEN a.activo = 1 AND a.cuenta_disponible = 1 THEN 1 ELSE 0 END AS bit) AS almacen_disponible,
       l.numero_lote,
       l.fecha_fabricacion,
       l.fecha_vencimiento,
       DATEDIFF(DAY, h.hoy, l.fecha_vencimiento) AS dias_restantes,
       CAST(CASE WHEN l.fecha_vencimiento IS NULL THEN N'Vigente'
                 WHEN l.fecha_vencimiento < h.hoy THEN N'Vencido'
                 WHEN DATEDIFF(DAY, h.hoy, l.fecha_vencimiento) <= h.horizonte THEN N'Por vencer'
                 ELSE N'Vigente' END AS nvarchar(15)) AS estado_vencimiento,
       s.cantidad,
       CAST(CASE WHEN (l.fecha_vencimiento IS NULL OR l.fecha_vencimiento >= h.hoy)
                  AND a.activo = 1 AND a.cuenta_disponible = 1
                 THEN s.cantidad ELSE 0 END AS decimal(18, 2)) AS cantidad_disponible,
       l.costo_unitario,
       CAST(s.cantidad * l.costo_unitario AS decimal(18, 2)) AS valor,
       l.origen,
       s.fecha_actualizacion
FROM inv.stock s
JOIN inv.lote l           ON l.id = s.id_lote AND l.estado = 'Activo'
JOIN inv.producto p       ON p.id = l.id_producto
JOIN inv.categoria c      ON c.id = p.id_categoria
JOIN inv.unidad_medida u  ON u.id = p.id_unidad_medida
JOIN inv.almacen a        ON a.id = s.id_almacen
LEFT JOIN inv.laboratorio lab ON lab.id = p.id_laboratorio
LEFT JOIN inv.proveedor pr    ON pr.id = COALESCE(l.id_proveedor, p.id_proveedor)
CROSS JOIN (SELECT CAST(GETDATE() AS date) AS hoy,
                   ISNULL((SELECT TRY_CAST(valor AS int) FROM seg.parametro WHERE clave = N'DiasAlertaVencimiento'), 90) AS horizonte) h;
GO

CREATE OR ALTER FUNCTION inv.fn_stock_producto(@id_almacen int)
RETURNS TABLE
AS
RETURN
SELECT p.id                                   AS id_producto,
       p.codigo,
       p.nombre,
       p.id_categoria,
       c.nombre                               AS categoria,
       p.id_laboratorio,
       lab.nombre                             AS laboratorio,
       p.id_unidad_medida,
       u.codigo                               AS unidad_medida,
       u.nombre                               AS nombre_unidad_medida,
       p.id_proveedor,
       pr.razon_social                        AS proveedor,
       p.presentacion,
       p.principio_activo,
       p.stock_minimo,
       p.stock_maximo,
       p.origen,
       CAST(ISNULL(x.stock_total, 0) AS decimal(18, 2))      AS stock_total,
       CAST(ISNULL(x.stock_disponible, 0) AS decimal(18, 2)) AS stock_disponible,
       CAST(ISNULL(x.valor_total, 0) AS decimal(18, 2))      AS valor_total,
       CAST(ISNULL(x.valor_disponible, 0) AS decimal(18, 2)) AS valor_disponible,
       CAST(CASE WHEN ISNULL(x.stock_disponible, 0) <= 0 THEN N'Sin stock'
                 WHEN x.stock_disponible < p.stock_minimo THEN N'Bajo mínimo'
                 WHEN p.stock_maximo IS NOT NULL AND x.stock_disponible > p.stock_maximo THEN N'Sobreinventario'
                 ELSE N'Normal' END AS nvarchar(20)) AS estado,
       x.vence_primero,
       ISNULL(x.lotes, 0)                     AS lotes
FROM inv.producto p
JOIN inv.categoria c          ON c.id = p.id_categoria
JOIN inv.unidad_medida u      ON u.id = p.id_unidad_medida
LEFT JOIN inv.laboratorio lab ON lab.id = p.id_laboratorio
LEFT JOIN inv.proveedor pr    ON pr.id = p.id_proveedor
OUTER APPLY (
    SELECT SUM(v.cantidad)                                               AS stock_total,
           SUM(v.cantidad_disponible)                                    AS stock_disponible,
           SUM(v.valor)                                                  AS valor_total,
           SUM(CAST(v.cantidad_disponible * v.costo_unitario AS decimal(18, 2))) AS valor_disponible,
           MIN(CASE WHEN v.cantidad > 0 THEN v.fecha_vencimiento END)    AS vence_primero,
           COUNT(DISTINCT CASE WHEN v.cantidad > 0 THEN v.id_lote END)   AS lotes
    FROM inv.vw_stock_lote v
    WHERE v.id_producto = p.id
      AND (@id_almacen IS NULL OR v.id_almacen = @id_almacen)
) x
WHERE p.activo = 1;
GO

CREATE OR ALTER VIEW inv.vw_stock_producto
AS
SELECT * FROM inv.fn_stock_producto(NULL);
GO
