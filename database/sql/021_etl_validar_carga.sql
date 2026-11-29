-- =====================================================================================
-- SBI-PE · 021 · etl.usp_validar_carga
-- =====================================================================================
-- Aplica las validaciones de REQUISITOS §7.5 en bloque (sin cursores) a las filas de staging de
-- una carga, registra rechazos y advertencias en etl.rechazo, propaga el rechazo de un producto a
-- sus lotes, stock y movimientos, y devuelve filas leídas, rechazadas y porcentaje.
--   * Carga ARCHIVO: valida etl.stg_inventario (paridad con el Sprint 1 y DD17).
--   * Carga de latgroup: valida etl.stg_* por entidad, en orden de dependencia.
-- Una fila con motivo_rechazo no se aplica. Se puede ejecutar más de una vez sobre la misma carga.
-- =====================================================================================
CREATE OR ALTER PROCEDURE etl.usp_validar_carga
    @id_carga int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @tipo varchar(20) = (SELECT tipo FROM etl.carga WHERE id = @id_carga);
    IF @tipo IS NULL
        THROW 50001, N'La carga indicada no existe.', 1;

    DELETE FROM etl.rechazo WHERE id_carga = @id_carga;

    DECLARE @leidas int = 0, @rechazadas int = 0, @advertencias int = 0;
    -- Advertencias capturadas con OUTPUT (etl.rechazo tiene FK y CHECK, no admite OUTPUT INTO).
    DECLARE @adv TABLE (entidad varchar(30), fila int, clave_origen nvarchar(100), motivo nvarchar(300), valor nvarchar(200));

    IF @tipo = 'ARCHIVO'
    BEGIN
        UPDATE etl.stg_inventario
        SET motivo_rechazo = NULL,
            codigo_producto = etl.fn_limpiar(codigo_producto), nombre_producto = etl.fn_limpiar(nombre_producto),
            categoria = etl.fn_limpiar(categoria), presentacion = etl.fn_limpiar(presentacion),
            unidad_medida = etl.fn_limpiar(unidad_medida), laboratorio = etl.fn_limpiar(laboratorio),
            codigo_proveedor = etl.fn_limpiar(codigo_proveedor), proveedor = etl.fn_limpiar(proveedor),
            ruc_proveedor = etl.fn_limpiar(ruc_proveedor), almacen = etl.fn_limpiar(almacen), lote = etl.fn_limpiar(lote),
            fecha_vencimiento = etl.fn_limpiar(fecha_vencimiento), stock_actual = etl.fn_limpiar(stock_actual),
            stock_minimo = etl.fn_limpiar(stock_minimo), stock_maximo = etl.fn_limpiar(stock_maximo),
            costo_unitario = etl.fn_limpiar(costo_unitario)
        WHERE id_carga = @id_carga;

        -- Primera regla que falla, en el mismo orden que el Sprint 1.
        UPDATE s
        SET motivo_rechazo = CASE
            WHEN s.codigo_producto IS NULL THEN N'Campo obligatorio vacío: codigo_producto.'
            WHEN s.nombre_producto IS NULL THEN N'Campo obligatorio vacío: nombre_producto.'
            WHEN s.categoria IS NULL THEN N'Campo obligatorio vacío: categoria.'
            WHEN s.almacen IS NULL THEN N'Campo obligatorio vacío: almacen.'
            WHEN s.lote IS NULL THEN N'Campo obligatorio vacío: lote.'
            WHEN s.stock_actual IS NULL THEN N'Campo obligatorio vacío: stock_actual.'
            WHEN s.stock_minimo IS NULL THEN N'Campo obligatorio vacío: stock_minimo.'
            WHEN s.stock_maximo IS NULL THEN N'Campo obligatorio vacío: stock_maximo.'
            WHEN s.costo_unitario IS NULL THEN N'Campo obligatorio vacío: costo_unitario.'
            WHEN LEN(s.codigo_producto) > 50 THEN N'El código de producto supera los 50 caracteres.'
            WHEN LEN(s.lote) > 50 THEN N'El número de lote supera los 50 caracteres.'
            WHEN etl.fn_a_decimal(s.stock_actual) IS NULL THEN LEFT(CONCAT(N'Valor no numérico en stock_actual: «', s.stock_actual, N'».'), 300)
            WHEN etl.fn_a_decimal(s.stock_actual) < 0 THEN N'Valor negativo en stock_actual.'
            WHEN etl.fn_a_decimal(s.stock_minimo) IS NULL THEN LEFT(CONCAT(N'Valor no numérico en stock_minimo: «', s.stock_minimo, N'».'), 300)
            WHEN etl.fn_a_decimal(s.stock_minimo) < 0 THEN N'Valor negativo en stock_minimo.'
            WHEN etl.fn_a_decimal(s.stock_maximo) IS NULL THEN LEFT(CONCAT(N'Valor no numérico en stock_maximo: «', s.stock_maximo, N'».'), 300)
            WHEN etl.fn_a_decimal(s.stock_maximo) < 0 THEN N'Valor negativo en stock_maximo.'
            WHEN etl.fn_a_decimal(s.costo_unitario) IS NULL THEN LEFT(CONCAT(N'Valor no numérico en costo_unitario: «', s.costo_unitario, N'».'), 300)
            WHEN etl.fn_a_decimal(s.costo_unitario) < 0 THEN N'Valor negativo en costo_unitario.'
            WHEN etl.fn_a_decimal(s.stock_minimo) > etl.fn_a_decimal(s.stock_maximo) THEN N'El stock mínimo es mayor que el stock máximo.'
            WHEN s.fecha_vencimiento IS NOT NULL AND etl.fn_a_fecha(s.fecha_vencimiento) IS NULL
                THEN LEFT(CONCAT(N'Fecha de vencimiento inválida: «', s.fecha_vencimiento, N'».'), 300)
            WHEN s.ruc_proveedor IS NOT NULL AND (LEN(s.ruc_proveedor) <> 11 OR s.ruc_proveedor LIKE N'%[^0-9]%')
                THEN N'El RUC del proveedor debe tener 11 dígitos.'
            WHEN EXISTS (SELECT 1 FROM inv.producto p WHERE p.codigo = s.codigo_producto AND p.origen = 'LATGROUP')
                THEN N'El producto se administra desde latgroup; actualízalo mediante la sincronización.'
            WHEN EXISTS (SELECT 1 FROM inv.producto p WHERE p.codigo = s.codigo_producto AND p.origen = 'SBI')
                THEN N'El producto fue registrado en el SBI; modifícalo desde el mantenimiento de productos.'
            WHEN EXISTS (SELECT 1 FROM inv.producto p JOIN inv.lote l ON l.id_producto = p.id
                         WHERE p.codigo = s.codigo_producto AND l.numero_lote = s.lote AND l.origen <> 'ARCHIVO')
                THEN LEFT(CONCAT(N'El lote «', s.lote, N'» fue registrado en el SBI; no se modifica.'), 300)
            END
        FROM etl.stg_inventario s
        WHERE s.id_carga = @id_carga;

        WITH d AS (
            SELECT motivo_rechazo,
                   ROW_NUMBER() OVER (PARTITION BY codigo_producto, lote, almacen ORDER BY fila) AS n
            FROM etl.stg_inventario
            WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
        UPDATE d SET motivo_rechazo = N'Fila duplicada: mismo producto, lote y almacén.' WHERE n > 1;

        INSERT etl.rechazo (id_carga, entidad, fila, clave_origen, severidad, motivo)
        SELECT @id_carga, 'inventario', fila, LEFT(codigo_producto, 100), 'Rechazo', motivo_rechazo
        FROM etl.stg_inventario WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL;

        SELECT @leidas = COUNT(*), @rechazadas = COUNT(motivo_rechazo)
        FROM etl.stg_inventario WHERE id_carga = @id_carga;
    END
    ELSE
    BEGIN
        -- ---------------------------------------------------------------- categoría
        UPDATE etl.stg_categoria
        SET motivo_rechazo = NULL, nombre = etl.fn_limpiar(nombre), descripcion = LEFT(etl.fn_limpiar(descripcion), 200),
            clave_origen = etl.fn_limpiar(clave_origen)
        WHERE id_carga = @id_carga;

        UPDATE etl.stg_categoria
        SET motivo_rechazo = CASE
            WHEN nombre IS NULL THEN N'Campo obligatorio vacío: nombre.'
            WHEN LEN(nombre) > 100 THEN N'El nombre de la categoría supera los 100 caracteres.' END
        WHERE id_carga = @id_carga;

        WITH d AS (SELECT motivo_rechazo, ROW_NUMBER() OVER (PARTITION BY nombre ORDER BY fila) AS n
                   FROM etl.stg_categoria WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
        UPDATE d SET motivo_rechazo = N'Fila duplicada: mismo nombre de categoría.' WHERE n > 1;

        -- ---------------------------------------------------------------- laboratorio
        UPDATE etl.stg_laboratorio
        SET motivo_rechazo = NULL, nombre = etl.fn_limpiar(nombre), clave_origen = etl.fn_limpiar(clave_origen)
        WHERE id_carga = @id_carga;

        UPDATE etl.stg_laboratorio
        SET motivo_rechazo = CASE
            WHEN nombre IS NULL THEN N'Campo obligatorio vacío: nombre.'
            WHEN LEN(nombre) > 150 THEN N'El nombre del laboratorio supera los 150 caracteres.' END
        WHERE id_carga = @id_carga;

        WITH d AS (SELECT motivo_rechazo, ROW_NUMBER() OVER (PARTITION BY nombre ORDER BY fila) AS n
                   FROM etl.stg_laboratorio WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
        UPDATE d SET motivo_rechazo = N'Fila duplicada: mismo nombre de laboratorio.' WHERE n > 1;

        -- ---------------------------------------------------------------- unidad de medida
        UPDATE etl.stg_unidad_medida
        SET motivo_rechazo = NULL, codigo = UPPER(etl.fn_limpiar(codigo)), nombre = etl.fn_limpiar(nombre),
            clave_origen = etl.fn_limpiar(clave_origen)
        WHERE id_carga = @id_carga;

        UPDATE etl.stg_unidad_medida
        SET motivo_rechazo = CASE
            WHEN codigo IS NULL THEN N'Campo obligatorio vacío: codigo.'
            WHEN nombre IS NULL THEN N'Campo obligatorio vacío: nombre.'
            WHEN LEN(codigo) > 10 THEN N'El código de la unidad supera los 10 caracteres.'
            WHEN LEN(nombre) > 50 THEN N'El nombre de la unidad supera los 50 caracteres.' END
        WHERE id_carga = @id_carga;

        WITH d AS (SELECT motivo_rechazo, ROW_NUMBER() OVER (PARTITION BY codigo ORDER BY fila) AS n
                   FROM etl.stg_unidad_medida WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
        UPDATE d SET motivo_rechazo = N'Fila duplicada: mismo código de unidad.' WHERE n > 1;

        -- ---------------------------------------------------------------- proveedor
        UPDATE etl.stg_proveedor
        SET motivo_rechazo = NULL, ruc = etl.fn_limpiar(ruc), razon_social = LEFT(etl.fn_limpiar(razon_social), 200),
            clave_origen = etl.fn_limpiar(clave_origen)
        WHERE id_carga = @id_carga;

        UPDATE etl.stg_proveedor
        SET motivo_rechazo = CASE WHEN razon_social IS NULL THEN N'Campo obligatorio vacío: razon_social.' END
        WHERE id_carga = @id_carga;

        -- RUC inválido en latgroup: se migra sin RUC con advertencia (no cuenta para el umbral).
        INSERT etl.rechazo (id_carga, entidad, fila, clave_origen, severidad, motivo, valor)
        SELECT @id_carga, 'proveedor', fila, clave_origen, 'Advertencia',
               N'RUC con longitud o dígito verificador inválido: el proveedor se migra sin RUC.', LEFT(ruc, 200)
        FROM etl.stg_proveedor
        WHERE id_carga = @id_carga AND motivo_rechazo IS NULL AND ruc IS NOT NULL AND etl.fn_ruc_valido(ruc) = 0;

        UPDATE etl.stg_proveedor SET ruc = NULL
        WHERE id_carga = @id_carga AND ruc IS NOT NULL AND etl.fn_ruc_valido(ruc) = 0;

        WITH d AS (SELECT ruc, fila, clave_origen, ROW_NUMBER() OVER (PARTITION BY ruc ORDER BY fila) AS n
                   FROM etl.stg_proveedor WHERE id_carga = @id_carga AND motivo_rechazo IS NULL AND ruc IS NOT NULL)
        UPDATE d SET ruc = NULL
        OUTPUT 'proveedor', inserted.fila, inserted.clave_origen,
               N'RUC repetido en la carga: el proveedor se migra sin RUC.', LEFT(deleted.ruc, 200)
        INTO @adv (entidad, fila, clave_origen, motivo, valor)
        WHERE n > 1;

        -- ---------------------------------------------------------------- almacén
        UPDATE etl.stg_almacen
        SET motivo_rechazo = NULL, codigo = UPPER(etl.fn_limpiar(codigo)), nombre = etl.fn_limpiar(nombre),
            tipo = UPPER(etl.fn_limpiar(tipo)), clave_origen = etl.fn_limpiar(clave_origen)
        WHERE id_carga = @id_carga;

        UPDATE etl.stg_almacen
        SET motivo_rechazo = CASE
            WHEN codigo IS NULL THEN N'Campo obligatorio vacío: codigo.'
            WHEN nombre IS NULL THEN N'Campo obligatorio vacío: nombre.'
            WHEN LEN(codigo) > 20 THEN N'El código del almacén supera los 20 caracteres.'
            WHEN LEN(nombre) > 100 THEN N'El nombre del almacén supera los 100 caracteres.' END
        WHERE id_carga = @id_carga;

        INSERT etl.rechazo (id_carga, entidad, fila, clave_origen, severidad, motivo, valor)
        SELECT @id_carga, 'almacen', fila, clave_origen, 'Advertencia', N'Tipo de almacén no reconocido: se registra como OTRO.', LEFT(tipo, 200)
        FROM etl.stg_almacen
        WHERE id_carga = @id_carga AND motivo_rechazo IS NULL
          AND (tipo IS NULL OR tipo NOT IN ('APROBADOS', 'CUARENTENA', 'CONTRAMUESTRA', 'DEVOLUCIONES', 'BAJAS', 'OTRO'));

        UPDATE etl.stg_almacen SET tipo = 'OTRO'
        WHERE id_carga = @id_carga AND (tipo IS NULL OR tipo NOT IN ('APROBADOS', 'CUARENTENA', 'CONTRAMUESTRA', 'DEVOLUCIONES', 'BAJAS', 'OTRO'));

        WITH d AS (SELECT motivo_rechazo, ROW_NUMBER() OVER (PARTITION BY codigo ORDER BY fila) AS n
                   FROM etl.stg_almacen WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
        UPDATE d SET motivo_rechazo = N'Fila duplicada: mismo código de almacén.' WHERE n > 1;

        WITH d AS (SELECT motivo_rechazo, ROW_NUMBER() OVER (PARTITION BY nombre ORDER BY fila) AS n
                   FROM etl.stg_almacen WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
        UPDATE d SET motivo_rechazo = N'Fila duplicada: mismo nombre de almacén.' WHERE n > 1;

        -- ---------------------------------------------------------------- producto
        UPDATE etl.stg_producto
        SET motivo_rechazo = NULL, clave_origen = etl.fn_limpiar(clave_origen),
            codigo = etl.fn_limpiar(codigo), nombre = etl.fn_limpiar(nombre),
            clave_categoria = etl.fn_limpiar(clave_categoria), clave_laboratorio = etl.fn_limpiar(clave_laboratorio),
            clave_unidad_medida = etl.fn_limpiar(clave_unidad_medida), clave_proveedor = etl.fn_limpiar(clave_proveedor),
            presentacion = LEFT(etl.fn_limpiar(presentacion), 100), concentracion = LEFT(etl.fn_limpiar(concentracion), 100),
            registro_sanitario = LEFT(etl.fn_limpiar(registro_sanitario), 30), principio_activo = LEFT(etl.fn_limpiar(principio_activo), 200),
            stock_minimo = etl.fn_limpiar(stock_minimo), stock_maximo = etl.fn_limpiar(stock_maximo), activo = etl.fn_limpiar(activo)
        WHERE id_carga = @id_carga;

        UPDATE s
        SET motivo_rechazo = CASE
            WHEN s.codigo IS NULL THEN N'Campo obligatorio vacío: codigo.'
            WHEN s.nombre IS NULL THEN N'Campo obligatorio vacío: nombre.'
            WHEN s.clave_categoria IS NULL THEN N'Campo obligatorio vacío: categoria.'
            WHEN s.clave_unidad_medida IS NULL THEN N'Campo obligatorio vacío: unidad_medida.'
            WHEN s.stock_minimo IS NULL THEN N'Campo obligatorio vacío: stock_minimo.'
            WHEN LEN(s.codigo) > 50 THEN N'El código de producto supera los 50 caracteres.'
            WHEN LEN(s.nombre) > 200 THEN N'El nombre del producto supera los 200 caracteres.'
            WHEN NOT EXISTS (SELECT 1 FROM etl.stg_categoria c WHERE c.id_carga = s.id_carga AND c.clave_origen = s.clave_categoria AND c.motivo_rechazo IS NULL)
                THEN LEFT(CONCAT(N'Categoría no válida o rechazada: «', s.clave_categoria, N'».'), 300)
            WHEN NOT EXISTS (SELECT 1 FROM etl.stg_unidad_medida u WHERE u.id_carga = s.id_carga AND u.clave_origen = s.clave_unidad_medida AND u.motivo_rechazo IS NULL)
                THEN LEFT(CONCAT(N'Unidad de medida no válida o rechazada: «', s.clave_unidad_medida, N'».'), 300)
            WHEN etl.fn_a_decimal(s.stock_minimo) IS NULL THEN LEFT(CONCAT(N'Valor no numérico en stock_minimo: «', s.stock_minimo, N'».'), 300)
            WHEN etl.fn_a_decimal(s.stock_minimo) < 0 THEN N'Valor negativo en stock_minimo.'
            WHEN s.stock_maximo IS NOT NULL AND etl.fn_a_decimal(s.stock_maximo) IS NULL
                THEN LEFT(CONCAT(N'Valor no numérico en stock_maximo: «', s.stock_maximo, N'».'), 300)
            WHEN etl.fn_a_decimal(s.stock_maximo) < 0 THEN N'Valor negativo en stock_maximo.'
            WHEN etl.fn_a_decimal(s.stock_minimo) > etl.fn_a_decimal(s.stock_maximo) THEN N'El stock mínimo es mayor que el stock máximo.'
            WHEN EXISTS (SELECT 1 FROM inv.producto p WHERE p.codigo = s.codigo AND p.origen = 'LATGROUP' AND p.id_origen <> s.clave_origen)
                THEN N'Fila duplicada: mismo código de producto.'
            WHEN EXISTS (SELECT 1 FROM inv.producto p WHERE p.codigo = s.codigo AND p.origen <> 'LATGROUP')
                THEN LEFT(CONCAT(N'Ya existe un producto con el código «', s.codigo, N'» registrado con otro origen; no se modifica.'), 300)
            END
        FROM etl.stg_producto s
        WHERE s.id_carga = @id_carga;

        WITH d AS (SELECT motivo_rechazo, ROW_NUMBER() OVER (PARTITION BY codigo ORDER BY fila) AS n
                   FROM etl.stg_producto WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
        UPDATE d SET motivo_rechazo = N'Fila duplicada: mismo código de producto.' WHERE n > 1;

        -- Laboratorio y proveedor son opcionales: si la clave no existe se quita con advertencia.
        UPDATE s SET clave_laboratorio = NULL
        OUTPUT 'producto', inserted.fila, inserted.clave_origen,
               N'Laboratorio no encontrado: el producto se registra sin laboratorio.', LEFT(deleted.clave_laboratorio, 200)
        INTO @adv (entidad, fila, clave_origen, motivo, valor)
        FROM etl.stg_producto s
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL AND s.clave_laboratorio IS NOT NULL
          AND NOT EXISTS (SELECT 1 FROM etl.stg_laboratorio l WHERE l.id_carga = s.id_carga AND l.clave_origen = s.clave_laboratorio AND l.motivo_rechazo IS NULL);

        UPDATE s SET clave_proveedor = NULL
        OUTPUT 'producto', inserted.fila, inserted.clave_origen,
               N'Proveedor no encontrado: el producto se registra sin proveedor.', LEFT(deleted.clave_proveedor, 200)
        INTO @adv (entidad, fila, clave_origen, motivo, valor)
        FROM etl.stg_producto s
        WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL AND s.clave_proveedor IS NOT NULL
          AND NOT EXISTS (SELECT 1 FROM etl.stg_proveedor p WHERE p.id_carga = s.id_carga AND p.clave_origen = s.clave_proveedor AND p.motivo_rechazo IS NULL);

        -- ---------------------------------------------------------------- lote
        UPDATE etl.stg_lote
        SET motivo_rechazo = NULL, clave_origen = etl.fn_limpiar(clave_origen), clave_producto = etl.fn_limpiar(clave_producto),
            numero_lote = etl.fn_limpiar(numero_lote), fecha_fabricacion = etl.fn_limpiar(fecha_fabricacion),
            fecha_vencimiento = etl.fn_limpiar(fecha_vencimiento), clave_proveedor = etl.fn_limpiar(clave_proveedor),
            costo_unitario = etl.fn_limpiar(costo_unitario), estado = ISNULL(etl.fn_limpiar(estado), N'Activo')
        WHERE id_carga = @id_carga;

        UPDATE s
        SET motivo_rechazo = CASE
            WHEN NOT EXISTS (SELECT 1 FROM etl.stg_producto p WHERE p.id_carga = s.id_carga AND p.clave_origen = s.clave_producto AND p.motivo_rechazo IS NULL)
                THEN LEFT(CONCAT(N'El producto del lote fue rechazado o no existe en la carga: «', s.clave_producto, N'».'), 300)
            WHEN s.numero_lote IS NULL THEN N'Campo obligatorio vacío: lote.'
            WHEN LEN(s.numero_lote) > 50 THEN N'El número de lote supera los 50 caracteres.'
            WHEN s.fecha_vencimiento IS NOT NULL AND etl.fn_a_fecha(s.fecha_vencimiento) IS NULL
                THEN LEFT(CONCAT(N'Fecha de vencimiento inválida: «', s.fecha_vencimiento, N'».'), 300)
            WHEN s.fecha_fabricacion IS NOT NULL AND etl.fn_a_fecha(s.fecha_fabricacion) IS NULL
                THEN LEFT(CONCAT(N'Fecha de fabricación inválida: «', s.fecha_fabricacion, N'».'), 300)
            WHEN etl.fn_a_fecha(s.fecha_vencimiento) < etl.fn_a_fecha(s.fecha_fabricacion)
                THEN N'La fecha de vencimiento es anterior a la de fabricación.'
            WHEN s.costo_unitario IS NOT NULL AND etl.fn_a_decimal(s.costo_unitario) IS NULL
                THEN LEFT(CONCAT(N'Valor no numérico en costo_unitario: «', s.costo_unitario, N'».'), 300)
            WHEN etl.fn_a_decimal(s.costo_unitario) < 0 THEN N'Valor negativo en costo_unitario.'
            WHEN s.estado NOT IN (N'Activo', N'Anulado') THEN LEFT(CONCAT(N'Estado de lote no válido: «', s.estado, N'».'), 300)
            WHEN EXISTS (SELECT 1 FROM inv.lote l JOIN inv.producto p ON p.id = l.id_producto
                         WHERE p.origen = 'LATGROUP' AND p.id_origen = s.clave_producto AND l.numero_lote = s.numero_lote
                           AND l.origen = 'LATGROUP' AND l.id_origen <> s.clave_origen)
                THEN N'Lote duplicado: mismo producto y número de lote.'
            WHEN EXISTS (SELECT 1 FROM inv.lote l JOIN inv.producto p ON p.id = l.id_producto
                         WHERE p.origen = 'LATGROUP' AND p.id_origen = s.clave_producto AND l.numero_lote = s.numero_lote
                           AND l.origen <> 'LATGROUP')
                THEN LEFT(CONCAT(N'Ya existe el lote «', s.numero_lote, N'» del producto con otro origen; no se modifica.'), 300)
            END
        FROM etl.stg_lote s
        WHERE s.id_carga = @id_carga;

        -- Dos lotes del mismo producto que coinciden al recortar espacios: se conserva el de menor id (DD35).
        WITH d AS (SELECT motivo_rechazo,
                          ROW_NUMBER() OVER (PARTITION BY clave_producto, numero_lote
                                             ORDER BY TRY_CAST(clave_origen AS bigint), clave_origen, fila) AS n
                   FROM etl.stg_lote WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
        UPDATE d SET motivo_rechazo = N'Lote duplicado: mismo producto y número de lote.' WHERE n > 1;

        -- Vencimiento de relleno (01/01/2050 o posterior): sin vencimiento, con advertencia (DD35).
        UPDATE etl.stg_lote SET fecha_vencimiento = NULL
        OUTPUT 'lote', inserted.fila, inserted.clave_origen,
               N'Vencimiento de relleno (01/01/2050 o posterior): se registra sin vencimiento.', LEFT(deleted.fecha_vencimiento, 200)
        INTO @adv (entidad, fila, clave_origen, motivo, valor)
        WHERE id_carga = @id_carga AND motivo_rechazo IS NULL AND etl.fn_a_fecha(fecha_vencimiento) >= '2050-01-01';

        INSERT etl.rechazo (id_carga, entidad, fila, clave_origen, severidad, motivo)
        SELECT @id_carga, 'lote', fila, clave_origen, 'Advertencia', N'Lote sin fecha de vencimiento: se considera vigente.'
        FROM etl.stg_lote
        WHERE id_carga = @id_carga AND motivo_rechazo IS NULL AND fecha_vencimiento IS NULL;

        INSERT etl.rechazo (id_carga, entidad, fila, clave_origen, severidad, motivo)
        SELECT @id_carga, 'lote', fila, clave_origen, 'Advertencia', N'Lote sin costo unitario: se registra 0.'
        FROM etl.stg_lote
        WHERE id_carga = @id_carga AND motivo_rechazo IS NULL AND ISNULL(etl.fn_a_decimal(costo_unitario), 0) = 0;

        UPDATE s SET clave_proveedor = NULL
        FROM etl.stg_lote s
        WHERE s.id_carga = @id_carga AND s.clave_proveedor IS NOT NULL
          AND NOT EXISTS (SELECT 1 FROM etl.stg_proveedor p WHERE p.id_carga = s.id_carga AND p.clave_origen = s.clave_proveedor AND p.motivo_rechazo IS NULL);

        -- ---------------------------------------------------------------- stock
        UPDATE etl.stg_stock
        SET motivo_rechazo = NULL, clave_origen = etl.fn_limpiar(clave_origen), clave_lote = etl.fn_limpiar(clave_lote),
            clave_almacen = etl.fn_limpiar(clave_almacen), cantidad = etl.fn_limpiar(cantidad)
        WHERE id_carga = @id_carga;

        UPDATE s
        SET motivo_rechazo = CASE
            WHEN NOT EXISTS (SELECT 1 FROM etl.stg_lote l WHERE l.id_carga = s.id_carga AND l.clave_origen = s.clave_lote AND l.motivo_rechazo IS NULL)
                THEN LEFT(CONCAT(N'El lote fue rechazado o no existe en la carga: «', s.clave_lote, N'».'), 300)
            WHEN NOT EXISTS (SELECT 1 FROM etl.stg_almacen a WHERE a.id_carga = s.id_carga AND a.clave_origen = s.clave_almacen AND a.motivo_rechazo IS NULL)
                THEN LEFT(CONCAT(N'El almacén fue rechazado o no existe en la carga: «', s.clave_almacen, N'».'), 300)
            WHEN s.cantidad IS NULL THEN N'Campo obligatorio vacío: cantidad.'
            WHEN etl.fn_a_decimal(s.cantidad) IS NULL THEN LEFT(CONCAT(N'Valor no numérico en cantidad: «', s.cantidad, N'».'), 300)
            WHEN etl.fn_a_decimal(s.cantidad) < 0 THEN N'Valor negativo en cantidad.'
            END
        FROM etl.stg_stock s
        WHERE s.id_carga = @id_carga;

        WITH d AS (SELECT motivo_rechazo, ROW_NUMBER() OVER (PARTITION BY clave_lote, clave_almacen ORDER BY fila) AS n
                   FROM etl.stg_stock WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
        UPDATE d SET motivo_rechazo = N'Fila duplicada: mismo lote y almacén.' WHERE n > 1;

        -- ---------------------------------------------------------------- movimiento
        UPDATE etl.stg_movimiento
        SET motivo_rechazo = NULL, clave_origen = etl.fn_limpiar(clave_origen), fecha = etl.fn_limpiar(fecha),
            clave_lote = etl.fn_limpiar(clave_lote), clave_almacen = etl.fn_limpiar(clave_almacen),
            tipo = UPPER(etl.fn_limpiar(tipo)), cantidad = etl.fn_limpiar(cantidad),
            documento_referencia = LEFT(etl.fn_limpiar(documento_referencia), 50)
        WHERE id_carga = @id_carga;

        UPDATE s
        SET motivo_rechazo = CASE
            WHEN NOT EXISTS (SELECT 1 FROM etl.stg_lote l WHERE l.id_carga = s.id_carga AND l.clave_origen = s.clave_lote AND l.motivo_rechazo IS NULL)
                THEN LEFT(CONCAT(N'El lote fue rechazado o no existe en la carga: «', s.clave_lote, N'».'), 300)
            WHEN NOT EXISTS (SELECT 1 FROM etl.stg_almacen a WHERE a.id_carga = s.id_carga AND a.clave_origen = s.clave_almacen AND a.motivo_rechazo IS NULL)
                THEN LEFT(CONCAT(N'El almacén fue rechazado o no existe en la carga: «', s.clave_almacen, N'».'), 300)
            WHEN etl.fn_a_fecha(s.fecha) IS NULL THEN LEFT(CONCAT(N'Fecha de movimiento inválida: «', s.fecha, N'».'), 300)
            WHEN s.tipo IS NULL OR s.tipo NOT IN ('INGRESO', 'SALIDA') THEN LEFT(CONCAT(N'Tipo de movimiento no válido: «', s.tipo, N'».'), 300)
            WHEN ISNULL(etl.fn_a_decimal(s.cantidad), 0) <= 0 THEN N'La cantidad del movimiento debe ser mayor que cero.'
            END
        FROM etl.stg_movimiento s
        WHERE s.id_carga = @id_carga;

        WITH d AS (SELECT motivo_rechazo, ROW_NUMBER() OVER (PARTITION BY clave_origen ORDER BY fila) AS n
                   FROM etl.stg_movimiento WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
        UPDATE d SET motivo_rechazo = N'Fila duplicada: mismo movimiento.' WHERE n > 1;

        -- ---------------------------------------------------------------- registro de rechazos
        INSERT etl.rechazo (id_carga, entidad, fila, clave_origen, severidad, motivo)
        SELECT @id_carga, 'categoria', fila, clave_origen, 'Rechazo', motivo_rechazo FROM etl.stg_categoria WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL
        UNION ALL SELECT @id_carga, 'laboratorio', fila, clave_origen, 'Rechazo', motivo_rechazo FROM etl.stg_laboratorio WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL
        UNION ALL SELECT @id_carga, 'unidad_medida', fila, clave_origen, 'Rechazo', motivo_rechazo FROM etl.stg_unidad_medida WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL
        UNION ALL SELECT @id_carga, 'proveedor', fila, clave_origen, 'Rechazo', motivo_rechazo FROM etl.stg_proveedor WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL
        UNION ALL SELECT @id_carga, 'almacen', fila, clave_origen, 'Rechazo', motivo_rechazo FROM etl.stg_almacen WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL
        UNION ALL SELECT @id_carga, 'producto', fila, clave_origen, 'Rechazo', motivo_rechazo FROM etl.stg_producto WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL
        UNION ALL SELECT @id_carga, 'lote', fila, clave_origen, 'Rechazo', motivo_rechazo FROM etl.stg_lote WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL
        UNION ALL SELECT @id_carga, 'stock', fila, clave_origen, 'Rechazo', motivo_rechazo FROM etl.stg_stock WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL
        UNION ALL SELECT @id_carga, 'movimiento', fila, clave_origen, 'Rechazo', motivo_rechazo FROM etl.stg_movimiento WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL;

        SELECT @leidas = SUM(n), @rechazadas = SUM(r)
        FROM (SELECT COUNT(*) AS n, COUNT(motivo_rechazo) AS r FROM etl.stg_categoria WHERE id_carga = @id_carga
              UNION ALL SELECT COUNT(*), COUNT(motivo_rechazo) FROM etl.stg_laboratorio WHERE id_carga = @id_carga
              UNION ALL SELECT COUNT(*), COUNT(motivo_rechazo) FROM etl.stg_unidad_medida WHERE id_carga = @id_carga
              UNION ALL SELECT COUNT(*), COUNT(motivo_rechazo) FROM etl.stg_proveedor WHERE id_carga = @id_carga
              UNION ALL SELECT COUNT(*), COUNT(motivo_rechazo) FROM etl.stg_almacen WHERE id_carga = @id_carga
              UNION ALL SELECT COUNT(*), COUNT(motivo_rechazo) FROM etl.stg_producto WHERE id_carga = @id_carga
              UNION ALL SELECT COUNT(*), COUNT(motivo_rechazo) FROM etl.stg_lote WHERE id_carga = @id_carga
              UNION ALL SELECT COUNT(*), COUNT(motivo_rechazo) FROM etl.stg_stock WHERE id_carga = @id_carga
              UNION ALL SELECT COUNT(*), COUNT(motivo_rechazo) FROM etl.stg_movimiento WHERE id_carga = @id_carga) t;

        UPDATE etl.carga SET productos_fuente = (SELECT COUNT(*) FROM etl.stg_producto WHERE id_carga = @id_carga)
        WHERE id = @id_carga;
    END

    INSERT etl.rechazo (id_carga, entidad, fila, clave_origen, severidad, motivo, valor)
    SELECT @id_carga, entidad, fila, clave_origen, 'Advertencia', motivo, valor FROM @adv;

    SET @advertencias = (SELECT COUNT(*) FROM etl.rechazo WHERE id_carga = @id_carga AND severidad = 'Advertencia');

    DECLARE @porcentaje decimal(5, 2) =
        CASE WHEN ISNULL(@leidas, 0) = 0 THEN 0 ELSE CAST(ROUND(@rechazadas * 100.0 / @leidas, 2) AS decimal(5, 2)) END;

    UPDATE etl.carga
    SET filas_leidas = ISNULL(@leidas, 0), filas_rechazadas = ISNULL(@rechazadas, 0),
        advertencias = @advertencias, porcentaje_rechazo = @porcentaje
    WHERE id = @id_carga;

    SELECT ISNULL(@leidas, 0) AS filas_leidas, ISNULL(@rechazadas, 0) AS filas_rechazadas,
           @advertencias AS advertencias, @porcentaje AS porcentaje_rechazo;
END
GO
