# Análisis de la base `latgroup`

> Reglas seguidas: solo consultas de lectura; ningún dato personal (clientes, usuarios, empleados,
> contactos); ningún costo ni precio en este documento; las muestras se limitaron a productos y
> catálogos, con `LIMIT`. Detalle técnico completo en `docs/latgroup/inventario_esquema.md` (y `.json`)
> y en `docs/latgroup/prueba_consultas.md`.

Fecha del análisis: 10/10/2026 · Versión de MySQL: 8.0.46 · Juego de caracteres: `utf8mb4`
(collation `utf8mb4_0900_ai_ci`)
Cuenta usada: `sbi_lectura@localhost` · Privilegios verificados (`SHOW GRANTS`):
`GRANT USAGE ON *.* TO sbi_lectura@localhost` y
`GRANT SELECT, SHOW VIEW ON latgroup.* TO sbi_lectura@localhost` (solo lectura, DD15).

## 1. Resumen para el autor

`latgroup` es el sistema completo del grupo: ventas, facturación, visitas médicas, contabilidad e
inventario, con **264 tablas** y sin vistas, procedimientos ni disparadores. Guarda datos de **dos
empresas**: `004` PHARMA ELITE S.A.C. y `005` INTEGRAL MEDICAL SUPPORT S.A.C.; se propone migrar
solo la `004`.

El inventario está bien organizado: cada producto tiene **lotes** con número y fecha de vencimiento,
y el **stock se guarda por lote y almacén** en la tabla `karprxla`, que coincide con el kardex
recalculado desde los movimientos en 1 510 de 1 511 combinaciones. Pharma Elite tiene **61 almacenes**
(droguería y 11 boticas), cada uno dividido en aprobados, cuarentena, contramuestra, devoluciones y
bajas.

Se trasladarían **152 productos** (76 productos, 69 suministros y 7 empaques), **208 lotes**,
**1 500 registros de stock** (370 650 unidades) y **28 378 movimientos diarios agregados** desde el
01/04/2026, sin ningún dato de clientes, usuarios ni precios de venta.

Hay cuatro puntos que necesitan tu decisión (sección 9): si el stock en cuarentena, devoluciones y
bajas cuenta como disponible; qué categoría reciben los 127 productos que no tienen una; si se
incluyen suministros y empaques; y cómo tratar la falta de proveedores (latgroup casi no los registra).

## 2. Tablas relevantes

| Tabla | Filas | Entidad del SBI | Uso | Observaciones |
|---|---:|---|---|---|
| `compania` | 2 | — | Solo referencia | `004` PHARMA ELITE S.A.C. y `005` INTEGRAL MEDICAL SUPPORT S.A.C. Filtro `@compania = '004'` |
| `productos` | 629 | Producto | Se migra | 152 de la compañía 004 con tipo Producto, Suministro o Empaque |
| `prodxcompania` | 243 | Producto | Se migra (filtro) | Qué productos pertenecen a cada compañía |
| `tipoitem` | 7 | — | Solo referencia | 1 Producto, 2 Servicio, 3 Suministro, 4 Otros, 5 Materia prima, 6 Empaque, 7 Anticipo |
| `categoria` | 29 | Categoría | Se migra | Solo 3 categorías están en uso |
| `laboratorio` | 363 | Laboratorio | Se migra | Solo los 13 usados por los productos migrados |
| `umedida` | 7 | Unidad de medida | Se migra | UND, PQT, CAJ, GRM, BOB, KGM, TAB |
| `almacen` | 71 | Almacén | Se migra | 61 asignados a la compañía 004 |
| `almacenxcompania` | 71 | Almacén | Se migra (filtro) | Almacenes de cada compañía |
| `lotes` | 210 | Lote | Se migra | 208 con stock en la compañía 004. Sin fecha de fabricación |
| `karprxla` | 1 595 | Stock | **Se migra (fuente de verdad)** | Stock por compañía, almacén, producto y lote |
| `karprod` | 719 | Stock | Solo referencia | Stock por almacén y producto; difiere de `karprxla` en 4 de 679 pares |
| `karprxl` | 289 | Stock | Solo referencia | Stock por producto y lote; difiere de `karprxla` en 22 de 208 lotes |
| `kardexvsaldo` | 303 | Stock | Se usa para el costo | Costo promedio mensual por producto (meses cerrados abril a agosto de 2026) |
| `stock_mensual`, `saldo_stock_rin`, `rotacionstockinicial` | 0 | Stock | Solo referencia | Vacías |
| `loteactivoventa` | 1 596 | Lote | Solo referencia | Marca de lote habilitado para la venta por almacén |
| `movicab` | 45 472 | Movimiento | Se migra (agregado) | Cabecera: fecha, transacción, almacén. Su `idpersona` no se extrae |
| `movidxl` | 98 823 | Movimiento | Se migra (agregado) | Detalle por lote: cantidad por producto, lote y almacén |
| `movidet` | 98 006 | Movimiento | Solo referencia | Detalle por producto, sin lote |
| `movicomp` | 290 | Movimiento | Se usa para el costo | Costo de cada ítem de los movimientos de compra |
| `transaccion` | 25 | — | Solo referencia | Tipo y signo de cada movimiento (S suma, R resta) |
| `transfalmacenes` | 1 351 | Movimiento | Solo referencia | Enlace de transferencias entre almacenes |
| `ocomprac`, `ocomprad` | 22 | Proveedor | Se usa para el proveedor | Órdenes de compra: 2 proveedores y 3 productos |

Tablas sensibles (solo estructura y cantidad de filas; lista completa de 126 tablas en
`docs/latgroup/inventario_esquema.md`, sección 4):

| Tabla | Filas | Motivo de exclusión |
|---|---:|---|
| `personas` | 137 310 | Clientes, proveedores y empleados con documento, nombres, teléfonos y correo. Solo se lee RUC y razón social de proveedores con RUC 20 |
| `persdire` | 173 343 | Direcciones de personas |
| `vcliente`, `clientecredito` | 9 640 · 86 | Datos de clientes |
| `usuarios`, `usuarios_privilegios`, `usuariobitacora` | 306 · 24 356 · 62 641 | Usuarios, contraseñas y bitácora de latgroup |
| `vendedor`, `planillapersonal`, `rhdatousuario` | 2 633 · 757 · 93 | Personal de la empresa |
| `vmedico`, `medicoapmovil`, `visitamedicaregistro`, `record_llamada` | 91 074 · 237 685 · 23 827 · 327 421 | Médicos, visitas y llamadas |
| `pacienteseguro` y relacionadas | 2 096 | Pacientes |
| `vecabfa`, `pedicab`, `guiacab`, `kardexv`, `kardexv2` | ~45 039 · ~28 053 · ~2 562 · 54 500 · 50 404 | Cabeceras de venta, pedidos, guías y kardex valorizado con el cliente o su nombre |

## 3. Mapeo fuente → destino

| Tabla.columna en `latgroup` | Transformación | Tabla.columna en `PharmaElite_SBI` | Regla o validación |
|---|---|---|---|
| `categoria.idcategoria` | texto | `inv.categoria.id_origen` | origen `LATGROUP` |
| `categoria.nombre` · `descripcion` | recortar y unir espacios | `inv.categoria.nombre` · `descripcion` | nombre único |
| — (productos con `idcategoria = 0`) | categoría derivada del tipo de ítem: `TIPO-1` Sin clasificar, `TIPO-3` Suministros, `TIPO-6` Material de empaque | `inv.categoria` | Confirmado (10/10/2026) |
| `laboratorio.idlaboratorio` · `nombre` | recortar y unir espacios | `inv.laboratorio.id_origen` · `nombre` | nombre único |
| `umedida.idumedida` · `abreviatura` · `descripcion` | mayúsculas | `inv.unidad_medida.id_origen` · `codigo` · `nombre` | código único |
| `personas.idpersonas` · `numdocumento` · `razonsocial` | solo RUC 20 de proveedores de órdenes o compras de la 004 | `inv.proveedor.id_origen` · `ruc` · `razon_social` | RUC con dígito verificador; si es inválido, se migra sin RUC (advertencia) |
| `almacen.idalmacen` · `descripcion` | código `ALM-NNN`; tipo deducido del nombre | `inv.almacen.id_origen` · `codigo` · `nombre` · `tipo` (nuevo) | activo si `anulado = 'N'` y `estado = 1` |
| `productos.idproductos` · `codigo` · `descripcion` | recortar | `inv.producto.id_origen` · `codigo` · `nombre` | código único (máx. 50), nombre (máx. 200) |
| `productos.idcategoria` · `idlaboratorio` · `idumedida` | claves de catálogo | `inv.producto.id_categoria` · `id_laboratorio` · `id_unidad_medida` | categoría y unidad obligatorias |
| `ocomprac.idproveedor` (orden más reciente) | proveedor habitual | `inv.producto.id_proveedor` | opcional |
| `productos.presentacion` · `rsanitario` | vacío → nulo | `inv.producto.presentacion` · `registro_sanitario` | `presentacion` está vacía en los 152 productos |
| `productos.principio_activo` | vacío → nulo | `inv.producto.principio_activo` (nuevo) | Confirmado (10/10/2026) |
| `productos.stock_minimo` | decimal | `inv.producto.stock_minimo` | ≥ 0; solo al insertar (DD17) |
| — | sin máximo en la fuente | `inv.producto.stock_maximo` = nulo | nunca «Sobreinventario» |
| `productos.anulado` | `N` → activo | `inv.producto.activo` | |
| `lotes.idlote` · `idproducto` · `loterefe` | recortar | `inv.lote.id_origen` · `id_producto` · `numero_lote` | único por producto (máx. 50) |
| `lotes.fechavencimiento` | fecha | `inv.lote.fecha_vencimiento` | `fecha_fabricacion` = nulo (no existe) |
| `movicomp.costo` / `kardexvsaldo.precio` / `productos.pcompra` | primera fuente disponible (sección 4) | `inv.lote.costo_unitario` | ≥ 0 |
| `movicab.idpersona` del primer ingreso MCO externo | proveedor del lote | `inv.lote.id_proveedor` | opcional |
| `lotes.anulado` | `N` → Activo, `S` → Anulado | `inv.lote.estado` | |
| `karprxla.idlote` · `idalmacen` · `stock` | clave `lote-almacén` | `inv.stock.id_lote` · `id_almacen` · `cantidad` | cantidad ≥ 0; un registro por lote y almacén |
| `movidxl` + `movicab` + `transaccion` | suma por día, lote, almacén y transacción; signo S → INGRESO, R → SALIDA | `inv.movimiento` (`fecha_hora`, `tipo`, `cantidad`, `documento_referencia` = código de transacción) | cantidad > 0; sin persona ni número de documento |

## 4. Fuente de verdad y decisiones propuestas

| Tema | Alternativas encontradas | Propuesta | Justificación | Confirmación del autor |
|---|---|---|---|---|
| Compañía | `004` Pharma Elite y `005` Integral Medical Support comparten la base | Migrar solo `004` (parámetro `Latgroup:Compania`) | El proyecto es de Pharma Elite | Confirmado (10/10/2026) |
| Stock | (a) `karprxla` por producto, lote y almacén; (b) `karprod` por producto y almacén; (c) `karprxl` por producto y lote; (d) kardex desde `movidxl` | (a) `karprxla` | Coincide con el kardex recalculado en 1 510 de 1 511 combinaciones (diferencia de 1 unidad); `karprod` difiere en 4 pares y `karprxl` en 22 lotes | Confirmado (10/10/2026) |
| Lotes | (a) tabla `lotes` | (a) `lotes`, solo los que tienen stock en la 004 (208) | Hay número y vencimiento; no hay fecha de fabricación | Confirmado (10/10/2026) |
| Almacenes | Tabla `almacen` con 61 almacenes de la 004 en 5 tipos | Migrar los 61 con un nuevo atributo `tipo` (APROBADOS, CUARENTENA, CONTRAMUESTRA, DEVOLUCIONES, BAJAS, OTRO) | El nombre ya indica el tipo; permite filtrar | Confirmado (10/10/2026) |
| Disponibilidad por tipo de almacén | Contar todo el stock o solo el de almacenes aprobados | El stock disponible excluye cuarentena, contramuestra, devoluciones y bajas (57 906 unidades, 15,6 %) | Producto en cuarentena o de baja no puede despacharse; amplía DD26 | Confirmado (10/10/2026) |
| Mínimo y máximo | `productos.stock_minimo` (11 productos con mínimo > 0); no hay máximo | Mínimo copiado al insertar; máximo sin definir | DD17; no se inventan umbrales | Confirmado (10/10/2026) |
| Categoría | 25 productos con categoría válida; 127 con `idcategoria = 0` | Tres categorías derivadas del tipo de ítem; el Jefe de Almacén reclasifica después (HU17) | La categoría es obligatoria en el SBI | Confirmado (10/10/2026) |
| Laboratorio y unidad | Tablas propias | Tablas propias; laboratorio opcional (124 productos no lo tienen) | | Confirmado (10/10/2026) |
| Costo unitario | (1) costo de compra del lote en `movicomp`; (2) costo promedio mensual en `kardexvsaldo`; (3) `productos.pcompra` | En ese orden; si no hay ninguno, 0 con advertencia. 139 lotes con costo de compra, 3 con costo promedio, 66 sin costo (54 son suministros no valorizados) | El costo de compra del lote es el más preciso | Confirmado (10/10/2026) |
| Proveedor del lote y del producto | Órdenes de compra (2 proveedores, 3 productos) y compras MCO externas (1 proveedor); los demás ingresos son internos de Pharma Elite | Migrar los 3 proveedores; el resto de productos y lotes queda sin proveedor | latgroup no registra el proveedor en los ingresos | Confirmado (10/10/2026) |
| Movimientos (para el Sprint 3) | `movidxl` + `movicab` desde 01/04/2026 (no hay datos anteriores) | Migrar todos, agregados por día, lote, almacén y transacción (28 378 filas), sin datos del cliente | La rotación del Sprint 3 los necesita; `documento_referencia` distingue ventas (MSV) de traslados (NIN/NS) | Confirmado (10/10/2026) |

## 5. Calidad de los datos

Universo: 152 productos, 208 lotes y 1 500 registros de stock de la compañía 004.

| Verificación | Resultado | Tratamiento en la migración |
|---|---|---|
| Productos con código vacío o duplicado | 0 vacíos · 0 duplicados (en los 629) | — |
| Productos sin categoría | 127 de 152 (`idcategoria = 0`) | Categoría derivada del tipo de ítem (confirmado) |
| Productos sin laboratorio | 124 de 152 | Se migran sin laboratorio |
| Productos anulados | 1 | Se migra inactivo |
| Productos sin stock disponible | 95 de 151 activos | Aparecen con stock 0 (HU01 CA3) |
| Stock negativo | 2 registros en BOTICA ATE APROBADOS (−3 unidades en total) | Se rechazan con motivo («Valor negativo en cantidad») |
| Stock en almacén inexistente (`idalmacen = 0`) | 11 registros, todos con 0 unidades | Se omiten en la consulta |
| Lotes con vencimiento anterior a la fabricación | No aplica: no hay fecha de fabricación | — |
| Lotes sin fecha de vencimiento | 2 de 208 | Vigentes, con observación de calidad |
| Lotes con vencimiento 01/01/2050 | 5 (suministros) | Valor de relleno: se registra «sin vencimiento» con advertencia (confirmado) |
| Lotes ya vencidos | 8 (2 con stock) | Se migran; no cuentan como disponibles (DD26) |
| Lotes por vencer en 90 días | 7 | — |
| Lote repetido tras recortar espacios | 1 par del mismo producto («25H02C» y «25H02C »), ambos con stock 0 | Se conserva el de menor id; el otro se rechaza con motivo |
| RUC con longitud o dígito verificador inválido | 0 de los 3 proveedores migrados (de los 951 marcados como proveedor en `personas`, 1 tiene longitud inválida) | Validación completa en la carga |
| Texto con problemas de codificación (Ã, Â, �) | 0 en productos, lotes, catálogos y almacenes | — |
| Espacios sobrantes | 11 nombres de producto, 11 laboratorios, 1 categoría, 1 almacén, 2 números de lote | Se recortan y se unen espacios dobles |
| Mayúsculas inconsistentes | Productos y laboratorios en mayúsculas; categorías con mayúscula inicial | Se conservan tal cual |
| Costo no disponible | 66 de 208 lotes (54 suministros no valorizados, 7 empaques, 5 productos) | Costo 0 con advertencia |

## 6. Datos excluidos por confidencialidad

- **Clientes, médicos, pacientes, empleados y vendedores:** ninguna de las 126 tablas sensibles se
  migra. De `personas` solo se leen `numdocumento` y `razonsocial` de proveedores que son personas
  jurídicas (RUC que empieza con 20), nunca teléfonos, correos, contactos ni direcciones.
- **Usuarios y contraseñas de latgroup:** `usuarios` y sus tablas relacionadas no se leen.
- **Precios de venta:** `productos.pventa`, `productos.precio_minimo` y las listas de precios no se
  extraen. El costo unitario sí se migra porque lo exige el valor del inventario.
- **Movimientos:** se agregan por día, lote, almacén y tipo de transacción; no se extrae
  `movicab.idpersona`, `observacion` ni los números de documento.
- **Garantía:** las consultas están en `src/SBI.Migracion/Consultas/*.sql` y dos pruebas
  automatizadas (`HU21_CA5_ConsultaSoloLee` y `HU21_CA5_ConsultaNoContieneColumnasExcluidas`)
  verifican que sean solo `SELECT` y que no contengan columnas excluidas.

## 7. Consultas de extracción

Parámetros: `@compania = '004'`, `@tipos = '1,3,6'`, `@desde` = 12 meses antes de la fecha de la carga.
Probadas con `LIMIT 5` y `COUNT(*)` el 10/10/2026 (`docs/latgroup/prueba_consultas.md`).

| Archivo | Entidad | Filas con LIMIT 5 | Filas totales |
|---|---|---:|---:|
| `01_categoria.sql` | Categoría (29 + 3 derivadas) | 5 | 32 |
| `02_laboratorio.sql` | Laboratorio | 5 | 13 |
| `03_unidad_medida.sql` | Unidad de medida | 5 | 7 |
| `04_proveedor.sql` | Proveedor | 3 | 3 |
| `05_almacen.sql` | Almacén | 5 | 61 |
| `06_producto.sql` | Producto | 5 | 152 |
| `07_lote.sql` | Lote | 5 | 208 |
| `08_stock.sql` | Stock por lote y almacén | 5 | 1 500 |
| `09_movimiento.sql` | Movimiento diario agregado | 5 | 28 378 |

## 8. Riesgos

| Riesgo | Efecto | Mitigación |
|---|---|---|
| La copia local de `latgroup` queda desactualizada | El SBI muestra datos viejos | Restaurar una copia nueva antes de sincronizar; «Datos actualizados al …» en cada pantalla |
| `karprod` y `karprxl` difieren de `karprxla` | Cifras distintas según la pantalla de latgroup | Se usa solo `karprxla`; la conciliación compara contra ella |
| Casi no hay proveedores registrados | El filtro por proveedor (HU11) mostrará pocos resultados | Usar el filtro por laboratorio; el Jefe de Almacén puede completar proveedores (HU19) |
| 127 productos sin categoría | Indicadores por categoría poco útiles | Categorías derivadas y reclasificación en el SBI (HU17, que marca `modificado_en_sbi`) |
| Stock en cuarentena y bajas contado como disponible | Disponibilidad sobrestimada en 57 906 unidades | Atributo `tipo` del almacén y `cuenta_disponible` (confirmado, DD31) |
| Una extracción incompleta | Vaciar el inventario | DD24: se anula si llegan menos del 80 % de los productos |
| La base contiene dos compañías | Mezclar inventarios | Filtro `@compania` en todas las consultas |

## 9. Preguntas para el autor

1. ¿Se migra solo la compañía `004` PHARMA ELITE S.A.C.?
2. ¿Se incluyen los 69 suministros y los 7 empaques, además de los 76 productos? (Los servicios no se migran.)
3. ¿El stock de los almacenes de cuarentena, contramuestra, devoluciones y bajas debe excluirse del
   stock disponible? Requiere agregar el atributo `tipo` a `inv.almacen`.
4. ¿Aceptas las categorías derivadas «Sin clasificar», «Suministros» y «Material de empaque» para
   los 127 productos sin categoría?
5. ¿Se agrega el campo `principio_activo` al producto (49 productos lo tienen en latgroup)?
6. ¿Los lotes con vencimiento 01/01/2050 se tratan como «sin vencimiento»?
7. ¿Se migran ya los movimientos desde el 01/04/2026, agregados por día y sin datos del cliente?
8. ¿Estás de acuerdo con el orden del costo unitario (compra del lote → costo promedio mensual →
   precio de compra del producto → 0)?

## 10. Respuestas del autor

Punto de control de la Fase 1, 10/10/2026. El autor aceptó todas las propuestas:

1. Se migra solo la compañía `004` PHARMA ELITE S.A.C. (DD29).
2. Se incluyen los tres tipos de ítem: 76 productos, 69 suministros y 7 empaques (DD29).
3. El stock de cuarentena, contramuestra, devoluciones y bajas se migra, pero **no cuenta como
   disponible**; se agrega `tipo` y `cuenta_disponible` a `inv.almacen` (DD31).
4. Los productos sin categoría reciben «Sin clasificar», «Suministros» o «Material de empaque»
   según su tipo de ítem (DD32).
5. Se agrega `principio_activo` a `inv.producto` (DD34).
6. El vencimiento 01/01/2050 se registra como «sin vencimiento», con advertencia (DD35).
7. Se migran los movimientos desde el 01/04/2026, agregados por día, lote, almacén y transacción,
   sin datos del cliente (DD35).
8. Costo unitario: compra del lote → costo promedio mensual → precio de compra del producto → 0 (DD33).

Resultado de la migración real (10/10/2026): se cargaron 152 productos, 207 lotes, 1 494 registros
de stock y 28 362 movimientos, con 23 filas rechazadas (0,08 %) por los casos previstos en la
sección 5. La conciliación (`docs/latgroup/conciliacion_20261010.md`) cuadra.

