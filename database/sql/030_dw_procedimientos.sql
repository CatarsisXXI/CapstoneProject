-- =====================================================================================
-- SBI-PE · 030 · Esquema dw: calendario, dimensiones, cortes y conteos
-- =====================================================================================

-- Filas de calendario entre dos fechas (lunes = 1). Nombres en español sin depender del idioma
-- de la sesión.
CREATE OR ALTER FUNCTION dw.fn_calendario(@desde date, @hasta date)
RETURNS TABLE
AS
RETURN
WITH n AS (
    SELECT TOP (DATEDIFF(DAY, @desde, @hasta) + 1)
           ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS i
    FROM sys.all_objects a CROSS JOIN sys.all_objects b),
f AS (SELECT DATEADD(DAY, i, @desde) AS fecha FROM n)
SELECT CONVERT(int, CONVERT(char(8), f.fecha, 112))                    AS id_fecha,
       f.fecha,
       CAST(DAY(f.fecha) AS tinyint)                                   AS dia,
       CAST(MONTH(f.fecha) AS tinyint)                                 AS mes,
       CAST(CHOOSE(MONTH(f.fecha), N'Enero', N'Febrero', N'Marzo', N'Abril', N'Mayo', N'Junio', N'Julio',
                   N'Agosto', N'Septiembre', N'Octubre', N'Noviembre', N'Diciembre') AS nvarchar(15)) AS nombre_mes,
       CAST((MONTH(f.fecha) + 2) / 3 AS tinyint)                       AS trimestre,
       CAST(YEAR(f.fecha) AS smallint)                                 AS anio,
       CAST(DATEDIFF(DAY, '19000101', f.fecha) % 7 + 1 AS tinyint)     AS dia_semana,
       CAST(CHOOSE(DATEDIFF(DAY, '19000101', f.fecha) % 7 + 1, N'Lunes', N'Martes', N'Miércoles', N'Jueves',
                   N'Viernes', N'Sábado', N'Domingo') AS nvarchar(15)) AS nombre_dia,
       CAST(CASE WHEN DATEDIFF(DAY, '19000101', f.fecha) % 7 >= 5 THEN 1 ELSE 0 END AS bit) AS es_fin_de_semana
FROM f;
GO

-- Dimensiones tipo 1 desde los datos vigentes de inv.
CREATE OR ALTER PROCEDURE dw.usp_actualizar_dimensiones
AS
BEGIN
    SET NOCOUNT ON;

    MERGE dw.dim_producto AS t
    USING (SELECT p.id, p.codigo, p.nombre, c.nombre AS categoria, l.nombre AS laboratorio, u.nombre AS unidad_medida,
                  p.presentacion, p.activo
           FROM inv.producto p
           JOIN inv.categoria c ON c.id = p.id_categoria
           JOIN inv.unidad_medida u ON u.id = p.id_unidad_medida
           LEFT JOIN inv.laboratorio l ON l.id = p.id_laboratorio) AS s
    ON t.id_producto = s.id
    WHEN MATCHED AND EXISTS (SELECT t.codigo, t.nombre, t.categoria, t.laboratorio, t.unidad_medida, t.presentacion, t.activo
                             EXCEPT SELECT s.codigo, s.nombre, s.categoria, s.laboratorio, s.unidad_medida, s.presentacion, s.activo) THEN
        UPDATE SET codigo = s.codigo, nombre = s.nombre, categoria = s.categoria, laboratorio = s.laboratorio,
                   unidad_medida = s.unidad_medida, presentacion = s.presentacion, activo = s.activo
    WHEN NOT MATCHED BY TARGET THEN
        INSERT (id_producto, codigo, nombre, categoria, laboratorio, unidad_medida, presentacion, activo)
        VALUES (s.id, s.codigo, s.nombre, s.categoria, s.laboratorio, s.unidad_medida, s.presentacion, s.activo);

    MERGE dw.dim_almacen AS t
    USING (SELECT id, codigo, nombre, tipo FROM inv.almacen) AS s
    ON t.id_almacen = s.id
    WHEN MATCHED AND EXISTS (SELECT t.codigo, t.nombre, t.tipo EXCEPT SELECT s.codigo, s.nombre, s.tipo) THEN
        UPDATE SET codigo = s.codigo, nombre = s.nombre, tipo = s.tipo
    WHEN NOT MATCHED BY TARGET THEN
        INSERT (id_almacen, codigo, nombre, tipo) VALUES (s.id, s.codigo, s.nombre, s.tipo);

    MERGE dw.dim_proveedor AS t
    USING (SELECT id, ruc, razon_social FROM inv.proveedor) AS s
    ON t.id_proveedor = s.id
    WHEN MATCHED AND EXISTS (SELECT t.ruc, t.razon_social EXCEPT SELECT s.ruc, s.razon_social) THEN
        UPDATE SET ruc = s.ruc, razon_social = s.razon_social
    WHEN NOT MATCHED BY TARGET THEN
        INSERT (id_proveedor, ruc, razon_social) VALUES (s.id, s.ruc, s.razon_social);
END
GO

-- Corte: copia el estado vigente de inv al esquema estrella con un nuevo id_corte (DD22).
-- @origen: Carga (tras una carga correcta), Manual o Programado. Devuelve el id_corte.
CREATE OR ALTER PROCEDURE dw.usp_generar_corte
    @id_carga int = NULL,
    @origen varchar(10) = 'Carga',
    @usuario nvarchar(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @ahora datetime2(0) = SYSDATETIME();
    DECLARE @hoy date = CAST(@ahora AS date);
    DECLARE @id_fecha int = CONVERT(int, CONVERT(char(8), @hoy, 112));
    DECLARE @id_corte int;

    BEGIN TRANSACTION;

    INSERT dw.dim_tiempo (id_fecha, fecha, dia, mes, nombre_mes, trimestre, anio, dia_semana, nombre_dia, es_fin_de_semana)
    SELECT c.* FROM dw.fn_calendario(@hoy, @hoy) c
    WHERE NOT EXISTS (SELECT 1 FROM dw.dim_tiempo t WHERE t.id_fecha = c.id_fecha);

    EXEC dw.usp_actualizar_dimensiones;

    INSERT dw.corte (fecha_hora, id_fecha, id_carga, origen, usuario)
    VALUES (@ahora, @id_fecha, @id_carga, @origen, @usuario);
    SET @id_corte = SCOPE_IDENTITY();

    INSERT dw.hecho_inventario (id_corte, id_fecha, id_producto, id_almacen, id_proveedor, numero_lote, fecha_vencimiento,
                                estado_vencimiento, cantidad, cantidad_disponible, stock_minimo, stock_maximo, costo_unitario, valor)
    SELECT @id_corte, @id_fecha, v.id_producto, v.id_almacen, v.id_proveedor, v.numero_lote, v.fecha_vencimiento,
           v.estado_vencimiento, v.cantidad, v.cantidad_disponible, p.stock_minimo, p.stock_maximo, v.costo_unitario, v.valor
    FROM inv.vw_stock_lote v
    JOIN inv.producto p ON p.id = v.id_producto;

    COMMIT TRANSACTION;

    SELECT @id_corte AS id_corte;
END
GO

-- Al cerrar un conteo, copia su detalle contado a dw.hecho_conteo. Idempotente.
CREATE OR ALTER PROCEDURE dw.usp_registrar_conteo
    @id_conteo int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM inv.conteo WHERE id = @id_conteo AND estado = 'Cerrado')
        THROW 50010, N'El conteo no existe o todavía no está cerrado.', 1;
    IF EXISTS (SELECT 1 FROM dw.hecho_conteo WHERE id_conteo = @id_conteo)
        RETURN;

    DECLARE @fecha date = (SELECT fecha_conteo FROM inv.conteo WHERE id = @id_conteo);

    BEGIN TRANSACTION;

    INSERT dw.dim_tiempo (id_fecha, fecha, dia, mes, nombre_mes, trimestre, anio, dia_semana, nombre_dia, es_fin_de_semana)
    SELECT c.* FROM dw.fn_calendario(@fecha, @fecha) c
    WHERE NOT EXISTS (SELECT 1 FROM dw.dim_tiempo t WHERE t.id_fecha = c.id_fecha);

    EXEC dw.usp_actualizar_dimensiones;

    INSERT dw.hecho_conteo (id_conteo, id_fecha, id_producto, id_almacen, numero_lote, stock_sistema, cantidad_contada, diferencia_absoluta)
    SELECT c.id, CONVERT(int, CONVERT(char(8), c.fecha_conteo, 112)), l.id_producto, c.id_almacen, l.numero_lote,
           d.stock_sistema, d.cantidad_contada, ABS(d.cantidad_contada - d.stock_sistema)
    FROM inv.conteo c
    JOIN inv.conteo_detalle d ON d.id_conteo = c.id
    JOIN inv.lote l ON l.id = d.id_lote
    WHERE c.id = @id_conteo AND d.cantidad_contada IS NOT NULL;

    COMMIT TRANSACTION;
END
GO
