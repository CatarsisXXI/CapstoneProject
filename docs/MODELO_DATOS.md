# Modelo de datos objetivo · Base `PharmaElite_SBI`

Modelo de partida para SQL Server 2025 Express. Se construye con Entity Framework Core (código
primero) más scripts SQL para vistas y procedimientos. Después de la Fase 1 puede ampliarse con
atributos que existan en `latgroup` y sean útiles (por ejemplo, forma farmacéutica), registrando el
cambio en `docs/DECISIONES.md`. Lo que no debe cambiar sin consultar: los esquemas, las claves
naturales, las reglas de unicidad y las columnas de control (`origen`, `id_origen`,
`modificado_en_sbi`, `version`).

## Convenciones físicas
- Tablas en `snake_case` singular dentro de su esquema; columnas en `snake_case`. Se aplica con una
  convención propia en `OnModelCreating` (sin paquetes adicionales), también a las tablas de Identity.
- Claves primarias `id` (`int IDENTITY`; `bigint` en tablas de alto volumen). Claves foráneas
  `id_<entidad>`.
- Fechas de negocio en `date` (`DateOnly` en C#); marcas de tiempo en `datetime2(0)`.
- Cantidades `decimal(18,2)`; costos `decimal(18,4)`; porcentajes `decimal(5,2)`.
- Texto en `nvarchar` con longitud explícita. `nvarchar(max)` solo para JSON de auditoría.
- Columnas de control en las tablas operativas: `origen varchar(10)` (`LATGROUP`, `ARCHIVO`, `SBI`),
  `id_origen nvarchar(50)` (clave en la fuente), `fecha_creacion`, `fecha_modificacion`.
  Índice único filtrado `(origen, id_origen) WHERE id_origen IS NOT NULL`.
- `version rowversion` en producto, lote y stock para concurrencia optimista.
- Restricciones `CHECK` para las reglas que la base puede garantizar (no negativos, mínimo ≤ máximo,
  vencimiento ≥ fabricación, valores permitidos de estado y tipo).

## Esquema `seg` · seguridad, parámetros y auditoría

| Tabla | Columnas principales | Reglas |
|---|---|---|
| `seg.usuario` | Columnas de `IdentityUser<int>` más `nombre_completo` (120), `area` (80), `cargo` (80), `estado` (tinyint: 1 Pendiente, 2 Activo, 3 Rechazado, 4 Inactivo), `motivo_solicitud` (300), `motivo_rechazo` (300), `debe_cambiar_clave` bit, `fecha_registro`, `fecha_aprobacion`, `id_aprobado_por`, `ultimo_acceso` | `user_name` y `email` únicos |
| `seg.rol` | Columnas de `IdentityRole<int>` más `descripcion` (200), `es_sistema` bit, `orden` | Los seis perfiles de `REQUISITOS.md` §5.1 se siembran con `es_sistema = 1` y no se eliminan |
| `seg.usuario_rol`, `seg.rol_claim`, `seg.usuario_claim`, `seg.usuario_login`, `seg.usuario_token` | Tablas estándar de Identity renombradas | Permisos en `seg.rol_claim` con `claim_type = 'permiso'` |
| `seg.parametro` | `clave` (PK, 50), `valor` (200), `tipo` (entero, decimal, texto), `descripcion` (200), `fecha_modificacion`, `modificado_por` | Sembrar los de `REQUISITOS.md` §7.8 |
| `seg.auditoria` | `id` bigint, `fecha_hora`, `id_usuario`, `nombre_usuario`, `accion` (Insertar, Modificar, Eliminar, Desactivar, Anular, Aprobar, Rechazar, CambiarPermisos, InicioSesion, IntentoFallido, Bloqueo), `entidad` (60), `id_registro` (50), `valores_anteriores` y `valores_nuevos` (JSON), `direccion_ip` (45) | Índices por `fecha_hora` y por `(entidad, id_registro)`. Nunca guarda hashes de contraseña ni sellos de seguridad |

## Esquema `inv` · datos operativos

| Tabla | Columnas principales | Reglas |
|---|---|---|
| `inv.categoria` | `nombre` (100), `descripcion` (200), `activo` + control | `nombre` único |
| `inv.laboratorio` | `nombre` (150), `activo` + control | `nombre` único |
| `inv.unidad_medida` | `codigo` (10), `nombre` (50), `activo` + control | `codigo` único |
| `inv.proveedor` | `ruc` char(11) nulo, `razon_social` (200), `activo` + control | `ruc` único cuando no es nulo. Sin teléfonos, correos ni contactos personales |
| `inv.almacen` | `codigo` (20), `nombre` (100), `activo` + control | `codigo` y `nombre` únicos |
| `inv.producto` | `codigo` (50), `nombre` (200), `id_categoria`, `id_laboratorio` nulo, `id_unidad_medida`, `id_proveedor` nulo (habitual), `presentacion` (100), `concentracion` (100), `registro_sanitario` (30), `stock_minimo`, `stock_maximo` nulo (sin máximo definido), `activo`, `modificado_en_sbi` bit, `version` + control | `codigo` único; `stock_minimo ≥ 0`; `stock_maximo IS NULL OR stock_maximo ≥ stock_minimo`; índice por `nombre` |
| `inv.lote` | `id_producto`, `numero_lote` (50), `fecha_fabricacion` nula, `fecha_vencimiento` nula, `id_proveedor` nulo, `costo_unitario`, `estado` (`Activo`, `Anulado`), `motivo_anulacion` (300), `modificado_en_sbi`, `version` + control | `(id_producto, numero_lote)` único; vencimiento ≥ fabricación; costo ≥ 0; índice por `fecha_vencimiento` |
| `inv.stock` | `id_lote`, `id_almacen`, `cantidad`, `fecha_actualizacion`, `origen`, `version` | `(id_lote, id_almacen)` único; `cantidad ≥ 0`; índice por `id_almacen` |
| `inv.movimiento` | `id` bigint, `fecha_hora`, `id_lote`, `id_almacen`, `tipo` (INGRESO, SALIDA, AJUSTE_POSITIVO, AJUSTE_NEGATIVO, SINCRONIZACION), `cantidad`, `stock_anterior`, `stock_nuevo`, `motivo` (300), `documento_referencia` (50, sin datos del cliente), `id_carga` nulo, `id_usuario` nulo, `origen` | `cantidad > 0`; índices por `(id_lote, fecha_hora)` y por `fecha_hora` |
| `inv.conteo` | `fecha_conteo`, `id_almacen`, `estado` (`Abierto`, `Cerrado`), `observacion` (300), `id_usuario_responsable`, `fecha_apertura`, `fecha_cierre`, `id_usuario_cierre` | Un conteo cerrado es inmutable |
| `inv.conteo_detalle` | `id_conteo`, `id_lote`, `stock_sistema` (fijado al abrir), `cantidad_contada` nula, `diferencia` calculada persistida (`cantidad_contada − stock_sistema`), `observacion` (200) | `(id_conteo, id_lote)` único; `cantidad_contada ≥ 0` |

### Vistas de `inv` (las usa la aplicación)
- `inv.vw_stock_lote`: una fila por lote activo y almacén, con producto, categoría, laboratorio,
  unidad, proveedor, almacén, número de lote, vencimiento, días restantes, estado de vencimiento,
  cantidad, costo unitario, valor y origen.
- `inv.vw_stock_producto`: una fila por producto activo con stock total, stock disponible (sin
  vencidos), mínimo, máximo, estado del stock, valor, vencimiento más próximo y cantidad de lotes.
  Un producto sin lotes aparece con stock 0 (HU01 CA3).
- El estado se calcula en la vista con `CASE`, idéntico a la regla de `SBI.Dominio`. Una prueba de
  coherencia compara ambos resultados con los mismos datos.

## Esquema `etl` · cargas y staging

| Tabla | Columnas principales |
|---|---|
| `etl.carga` | `tipo` (MIGRACION_COMPLETA, SINCRONIZACION, ARCHIVO), `origen` (255: `latgroup` o nombre del archivo), `simulada` bit, `fecha_inicio`, `fecha_fin`, `id_usuario` nulo, `usuario_sistema` (100, para la consola), `filas_leidas`, `filas_insertadas`, `filas_actualizadas`, `filas_rechazadas`, `advertencias`, `porcentaje_rechazo`, `estado` (En proceso, Completada, Fallida, Simulada), `mensaje` (1000) |
| `etl.rechazo` | `id_carga`, `entidad` (30), `fila`, `clave_origen` (100), `severidad` (Rechazo, Advertencia), `motivo` (300), `valor` (200) |
| `etl.diferencia` | `id_carga`, `entidad`, `id_registro`, `campo` (60), `valor_sbi` (200), `valor_fuente` (200) |
| `etl.stg_inventario` | Formato plano del archivo del Sprint 1 (16 columnas de texto) + `id_carga`, `fila`, `motivo_rechazo` |
| `etl.stg_categoria`, `stg_laboratorio`, `stg_unidad_medida`, `stg_proveedor`, `stg_almacen`, `stg_producto`, `stg_lote`, `stg_stock`, `stg_movimiento` | Mismas columnas de negocio que su tabla destino, todas `nvarchar`, + `id_stg` bigint, `id_carga`, `fila`, `clave_origen`, `motivo_rechazo` |

### Procedimientos
- `etl.usp_validar_carga @id_carga`: aplica las validaciones de `REQUISITOS.md` §7.5 en bloque
  (sin cursores), registra rechazos y advertencias, propaga el rechazo de un producto a sus lotes y
  su stock, y devuelve filas leídas, rechazadas y porcentaje.
- `etl.usp_distribuir_archivo @id_carga`: reparte las filas válidas de `stg_inventario` en las
  tablas `stg_*` por entidad.
- `etl.usp_aplicar_carga @id_carga, @simular bit`: dentro de una transacción, verifica los umbrales
  (DD13 y DD24) y aplica `MERGE` en orden de dependencia: catálogos → proveedor → almacén →
  producto → lote → stock → movimiento. Respeta la propiedad de los datos (DD17): no modifica
  registros con origen `SBI`, no sobrescribe campos de registros con `modificado_en_sbi = 1`
  (registra la diferencia en `etl.diferencia`) y deja en 0 el stock de lotes de `latgroup` que ya
  no aparecen en la fuente. Registra en `inv.movimiento` (tipo SINCRONIZACION) cada cambio de stock.
  Con `@simular = 1` calcula todo y revierte. Con error, revierte y deja la carga «Fallida».
- `dw.usp_generar_corte @id_carga, @origen`: actualiza las dimensiones (tipo 1) y copia el estado
  vigente de `inv` a `dw.hecho_inventario` con un nuevo `id_corte`.
- `dw.usp_registrar_conteo @id_conteo`: al cerrar un conteo, copia su detalle a `dw.hecho_conteo`.

Los scripts de vistas y procedimientos viven en `database/sql/` con nombre numerado
(`010_inv_vistas.sql`, `020_etl_procedimientos.sql`, …), usan `CREATE OR ALTER` y se ejecutan
desde las migraciones de EF Core con `migrationBuilder.Sql(...)` leyendo recursos incrustados.

## Esquema `dw` · almacén de datos por cortes

| Tabla | Columnas principales |
|---|---|
| `dw.dim_tiempo` | `id_fecha` (int AAAAMMDD, PK), `fecha`, `dia`, `mes`, `nombre_mes`, `trimestre`, `anio`, `dia_semana`, `nombre_dia`, `es_fin_de_semana`. Sembrada del 01/01/2024 al 31/12/2028 (DD08) |
| `dw.dim_producto` | `id_producto` (= `inv.producto.id`), `codigo`, `nombre`, `categoria`, `laboratorio`, `unidad_medida`, `presentacion`, `activo` |
| `dw.dim_almacen` | `id_almacen`, `codigo`, `nombre` |
| `dw.dim_proveedor` | `id_proveedor`, `ruc`, `razon_social` |
| `dw.corte` | `id_corte`, `fecha_hora`, `id_fecha`, `id_carga` nulo, `origen` (Carga, Manual, Programado), `usuario` |
| `dw.hecho_inventario` | `id` bigint, `id_corte`, `id_fecha`, `id_producto`, `id_almacen`, `id_proveedor`, `numero_lote`, `fecha_vencimiento`, `estado_vencimiento`, `cantidad`, `stock_minimo`, `stock_maximo`, `costo_unitario`, `valor` |
| `dw.hecho_conteo` | `id` bigint, `id_conteo`, `id_fecha`, `id_producto`, `id_almacen`, `numero_lote`, `stock_sistema`, `cantidad_contada`, `diferencia_absoluta` |

### Vistas de `dw` (Power BI y reportes históricos)
- `dw.vw_stock_vigente`: último corte, agregado por producto, con las mismas primeras columnas que
  la vista del Sprint 1 (`codigo, nombre, categoria, laboratorio, unidad_medida, stock,
  stock_minimo, stock_maximo, valor, vence_primero, lotes`) más `stock_disponible` y `estado`. Así el
  informe de Power BI existente solo cambia de base de datos.
- `dw.vw_historico_stock`: stock y valor por corte, fecha y producto.
- `dw.vw_exactitud_conteo`: exactitud por conteo cerrado.

## Esquema `rpt` · reportes

| Tabla | Columnas principales |
|---|---|
| `rpt.reporte` | `codigo` char(3) único, `nombre` (100), `descripcion` (300), `tipo` (Operativo, De control, De administración, De gestión), `ruta` (100), `permiso` (60), `sprint` tinyint, `orden`, `activo` |
| `rpt.consulta` | `id` bigint, `fecha_hora`, `id_usuario`, `codigo_reporte`, `filtros` (1000), `duracion_ms`, `filas` |

## Usuarios de base de datos (plan de seguridad SD01)
Script opcional `database/seguridad/usuarios_bd.sql`, con contraseñas como variables SQLCMD
(`$(ClaveSbiApp)`, `$(ClavePowerBi)`) y nunca escritas en el archivo:
- `sbi_app`: `db_datareader`, `db_datawriter` y `EXECUTE` sobre `etl` y `dw`. Lo usa la aplicación
  cuando se instala en un equipo de la empresa.
- `sbi_powerbi`: solo `SELECT` sobre el esquema `dw`.
En desarrollo se usa autenticación de Windows. Las migraciones las ejecuta la cuenta del desarrollador.

## Ampliaciones aplicadas (DD31, DD34, DD36)
| Tabla u objeto | Cambio |
|---|---|
| `inv.almacen` | `tipo varchar(15)` (APROBADOS, CUARENTENA, CONTRAMUESTRA, DEVOLUCIONES, BAJAS, OTRO) y `cuenta_disponible bit` |
| `inv.producto` | `principio_activo nvarchar(200)` |
| `inv.movimiento` | `id_origen nvarchar(50)` con índice único filtrado `(origen, id_origen)`; `stock_anterior` y `stock_nuevo` nulos |
| `etl.carga` | `productos_fuente int` |
| `etl.stg_*` | `id_destino int` |
| `dw.hecho_inventario` | `cantidad_disponible decimal(18,2)` |
| `dw.dim_almacen` | `tipo` |
| `rpt.reporte` | `historias nvarchar(50)` |
| `inv.fn_stock_producto(@id_almacen)` | Función con el cálculo por producto; `inv.vw_stock_producto` la usa sin filtro |
| `dw.fn_calendario`, `dw.usp_actualizar_dimensiones` | Calendario en español y dimensiones tipo 1, usados por los cortes |
| `etl.fn_a_decimal`, `etl.fn_a_fecha`, `etl.fn_ruc_valido`, `etl.fn_limpiar` | Conversión y validación de texto de staging |
| `inv.tr_conteo_inmutable`, `inv.tr_conteo_detalle_inmutable` | Un conteo cerrado no se modifica |

El stock disponible (DD26, DD31) excluye lotes vencidos o anulados y almacenes inactivos o con
`cuenta_disponible = 0`.

