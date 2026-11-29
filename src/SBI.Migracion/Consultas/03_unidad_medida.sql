-- SBI-PE · Extracción de unidades de medida desde latgroup (solo lectura).
-- Destino: etl.stg_unidad_medida → inv.unidad_medida.
SELECT CAST(u.idumedida AS CHAR)                         AS clave_origen,
       UPPER(TRIM(u.abreviatura))                        AS codigo,
       REGEXP_REPLACE(TRIM(u.descripcion), ' {2,}', ' ') AS nombre,
       CASE WHEN u.anulado = 'N' THEN '1' ELSE '0' END   AS activo
FROM umedida u
