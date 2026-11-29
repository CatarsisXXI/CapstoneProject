-- SBI-PE · Extracción de laboratorios desde latgroup (solo lectura).
-- Destino: etl.stg_laboratorio → inv.laboratorio.
-- Solo los laboratorios usados por los productos de la compañía que se migran.
-- Parámetros: @compania (código de compañía, '004' = Pharma Elite), @tipos (tipos de ítem, '1,3,6').
SELECT CAST(l.idlaboratorio AS CHAR)                     AS clave_origen,
       REGEXP_REPLACE(TRIM(l.nombre), ' {2,}', ' ')      AS nombre,
       CASE WHEN l.anulado = 'N' THEN '1' ELSE '0' END   AS activo
FROM laboratorio l
WHERE l.idlaboratorio IN (
    SELECT p.idlaboratorio
    FROM productos p
    JOIN prodxcompania x ON x.idproducto = p.idproductos AND x.idcompania = @compania AND x.anulado = 'N'
    WHERE FIND_IN_SET(p.tipo, @tipos) > 0)
