-- =====================================================================================
-- SBI-PE · 040 · Vistas del esquema dw (Power BI y reportes históricos)
-- =====================================================================================

-- Último corte agregado por producto. Las primeras columnas son las de la vista del Sprint 1
-- (codigo, nombre, categoria, laboratorio, unidad_medida, stock, stock_minimo, stock_maximo,
-- valor, vence_primero, lotes): el informe de Power BI solo cambia de base de datos.
CREATE OR ALTER VIEW dw.vw_stock_vigente
AS
WITH ultimo AS (SELECT MAX(id_corte) AS id_corte FROM dw.corte)
SELECT p.codigo,
       p.nombre,
       p.categoria,
       p.laboratorio,
       p.unidad_medida,
       CAST(ISNULL(SUM(h.cantidad), 0) AS decimal(18, 2))                  AS stock,
       MAX(h.stock_minimo)                                                AS stock_minimo,
       MAX(h.stock_maximo)                                                AS stock_maximo,
       CAST(ISNULL(SUM(h.valor), 0) AS decimal(18, 2))                     AS valor,
       MIN(CASE WHEN h.cantidad > 0 THEN h.fecha_vencimiento END)         AS vence_primero,
       COUNT(CASE WHEN h.cantidad > 0 THEN 1 END)                          AS lotes,
       CAST(ISNULL(SUM(h.cantidad_disponible), 0) AS decimal(18, 2))       AS stock_disponible,
       CAST(CASE WHEN ISNULL(SUM(h.cantidad_disponible), 0) <= 0 THEN N'Sin stock'
                 WHEN SUM(h.cantidad_disponible) < ISNULL(MAX(h.stock_minimo), 0) THEN N'Bajo mínimo'
                 WHEN MAX(h.stock_maximo) IS NOT NULL AND SUM(h.cantidad_disponible) > MAX(h.stock_maximo) THEN N'Sobreinventario'
                 ELSE N'Normal' END AS nvarchar(20))                       AS estado,
       p.id_producto,
       u.id_corte
FROM dw.dim_producto p
CROSS JOIN ultimo u
LEFT JOIN dw.hecho_inventario h ON h.id_producto = p.id_producto AND h.id_corte = u.id_corte
WHERE p.activo = 1
GROUP BY p.id_producto, p.codigo, p.nombre, p.categoria, p.laboratorio, p.unidad_medida, u.id_corte;
GO

-- Stock y valor por corte, fecha y producto.
CREATE OR ALTER VIEW dw.vw_historico_stock
AS
SELECT c.id_corte,
       c.fecha_hora,
       t.fecha,
       t.anio,
       t.mes,
       t.nombre_mes,
       p.id_producto,
       p.codigo,
       p.nombre,
       p.categoria,
       CAST(SUM(h.cantidad) AS decimal(18, 2))            AS stock,
       CAST(SUM(h.cantidad_disponible) AS decimal(18, 2)) AS stock_disponible,
       CAST(SUM(h.valor) AS decimal(18, 2))               AS valor
FROM dw.hecho_inventario h
JOIN dw.corte c        ON c.id_corte = h.id_corte
JOIN dw.dim_tiempo t   ON t.id_fecha = c.id_fecha
JOIN dw.dim_producto p ON p.id_producto = h.id_producto
GROUP BY c.id_corte, c.fecha_hora, t.fecha, t.anio, t.mes, t.nombre_mes, p.id_producto, p.codigo, p.nombre, p.categoria;
GO

-- Exactitud por conteo cerrado: [1 − Σ|contado − sistema| / Σ contado] × 100 (REQUISITOS §7.7).
CREATE OR ALTER VIEW dw.vw_exactitud_conteo
AS
SELECT h.id_conteo,
       t.fecha,
       a.id_almacen,
       a.nombre                                                         AS almacen,
       COUNT(*)                                                         AS lotes_contados,
       SUM(CASE WHEN h.cantidad_contada <> h.stock_sistema THEN 1 ELSE 0 END) AS lotes_con_diferencia,
       CAST(SUM(h.stock_sistema) AS decimal(18, 2))                     AS total_sistema,
       CAST(SUM(h.cantidad_contada) AS decimal(18, 2))                  AS total_contado,
       CAST(SUM(h.diferencia_absoluta) AS decimal(18, 2))               AS diferencia_absoluta,
       CAST(CASE WHEN SUM(h.cantidad_contada) = 0 THEN NULL
                 ELSE ROUND((1 - SUM(h.diferencia_absoluta) / SUM(h.cantidad_contada)) * 100, 2) END AS decimal(9, 2)) AS exactitud
FROM dw.hecho_conteo h
JOIN dw.dim_tiempo t  ON t.id_fecha = h.id_fecha
JOIN dw.dim_almacen a ON a.id_almacen = h.id_almacen
GROUP BY h.id_conteo, t.fecha, a.id_almacen, a.nombre;
GO
