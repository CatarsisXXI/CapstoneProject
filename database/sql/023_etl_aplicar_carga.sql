-- =====================================================================================
-- SBI-PE · 023 · etl.usp_aplicar_carga
-- =====================================================================================
-- Aplica una carga ya validada dentro de una transacción:
--   1. Umbrales: > MaxPorcentajeRechazo de filas rechazadas (DD13) o, en latgroup, menos del
--      MinPorcentajeExtraccion de los productos de la última carga completada (DD24): «Fallida».
--   2. MERGE en orden de dependencia: categoría → laboratorio → unidad → proveedor → almacén →
--      producto → lote → stock → movimiento.
--   3. Propiedad de los datos (DD17):
--      * solo se actualizan registros del mismo origen y clave; los de otro origen se referencian;
--      * producto y lote con modificado_en_sbi = 1 no se sobrescriben: la diferencia va a etl.diferencia;
--      * stock mínimo y máximo se copian solo al insertar el producto;
--      * el stock de lotes de latgroup que ya no aparecen en la fuente queda en 0;
--      * cada cambio de stock se registra en inv.movimiento (SINCRONIZACION).
--   4. @simular = 1: calcula todo y revierte; la carga queda «Simulada» con sus cifras.
-- Ante cualquier error revierte y deja la carga «Fallida». Devuelve dos resultados: el estado
-- general y el detalle de filas insertadas y actualizadas por entidad.
-- =====================================================================================
CREATE OR ALTER PROCEDURE etl.usp_aplicar_carga
    @id_carga int,
    @simular bit = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @tipo varchar(20), @estado varchar(15), @porcentaje decimal(5, 2), @nombre_origen nvarchar(255);
    SELECT @tipo = tipo, @estado = estado, @porcentaje = porcentaje_rechazo, @nombre_origen = origen
    FROM etl.carga WHERE id = @id_carga;

    IF @tipo IS NULL
        THROW 50001, N'La carga indicada no existe.', 1;
    IF @estado <> 'En proceso'
        THROW 50003, N'La carga ya fue procesada.', 1;

    DECLARE @origen varchar(10) = CASE WHEN @tipo = 'ARCHIVO' THEN 'ARCHIVO' ELSE 'LATGROUP' END;
    DECLARE @max_rechazo decimal(5, 2) = ISNULL((SELECT TRY_CAST(valor AS decimal(5, 2)) FROM seg.parametro WHERE clave = N'MaxPorcentajeRechazo'), 20);
    DECLARE @min_extraccion decimal(5, 2) = ISNULL((SELECT TRY_CAST(valor AS decimal(5, 2)) FROM seg.parametro WHERE clave = N'MinPorcentajeExtraccion'), 80);
    DECLARE @ahora datetime2(0) = SYSDATETIME();
    DECLARE @mensaje nvarchar(1000);

    -- ------------------------------------------------------------------- umbrales
    DECLARE @validas int = CASE WHEN @origen = 'ARCHIVO'
        THEN (SELECT COUNT(*) FROM etl.stg_inventario WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
        ELSE (SELECT COUNT(*) FROM etl.stg_producto WHERE id_carga = @id_carga AND motivo_rechazo IS NULL) END;

    IF @validas = 0
        SET @mensaje = N'Ninguna fila superó las validaciones. Revisa los rechazos; los datos anteriores quedan intactos.';
    ELSE IF @porcentaje > @max_rechazo
        SET @mensaje = CONCAT(N'Se rechazó el ', FORMAT(@porcentaje, 'N2', 'es-PE'), N' % de las filas, por encima del ',
                              FORMAT(@max_rechazo, 'N0', 'es-PE'), N' % permitido. Para no reemplazar el inventario con datos ',
                              N'incompletos, la carga se anuló y los datos anteriores quedan intactos. Corrige los rechazos y vuelve a cargar.');
    ELSE IF @origen = 'LATGROUP'
    BEGIN
        DECLARE @productos int = (SELECT productos_fuente FROM etl.carga WHERE id = @id_carga);
        DECLARE @productos_previos int = (
            SELECT TOP (1) productos_fuente FROM etl.carga
            WHERE id <> @id_carga AND estado = 'Completada' AND simulada = 0 AND productos_fuente IS NOT NULL
              AND tipo IN ('MIGRACION_COMPLETA', 'SINCRONIZACION')
            ORDER BY fecha_fin DESC, id DESC);
        IF @productos_previos > 0 AND ISNULL(@productos, 0) * 100.0 / @productos_previos < @min_extraccion
            SET @mensaje = CONCAT(N'La fuente devolvió ', ISNULL(@productos, 0), N' productos, menos del ', FORMAT(@min_extraccion, 'N0', 'es-PE'),
                                  N' % de los ', @productos_previos, N' de la última carga completada. La carga se anuló para no ',
                                  N'vaciar el inventario (extracción incompleta).');
    END

    IF @mensaje IS NOT NULL
    BEGIN
        UPDATE etl.carga SET estado = 'Fallida', simulada = @simular, fecha_fin = SYSDATETIME(), mensaje = @mensaje WHERE id = @id_carga;
        SELECT 'Fallida' AS estado, @mensaje AS mensaje, 0 AS filas_insertadas, 0 AS filas_actualizadas, 0 AS diferencias;
        SELECT CAST(NULL AS varchar(30)) AS entidad, 0 AS insertadas, 0 AS actualizadas WHERE 1 = 0;
        RETURN;
    END

    DECLARE @resumen TABLE (entidad varchar(30), accion nvarchar(10));
    DECLARE @dif TABLE (entidad varchar(30), id_registro nvarchar(50), campo nvarchar(60), valor_sbi nvarchar(200), valor_fuente nvarchar(200));
    DECLARE @cambios TABLE (accion nvarchar(10), id_lote int, id_almacen int, anterior decimal(18, 2), nuevo decimal(18, 2), motivo nvarchar(300));
    DECLARE @motivo_carga nvarchar(300) = CASE WHEN @origen = 'ARCHIVO'
        THEN LEFT(CONCAT(N'Importación del archivo «', @nombre_origen, N'».'), 300) ELSE N'Sincronización con latgroup.' END;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @bloqueo int;
        EXEC @bloqueo = sp_getapplock @Resource = N'SBI_CARGA', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 60000;
        IF @bloqueo < 0
            THROW 50004, N'Hay otra carga en proceso. Inténtalo nuevamente en unos minutos.', 1;

        -- =============================================================== categoría
        UPDATE s SET id_destino = t.id FROM etl.stg_categoria s
        JOIN inv.categoria t ON t.origen = @origen AND t.id_origen = s.clave_origen
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL;
        UPDATE s SET id_destino = t.id FROM etl.stg_categoria s
        JOIN inv.categoria t ON t.nombre = s.nombre
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL AND s.id_destino IS NULL;

        MERGE inv.categoria AS t
        USING (SELECT id_destino, clave_origen, nombre, descripcion, CAST(CASE WHEN activo = N'0' THEN 0 ELSE 1 END AS bit) AS activo
               FROM etl.stg_categoria WHERE id_carga = @id_carga AND motivo_rechazo IS NULL) AS s
        ON t.id = s.id_destino
        WHEN MATCHED AND t.origen = @origen AND t.id_origen = s.clave_origen
             AND EXISTS (SELECT t.nombre, t.descripcion, t.activo EXCEPT SELECT s.nombre, COALESCE(s.descripcion, t.descripcion), s.activo) THEN
            UPDATE SET nombre = s.nombre, descripcion = COALESCE(s.descripcion, t.descripcion), activo = s.activo, fecha_modificacion = @ahora
        WHEN NOT MATCHED BY TARGET THEN
            INSERT (nombre, descripcion, activo, origen, id_origen, fecha_creacion)
            VALUES (s.nombre, s.descripcion, s.activo, @origen, s.clave_origen, @ahora)
        OUTPUT 'categoria', $action INTO @resumen;

        UPDATE s SET id_destino = t.id FROM etl.stg_categoria s
        JOIN inv.categoria t ON t.origen = @origen AND t.id_origen = s.clave_origen
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL AND s.id_destino IS NULL;

        -- =============================================================== laboratorio
        UPDATE s SET id_destino = t.id FROM etl.stg_laboratorio s
        JOIN inv.laboratorio t ON t.origen = @origen AND t.id_origen = s.clave_origen
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL;
        UPDATE s SET id_destino = t.id FROM etl.stg_laboratorio s
        JOIN inv.laboratorio t ON t.nombre = s.nombre
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL AND s.id_destino IS NULL;

        MERGE inv.laboratorio AS t
        USING (SELECT id_destino, clave_origen, nombre, CAST(CASE WHEN activo = N'0' THEN 0 ELSE 1 END AS bit) AS activo
               FROM etl.stg_laboratorio WHERE id_carga = @id_carga AND motivo_rechazo IS NULL) AS s
        ON t.id = s.id_destino
        WHEN MATCHED AND t.origen = @origen AND t.id_origen = s.clave_origen
             AND EXISTS (SELECT t.nombre, t.activo EXCEPT SELECT s.nombre, s.activo) THEN
            UPDATE SET nombre = s.nombre, activo = s.activo, fecha_modificacion = @ahora
        WHEN NOT MATCHED BY TARGET THEN
            INSERT (nombre, activo, origen, id_origen, fecha_creacion)
            VALUES (s.nombre, s.activo, @origen, s.clave_origen, @ahora)
        OUTPUT 'laboratorio', $action INTO @resumen;

        UPDATE s SET id_destino = t.id FROM etl.stg_laboratorio s
        JOIN inv.laboratorio t ON t.origen = @origen AND t.id_origen = s.clave_origen
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL AND s.id_destino IS NULL;

        -- =============================================================== unidad de medida
        UPDATE s SET id_destino = t.id FROM etl.stg_unidad_medida s
        JOIN inv.unidad_medida t ON t.origen = @origen AND t.id_origen = s.clave_origen
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL;
        UPDATE s SET id_destino = t.id FROM etl.stg_unidad_medida s
        JOIN inv.unidad_medida t ON t.codigo = s.codigo
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL AND s.id_destino IS NULL;

        MERGE inv.unidad_medida AS t
        USING (SELECT id_destino, clave_origen, codigo, nombre, CAST(CASE WHEN activo = N'0' THEN 0 ELSE 1 END AS bit) AS activo
               FROM etl.stg_unidad_medida WHERE id_carga = @id_carga AND motivo_rechazo IS NULL) AS s
        ON t.id = s.id_destino
        WHEN MATCHED AND t.origen = @origen AND t.id_origen = s.clave_origen
             AND EXISTS (SELECT t.codigo, t.nombre, t.activo EXCEPT SELECT s.codigo, s.nombre, s.activo) THEN
            UPDATE SET codigo = s.codigo, nombre = s.nombre, activo = s.activo, fecha_modificacion = @ahora
        WHEN NOT MATCHED BY TARGET THEN
            INSERT (codigo, nombre, activo, origen, id_origen, fecha_creacion)
            VALUES (s.codigo, s.nombre, s.activo, @origen, s.clave_origen, @ahora)
        OUTPUT 'unidad_medida', $action INTO @resumen;

        UPDATE s SET id_destino = t.id FROM etl.stg_unidad_medida s
        JOIN inv.unidad_medida t ON t.origen = @origen AND t.id_origen = s.clave_origen
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL AND s.id_destino IS NULL;

        -- =============================================================== proveedor
        UPDATE s SET id_destino = t.id FROM etl.stg_proveedor s
        JOIN inv.proveedor t ON t.origen = @origen AND t.id_origen = s.clave_origen
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL;
        UPDATE s SET id_destino = t.id FROM etl.stg_proveedor s
        JOIN inv.proveedor t ON t.ruc = s.ruc
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL AND s.id_destino IS NULL AND s.ruc IS NOT NULL;

        MERGE inv.proveedor AS t
        USING (SELECT id_destino, clave_origen, ruc, razon_social, CAST(CASE WHEN activo = N'0' THEN 0 ELSE 1 END AS bit) AS activo
               FROM etl.stg_proveedor WHERE id_carga = @id_carga AND motivo_rechazo IS NULL) AS s
        ON t.id = s.id_destino
        WHEN MATCHED AND t.origen = @origen AND t.id_origen = s.clave_origen
             AND EXISTS (SELECT t.ruc, t.razon_social, t.activo EXCEPT SELECT COALESCE(s.ruc, t.ruc), s.razon_social, s.activo) THEN
            UPDATE SET ruc = COALESCE(s.ruc, t.ruc), razon_social = s.razon_social, activo = s.activo, fecha_modificacion = @ahora
        WHEN NOT MATCHED BY TARGET THEN
            INSERT (ruc, razon_social, activo, origen, id_origen, fecha_creacion)
            VALUES (s.ruc, s.razon_social, s.activo, @origen, s.clave_origen, @ahora)
        OUTPUT 'proveedor', $action INTO @resumen;

        UPDATE s SET id_destino = t.id FROM etl.stg_proveedor s
        JOIN inv.proveedor t ON t.origen = @origen AND t.id_origen = s.clave_origen
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL AND s.id_destino IS NULL;

        -- =============================================================== almacén
        UPDATE s SET id_destino = t.id FROM etl.stg_almacen s
        JOIN inv.almacen t ON t.origen = @origen AND t.id_origen = s.clave_origen
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL;
        UPDATE s SET id_destino = t.id FROM etl.stg_almacen s
        JOIN inv.almacen t ON t.nombre = s.nombre
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL AND s.id_destino IS NULL;
        UPDATE s SET id_destino = t.id FROM etl.stg_almacen s
        JOIN inv.almacen t ON t.codigo = s.codigo
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL AND s.id_destino IS NULL;

        -- El tipo y el estado vienen de la fuente; si cuenta como disponible lo decide el SBI (DD31).
        MERGE inv.almacen AS t
        USING (SELECT id_destino, clave_origen, codigo, nombre, tipo, CAST(CASE WHEN activo = N'0' THEN 0 ELSE 1 END AS bit) AS activo
               FROM etl.stg_almacen WHERE id_carga = @id_carga AND motivo_rechazo IS NULL) AS s
        ON t.id = s.id_destino
        WHEN MATCHED AND t.origen = @origen AND t.id_origen = s.clave_origen
             AND EXISTS (SELECT t.nombre, t.tipo, t.activo EXCEPT SELECT s.nombre, s.tipo, s.activo) THEN
            UPDATE SET nombre = s.nombre, tipo = s.tipo, activo = s.activo, fecha_modificacion = @ahora
        WHEN NOT MATCHED BY TARGET THEN
            INSERT (codigo, nombre, tipo, cuenta_disponible, activo, origen, id_origen, fecha_creacion)
            VALUES (s.codigo, s.nombre, s.tipo, CASE WHEN s.tipo IN ('APROBADOS', 'OTRO') THEN 1 ELSE 0 END, s.activo,
                    @origen, s.clave_origen, @ahora)
        OUTPUT 'almacen', $action INTO @resumen;

        UPDATE s SET id_destino = t.id FROM etl.stg_almacen s
        JOIN inv.almacen t ON t.origen = @origen AND t.id_origen = s.clave_origen
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL AND s.id_destino IS NULL;

        -- =============================================================== producto
        UPDATE s SET id_destino = t.id FROM etl.stg_producto s
        JOIN inv.producto t ON t.origen = @origen AND t.id_origen = s.clave_origen
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL;

        SELECT s.id_destino, s.clave_origen, s.codigo, s.nombre,
               c.id_destino AS id_categoria, l.id_destino AS id_laboratorio, u.id_destino AS id_unidad_medida,
               pv.id_destino AS id_proveedor, s.presentacion, s.concentracion, s.registro_sanitario, s.principio_activo,
               CAST(etl.fn_a_decimal(s.stock_minimo) AS decimal(18, 2)) AS stock_minimo,
               CAST(etl.fn_a_decimal(s.stock_maximo) AS decimal(18, 2)) AS stock_maximo,
               CAST(CASE WHEN s.activo = N'0' THEN 0 ELSE 1 END AS bit) AS activo
        INTO #producto
        FROM etl.stg_producto s
        JOIN etl.stg_categoria c ON c.id_carga = s.id_carga AND c.clave_origen = s.clave_categoria AND c.motivo_rechazo IS NULL
        JOIN etl.stg_unidad_medida u ON u.id_carga = s.id_carga AND u.clave_origen = s.clave_unidad_medida AND u.motivo_rechazo IS NULL
        LEFT JOIN etl.stg_laboratorio l ON l.id_carga = s.id_carga AND l.clave_origen = s.clave_laboratorio AND l.motivo_rechazo IS NULL
        LEFT JOIN etl.stg_proveedor pv ON pv.id_carga = s.id_carga AND pv.clave_origen = s.clave_proveedor AND pv.motivo_rechazo IS NULL
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL;

        -- Diferencias de productos modificados en el SBI: no se sobrescriben (DD17, HU21 CA3).
        INSERT @dif (entidad, id_registro, campo, valor_sbi, valor_fuente)
        SELECT 'producto', CAST(t.id AS nvarchar(50)), v.campo, LEFT(v.sbi, 200), LEFT(v.fuente, 200)
        FROM inv.producto t
        JOIN #producto s ON s.id_destino = t.id
        JOIN inv.categoria tc ON tc.id = t.id_categoria
        JOIN inv.categoria sc ON sc.id = s.id_categoria
        JOIN inv.unidad_medida tu ON tu.id = t.id_unidad_medida
        JOIN inv.unidad_medida su ON su.id = s.id_unidad_medida
        LEFT JOIN inv.laboratorio tl ON tl.id = t.id_laboratorio
        LEFT JOIN inv.laboratorio sl ON sl.id = s.id_laboratorio
        CROSS APPLY (VALUES (N'codigo', CAST(t.codigo AS nvarchar(200)), CAST(s.codigo AS nvarchar(200))),
                            (N'nombre', t.nombre, s.nombre),
                            (N'categoria', tc.nombre, sc.nombre),
                            (N'unidad_medida', tu.codigo, su.codigo),
                            (N'laboratorio', tl.nombre, sl.nombre),
                            (N'presentacion', t.presentacion, s.presentacion),
                            (N'concentracion', t.concentracion, s.concentracion),
                            (N'registro_sanitario', t.registro_sanitario, s.registro_sanitario),
                            (N'principio_activo', t.principio_activo, s.principio_activo),
                            (N'activo', CASE WHEN t.activo = 1 THEN N'Sí' ELSE N'No' END, CASE WHEN s.activo = 1 THEN N'Sí' ELSE N'No' END)
                    ) v(campo, sbi, fuente)
        WHERE t.modificado_en_sbi = 1 AND v.fuente IS NOT NULL AND (v.sbi IS NULL OR v.sbi <> v.fuente);

        MERGE inv.producto AS t
        USING #producto AS s ON t.id = s.id_destino
        WHEN MATCHED AND t.modificado_en_sbi = 0 AND EXISTS (
                SELECT t.codigo, t.nombre, t.id_categoria, t.id_laboratorio, t.id_unidad_medida, t.id_proveedor,
                       t.presentacion, t.concentracion, t.registro_sanitario, t.principio_activo, t.activo
                EXCEPT
                SELECT s.codigo, s.nombre, s.id_categoria, COALESCE(s.id_laboratorio, t.id_laboratorio), s.id_unidad_medida,
                       COALESCE(s.id_proveedor, t.id_proveedor), COALESCE(s.presentacion, t.presentacion),
                       COALESCE(s.concentracion, t.concentracion), COALESCE(s.registro_sanitario, t.registro_sanitario),
                       COALESCE(s.principio_activo, t.principio_activo), s.activo) THEN
            UPDATE SET codigo = s.codigo, nombre = s.nombre, id_categoria = s.id_categoria,
                       id_laboratorio = COALESCE(s.id_laboratorio, t.id_laboratorio), id_unidad_medida = s.id_unidad_medida,
                       id_proveedor = COALESCE(s.id_proveedor, t.id_proveedor), presentacion = COALESCE(s.presentacion, t.presentacion),
                       concentracion = COALESCE(s.concentracion, t.concentracion),
                       registro_sanitario = COALESCE(s.registro_sanitario, t.registro_sanitario),
                       principio_activo = COALESCE(s.principio_activo, t.principio_activo), activo = s.activo,
                       fecha_modificacion = @ahora
        WHEN NOT MATCHED BY TARGET THEN
            INSERT (codigo, nombre, id_categoria, id_laboratorio, id_unidad_medida, id_proveedor, presentacion, concentracion,
                    registro_sanitario, principio_activo, stock_minimo, stock_maximo, activo, modificado_en_sbi, origen, id_origen, fecha_creacion)
            VALUES (s.codigo, s.nombre, s.id_categoria, s.id_laboratorio, s.id_unidad_medida, s.id_proveedor, s.presentacion, s.concentracion,
                    s.registro_sanitario, s.principio_activo, ISNULL(s.stock_minimo, 0), s.stock_maximo, s.activo, 0, @origen, s.clave_origen, @ahora)
        OUTPUT 'producto', $action INTO @resumen;

        UPDATE s SET id_destino = t.id FROM etl.stg_producto s
        JOIN inv.producto t ON t.origen = @origen AND t.id_origen = s.clave_origen
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL AND s.id_destino IS NULL;

        -- =============================================================== lote
        UPDATE s SET id_destino = t.id FROM etl.stg_lote s
        JOIN inv.lote t ON t.origen = @origen AND t.id_origen = s.clave_origen
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL;

        SELECT s.id_destino, s.clave_origen, p.id_destino AS id_producto, s.numero_lote,
               etl.fn_a_fecha(s.fecha_fabricacion) AS fecha_fabricacion, etl.fn_a_fecha(s.fecha_vencimiento) AS fecha_vencimiento,
               pv.id_destino AS id_proveedor,
               CAST(ISNULL(etl.fn_a_decimal(s.costo_unitario), 0) AS decimal(18, 4)) AS costo_unitario,
               CAST(CASE WHEN s.estado = N'Anulado' THEN 'Anulado' ELSE 'Activo' END AS varchar(10)) AS estado
        INTO #lote
        FROM etl.stg_lote s
        JOIN etl.stg_producto p ON p.id_carga = s.id_carga AND p.clave_origen = s.clave_producto AND p.motivo_rechazo IS NULL
        LEFT JOIN etl.stg_proveedor pv ON pv.id_carga = s.id_carga AND pv.clave_origen = s.clave_proveedor AND pv.motivo_rechazo IS NULL
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL;

        INSERT @dif (entidad, id_registro, campo, valor_sbi, valor_fuente)
        SELECT 'lote', CAST(t.id AS nvarchar(50)), v.campo, LEFT(v.sbi, 200), LEFT(v.fuente, 200)
        FROM inv.lote t
        JOIN #lote s ON s.id_destino = t.id
        CROSS APPLY (VALUES (N'numero_lote', CAST(t.numero_lote AS nvarchar(200)), CAST(s.numero_lote AS nvarchar(200))),
                            (N'fecha_vencimiento', CONVERT(nvarchar(200), t.fecha_vencimiento, 103), CONVERT(nvarchar(200), s.fecha_vencimiento, 103)),
                            (N'costo_unitario', CAST(t.costo_unitario AS nvarchar(200)), CAST(s.costo_unitario AS nvarchar(200))),
                            (N'estado', CAST(t.estado AS nvarchar(200)), CAST(s.estado AS nvarchar(200)))
                    ) v(campo, sbi, fuente)
        WHERE t.modificado_en_sbi = 1 AND EXISTS (SELECT v.sbi EXCEPT SELECT v.fuente);

        MERGE inv.lote AS t
        USING #lote AS s ON t.id = s.id_destino
        WHEN MATCHED AND t.modificado_en_sbi = 0 AND EXISTS (
                SELECT t.numero_lote, t.fecha_fabricacion, t.fecha_vencimiento, t.id_proveedor, t.costo_unitario, t.estado
                EXCEPT
                SELECT s.numero_lote, COALESCE(s.fecha_fabricacion, t.fecha_fabricacion), s.fecha_vencimiento,
                       COALESCE(s.id_proveedor, t.id_proveedor), s.costo_unitario, s.estado) THEN
            UPDATE SET numero_lote = s.numero_lote, fecha_fabricacion = COALESCE(s.fecha_fabricacion, t.fecha_fabricacion),
                       fecha_vencimiento = s.fecha_vencimiento, id_proveedor = COALESCE(s.id_proveedor, t.id_proveedor),
                       costo_unitario = s.costo_unitario, estado = s.estado, fecha_modificacion = @ahora
        WHEN NOT MATCHED BY TARGET THEN
            INSERT (id_producto, numero_lote, fecha_fabricacion, fecha_vencimiento, id_proveedor, costo_unitario, estado,
                    modificado_en_sbi, origen, id_origen, fecha_creacion)
            VALUES (s.id_producto, s.numero_lote, s.fecha_fabricacion, s.fecha_vencimiento, s.id_proveedor, s.costo_unitario, s.estado,
                    0, @origen, s.clave_origen, @ahora)
        OUTPUT 'lote', $action INTO @resumen;

        UPDATE s SET id_destino = t.id FROM etl.stg_lote s
        JOIN inv.lote t ON t.origen = @origen AND t.id_origen = s.clave_origen
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL AND s.id_destino IS NULL;

        -- =============================================================== stock
        SELECT l.id_destino AS id_lote, a.id_destino AS id_almacen,
               CAST(etl.fn_a_decimal(s.cantidad) AS decimal(18, 2)) AS cantidad
        INTO #stock
        FROM etl.stg_stock s
        JOIN etl.stg_lote l ON l.id_carga = s.id_carga AND l.clave_origen = s.clave_lote AND l.motivo_rechazo IS NULL
        JOIN etl.stg_almacen a ON a.id_carga = s.id_carga AND a.clave_origen = s.clave_almacen AND a.motivo_rechazo IS NULL
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL;

        MERGE inv.stock AS t
        USING #stock AS s ON t.id_lote = s.id_lote AND t.id_almacen = s.id_almacen
        WHEN MATCHED AND t.cantidad <> s.cantidad AND t.origen = @origen THEN
            UPDATE SET cantidad = s.cantidad, fecha_actualizacion = @ahora
        WHEN NOT MATCHED BY TARGET THEN
            INSERT (id_lote, id_almacen, cantidad, fecha_actualizacion, origen)
            VALUES (s.id_lote, s.id_almacen, s.cantidad, @ahora, @origen)
        OUTPUT $action, inserted.id_lote, inserted.id_almacen, ISNULL(deleted.cantidad, 0), inserted.cantidad, @motivo_carga
        INTO @cambios (accion, id_lote, id_almacen, anterior, nuevo, motivo);

        -- Stock de lotes de latgroup que ya no aparecen en la fuente: queda en 0 (DD17).
        IF @origen = 'LATGROUP'
            UPDATE t SET cantidad = 0, fecha_actualizacion = @ahora
            OUTPUT N'UPDATE', inserted.id_lote, inserted.id_almacen, deleted.cantidad, inserted.cantidad,
                   N'El lote ya no aparece en latgroup: el stock queda en 0.'
            INTO @cambios (accion, id_lote, id_almacen, anterior, nuevo, motivo)
            FROM inv.stock t
            JOIN inv.lote l ON l.id = t.id_lote
            JOIN inv.almacen a ON a.id = t.id_almacen
            WHERE t.origen = 'LATGROUP' AND l.origen = 'LATGROUP' AND t.cantidad <> 0
              AND NOT EXISTS (SELECT 1 FROM etl.stg_stock s
                              WHERE s.id_carga = @id_carga AND s.clave_lote = l.id_origen AND s.clave_almacen = a.id_origen);

        INSERT @resumen (entidad, accion) SELECT 'stock', accion FROM @cambios;

        INSERT inv.movimiento (fecha_hora, id_lote, id_almacen, tipo, cantidad, stock_anterior, stock_nuevo, motivo, id_carga, origen)
        SELECT @ahora, id_lote, id_almacen, 'SINCRONIZACION', ABS(nuevo - anterior), anterior, nuevo, motivo, @id_carga, @origen
        FROM @cambios WHERE nuevo <> anterior;

        -- =============================================================== movimiento (latgroup)
        SELECT s.clave_origen, CAST(etl.fn_a_fecha(s.fecha) AS datetime2(0)) AS fecha_hora,
               l.id_destino AS id_lote, a.id_destino AS id_almacen, CAST(s.tipo AS varchar(20)) AS tipo,
               CAST(etl.fn_a_decimal(s.cantidad) AS decimal(18, 2)) AS cantidad, s.documento_referencia
        INTO #movimiento
        FROM etl.stg_movimiento s
        JOIN etl.stg_lote l ON l.id_carga = s.id_carga AND l.clave_origen = s.clave_lote AND l.motivo_rechazo IS NULL
        JOIN etl.stg_almacen a ON a.id_carga = s.id_carga AND a.clave_origen = s.clave_almacen AND a.motivo_rechazo IS NULL
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL;

        MERGE inv.movimiento AS t
        USING #movimiento AS s ON t.origen = @origen AND t.id_origen = s.clave_origen
        WHEN MATCHED AND t.cantidad <> s.cantidad THEN
            UPDATE SET cantidad = s.cantidad, id_carga = @id_carga
        WHEN NOT MATCHED BY TARGET THEN
            INSERT (fecha_hora, id_lote, id_almacen, tipo, cantidad, documento_referencia, id_carga, origen, id_origen)
            VALUES (s.fecha_hora, s.id_lote, s.id_almacen, s.tipo, s.cantidad, s.documento_referencia, @id_carga, @origen, s.clave_origen)
        OUTPUT 'movimiento', $action INTO @resumen;

        DROP TABLE #producto, #lote, #stock, #movimiento;

        IF @simular = 1
            ROLLBACK TRANSACTION;
        ELSE
            COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        SET @mensaje = LEFT(CONCAT(N'Error al aplicar la carga; los datos anteriores quedan intactos. ', ERROR_MESSAGE()), 1000);
        UPDATE etl.carga SET estado = 'Fallida', simulada = @simular, fecha_fin = SYSDATETIME(), mensaje = @mensaje WHERE id = @id_carga;
        SELECT 'Fallida' AS estado, @mensaje AS mensaje, 0 AS filas_insertadas, 0 AS filas_actualizadas, 0 AS diferencias;
        SELECT CAST(NULL AS varchar(30)) AS entidad, 0 AS insertadas, 0 AS actualizadas WHERE 1 = 0;
        RETURN;
    END CATCH

    -- Las variables de tabla conservan su contenido aunque la transacción se revierta (simulación).
    INSERT etl.diferencia (id_carga, entidad, id_registro, campo, valor_sbi, valor_fuente)
    SELECT @id_carga, entidad, id_registro, campo, valor_sbi, valor_fuente FROM @dif;

    DECLARE @insertadas int = (SELECT COUNT(*) FROM @resumen WHERE accion = N'INSERT');
    DECLARE @actualizadas int = (SELECT COUNT(*) FROM @resumen WHERE accion = N'UPDATE');
    DECLARE @diferencias int = (SELECT COUNT(*) FROM @dif);

    SET @mensaje = CONCAT(
        CASE WHEN @simular = 1 THEN N'Simulación sin cambios: se insertarían ' ELSE N'Carga completada: se insertaron ' END,
        FORMAT(@insertadas, 'N0', 'es-PE'),
        CASE WHEN @simular = 1 THEN N' filas y se actualizarían ' ELSE N' filas y se actualizaron ' END,
        FORMAT(@actualizadas, 'N0', 'es-PE'), N'.',
        CASE WHEN @diferencias > 0 THEN CONCAT(N' ', @diferencias, N' diferencias con datos modificados en el SBI no se sobrescribieron.') ELSE N'' END);

    UPDATE etl.carga
    SET estado = CASE WHEN @simular = 1 THEN 'Simulada' ELSE 'Completada' END, simulada = @simular,
        filas_insertadas = @insertadas, filas_actualizadas = @actualizadas, fecha_fin = SYSDATETIME(), mensaje = @mensaje
    WHERE id = @id_carga;

    SELECT CASE WHEN @simular = 1 THEN 'Simulada' ELSE 'Completada' END AS estado, @mensaje AS mensaje,
           @insertadas AS filas_insertadas, @actualizadas AS filas_actualizadas, @diferencias AS diferencias;

    SELECT entidad,
           SUM(CASE WHEN accion = N'INSERT' THEN 1 ELSE 0 END) AS insertadas,
           SUM(CASE WHEN accion = N'UPDATE' THEN 1 ELSE 0 END) AS actualizadas
    FROM @resumen GROUP BY entidad;
END
GO
