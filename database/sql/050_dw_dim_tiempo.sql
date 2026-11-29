-- =====================================================================================
-- SBI-PE · 050 · Carga de dw.dim_tiempo del 01/01/2024 al 31/12/2028 (DD08)
-- =====================================================================================
-- Un único INSERT … SELECT; las fechas que ya existen no se repiten.
INSERT dw.dim_tiempo (id_fecha, fecha, dia, mes, nombre_mes, trimestre, anio, dia_semana, nombre_dia, es_fin_de_semana)
SELECT c.id_fecha, c.fecha, c.dia, c.mes, c.nombre_mes, c.trimestre, c.anio, c.dia_semana, c.nombre_dia, c.es_fin_de_semana
FROM dw.fn_calendario('2024-01-01', '2028-12-31') c
WHERE NOT EXISTS (SELECT 1 FROM dw.dim_tiempo t WHERE t.id_fecha = c.id_fecha);
GO
