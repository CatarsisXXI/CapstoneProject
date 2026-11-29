-- =====================================================================================
-- SBI-PE · 022 · etl.usp_distribuir_archivo
-- =====================================================================================
-- Reparte las filas válidas de etl.stg_inventario (archivo del Sprint 1) en las tablas etl.stg_*
-- por entidad, con claves naturales como clave de origen:
--   categoría, laboratorio y almacén por nombre; unidad por código; proveedor por RUC, código o
--   razón social; producto por código; lote por «código|lote»; stock por «código|lote|almacén».
-- Se ejecuta después de etl.usp_validar_carga y antes de etl.usp_aplicar_carga.
-- =====================================================================================
CREATE OR ALTER PROCEDURE etl.usp_distribuir_archivo
    @id_carga int
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM etl.carga WHERE id = @id_carga AND tipo = 'ARCHIVO')
        THROW 50002, N'La carga indicada no existe o no es de tipo ARCHIVO.', 1;

    DELETE FROM etl.stg_categoria WHERE id_carga = @id_carga;
    DELETE FROM etl.stg_laboratorio WHERE id_carga = @id_carga;
    DELETE FROM etl.stg_unidad_medida WHERE id_carga = @id_carga;
    DELETE FROM etl.stg_proveedor WHERE id_carga = @id_carga;
    DELETE FROM etl.stg_almacen WHERE id_carga = @id_carga;
    DELETE FROM etl.stg_producto WHERE id_carga = @id_carga;
    DELETE FROM etl.stg_lote WHERE id_carga = @id_carga;
    DELETE FROM etl.stg_stock WHERE id_carga = @id_carga;

    -- Filas válidas con los valores normalizados.
    SELECT s.fila,
           s.codigo_producto                                      AS codigo,
           LEFT(s.nombre_producto, 200)                           AS nombre,
           -- Categoría con mayúscula inicial, como en el Sprint 1.
           LEFT(UPPER(LEFT(s.categoria, 1)) + LOWER(SUBSTRING(s.categoria, 2, 500)), 100) AS categoria,
           LEFT(s.presentacion, 100)                              AS presentacion,
           LEFT(UPPER(ISNULL(s.unidad_medida, N'UND')), 10)       AS unidad,
           LEFT(s.laboratorio, 150)                               AS laboratorio,
           COALESCE(s.ruc_proveedor, s.codigo_proveedor, s.proveedor) AS clave_proveedor,
           s.ruc_proveedor                                        AS ruc,
           LEFT(COALESCE(s.proveedor, s.codigo_proveedor, s.ruc_proveedor), 200) AS proveedor,
           LEFT(s.almacen, 100)                                   AS almacen,
           s.lote,
           CONVERT(char(10), etl.fn_a_fecha(s.fecha_vencimiento), 23) AS fecha_vencimiento,
           CAST(etl.fn_a_decimal(s.stock_actual) AS nvarchar(50))  AS stock_actual,
           CAST(etl.fn_a_decimal(s.stock_minimo) AS nvarchar(50))  AS stock_minimo,
           CAST(etl.fn_a_decimal(s.stock_maximo) AS nvarchar(50))  AS stock_maximo,
           CAST(etl.fn_a_decimal(s.costo_unitario) AS nvarchar(50)) AS costo_unitario
    INTO #filas
    FROM etl.stg_inventario s
    WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL;

    INSERT etl.stg_categoria (id_carga, fila, clave_origen, nombre, activo)
    SELECT @id_carga, MIN(fila), categoria, categoria, N'1' FROM #filas GROUP BY categoria;

    INSERT etl.stg_laboratorio (id_carga, fila, clave_origen, nombre, activo)
    SELECT @id_carga, MIN(fila), laboratorio, laboratorio, N'1' FROM #filas WHERE laboratorio IS NOT NULL GROUP BY laboratorio;

    INSERT etl.stg_unidad_medida (id_carga, fila, clave_origen, codigo, nombre, activo)
    SELECT @id_carga, MIN(fila), unidad, unidad, unidad, N'1' FROM #filas GROUP BY unidad;

    INSERT etl.stg_proveedor (id_carga, fila, clave_origen, ruc, razon_social, activo)
    SELECT @id_carga, MIN(fila), LEFT(clave_proveedor, 100), MAX(ruc), MAX(proveedor), N'1'
    FROM #filas WHERE clave_proveedor IS NOT NULL GROUP BY clave_proveedor;

    -- Un almacén nuevo creado desde un archivo recibe el código ARC-<carga>-<n> y el tipo APROBADOS.
    INSERT etl.stg_almacen (id_carga, fila, clave_origen, codigo, nombre, tipo, activo)
    SELECT @id_carga, MIN(fila), almacen,
           LEFT(ISNULL((SELECT a.codigo FROM inv.almacen a WHERE a.nombre = f.almacen),
                       CONCAT(N'ARC-', @id_carga, N'-', ROW_NUMBER() OVER (ORDER BY MIN(fila)))), 20),
           almacen, N'APROBADOS', N'1'
    FROM #filas f GROUP BY almacen;

    -- Producto: la primera fila de cada código define sus datos.
    INSERT etl.stg_producto (id_carga, fila, clave_origen, codigo, nombre, clave_categoria, clave_laboratorio,
                             clave_unidad_medida, clave_proveedor, presentacion, stock_minimo, stock_maximo, activo)
    SELECT @id_carga, f.fila, f.codigo, f.codigo, f.nombre, f.categoria, f.laboratorio,
           f.unidad, LEFT(f.clave_proveedor, 100), f.presentacion, f.stock_minimo, f.stock_maximo, N'1'
    FROM (SELECT *, ROW_NUMBER() OVER (PARTITION BY codigo ORDER BY fila) AS n FROM #filas) f
    WHERE f.n = 1;

    INSERT etl.stg_lote (id_carga, fila, clave_origen, clave_producto, numero_lote, fecha_vencimiento,
                         clave_proveedor, costo_unitario, fuente_costo, estado)
    SELECT @id_carga, f.fila, LEFT(CONCAT(f.codigo, N'|', f.lote), 100), f.codigo, f.lote, f.fecha_vencimiento,
           LEFT(f.clave_proveedor, 100), f.costo_unitario, N'ARCHIVO', N'Activo'
    FROM (SELECT *, ROW_NUMBER() OVER (PARTITION BY codigo, lote ORDER BY fila) AS n FROM #filas) f
    WHERE f.n = 1;

    INSERT etl.stg_stock (id_carga, fila, clave_origen, clave_lote, clave_almacen, cantidad)
    SELECT @id_carga, fila, LEFT(CONCAT(codigo, N'|', lote, N'|', almacen), 100),
           LEFT(CONCAT(codigo, N'|', lote), 100), almacen, stock_actual
    FROM #filas;

    DROP TABLE #filas;
END
GO
