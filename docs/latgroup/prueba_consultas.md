# Prueba de las consultas de extracción

Fecha: 10/10/2026 18:25 · compañía `004` · tipos de ítem `1,3,6` · movimientos desde 10/10/2025

Cada consulta se ejecutó con `LIMIT 5` y con `COUNT(*)`. Solo se registran columnas y cantidades.

| Archivo | Entidad | Filas con LIMIT 5 | Filas totales | Columnas |
|---|---|---:|---:|---|
| `01_categoria.sql` | categoria | 5 | 32 | clave_origen, nombre, descripcion, activo |
| `02_laboratorio.sql` | laboratorio | 5 | 13 | clave_origen, nombre, activo |
| `03_unidad_medida.sql` | unidad_medida | 5 | 7 | clave_origen, codigo, nombre, activo |
| `04_proveedor.sql` | proveedor | 3 | 3 | clave_origen, ruc, razon_social, activo |
| `05_almacen.sql` | almacen | 5 | 61 | clave_origen, codigo, nombre, tipo, activo |
| `06_producto.sql` | producto | 5 | 152 | clave_origen, codigo, nombre, clave_categoria, clave_laboratorio, clave_unidad_medida, clave_proveedor, presentacion, concentracion, registro_sanitario, principio_activo, stock_minimo, stock_maximo, activo |
| `07_lote.sql` | lote | 5 | 208 | clave_origen, clave_producto, numero_lote, fecha_fabricacion, fecha_vencimiento, clave_proveedor, costo_unitario, fuente_costo, estado |
| `08_stock.sql` | stock | 5 | 1,500 | clave_origen, clave_lote, clave_almacen, cantidad |
| `09_movimiento.sql` | movimiento | 5 | 28,378 | clave_origen, fecha, clave_lote, clave_almacen, tipo, cantidad, documento_referencia |
