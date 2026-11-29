-- SBI-PE · Extracción de categorías desde latgroup (solo lectura).
-- Destino: etl.stg_categoria → inv.categoria.
-- Incluye las categorías de latgroup y tres categorías derivadas del tipo de ítem para los
-- productos que en latgroup no tienen categoría (idcategoria = 0). Propuesta de la Fase 1.
SELECT CAST(c.idcategoria AS CHAR)                                    AS clave_origen,
       REGEXP_REPLACE(TRIM(c.nombre), ' {2,}', ' ')                   AS nombre,
       NULLIF(REGEXP_REPLACE(TRIM(c.descripcion), ' {2,}', ' '), '')  AS descripcion,
       CASE WHEN c.anulado = 'N' THEN '1' ELSE '0' END                AS activo
FROM categoria c
UNION ALL
SELECT 'TIPO-1', 'Sin clasificar', 'Productos sin categoría en latgroup', '1'
UNION ALL
SELECT 'TIPO-3', 'Suministros', 'Suministros sin categoría en latgroup', '1'
UNION ALL
SELECT 'TIPO-6', 'Material de empaque', 'Empaques sin categoría en latgroup', '1'
