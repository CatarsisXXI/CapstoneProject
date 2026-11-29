-- SBI-PE · Extracción de proveedores desde latgroup (solo lectura).
-- Destino: etl.stg_proveedor → inv.proveedor.
-- Solo personas jurídicas (RUC que empieza con 20) que figuran como proveedor en una orden de compra
-- o en un movimiento de compra (MCO) de la compañía. Se excluyen las compañías del grupo (movimientos
-- internos). No se extraen teléfonos, correos, contactos ni datos de personas naturales.
-- Parámetros: @compania.
SELECT CAST(p.idpersonas AS CHAR)                        AS clave_origen,
       TRIM(p.numdocumento)                              AS ruc,
       REGEXP_REPLACE(TRIM(p.razonsocial), ' {2,}', ' ') AS razon_social,
       CASE WHEN p.anulado = 'N' THEN '1' ELSE '0' END   AS activo
FROM personas p
WHERE p.idtipdocumento = 3
  AND TRIM(p.numdocumento) LIKE '20%'
  AND TRIM(p.numdocumento) NOT IN (SELECT co.ruc FROM compania co)
  AND p.idpersonas IN (
        SELECT o.idproveedor FROM ocomprac o WHERE o.idcompania = @compania AND o.anulado = 'N'
        UNION
        SELECT c.idpersona FROM movicab c WHERE c.idcompania = @compania AND c.idtransaccion = 19 AND c.anulado = 'N')
