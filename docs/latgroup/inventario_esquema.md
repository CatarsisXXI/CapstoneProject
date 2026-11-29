# Inventario del esquema `latgroup`

> Generado por `dotnet run --project src/SBI.Migracion -- analizar`. Contiene solo estructura
> (INFORMATION_SCHEMA) y cantidades de filas; ningún dato de negocio ni personal.

- Fecha del análisis: 10/10/2026 18:25
- Versión de MySQL: 8.0.46
- Base: `latgroup` · juego de caracteres `utf8mb4` · collation `utf8mb4_0900_ai_ci`
- Cuenta usada: `sbi_lectura@localhost`
- Privilegios (`SHOW GRANTS FOR CURRENT_USER()`):
  - `GRANT USAGE ON *.* TO `sbi_lectura`@`localhost``
  - `GRANT SELECT, SHOW VIEW ON `latgroup`.* TO `sbi_lectura`@`localhost``
- Tablas: 264 · vistas: 0 · procedimientos y funciones: 0 · disparadores: 0

## 1. Resumen por clasificación

| Clasificación | Tablas | Filas (estimadas) |
|---|---:|---:|
| Almacén | 6 | 319 |
| Catálogo | 5 | 431 |
| Compañía | 1 | 2 |
| Lote | 2 | 1,806 |
| Movimiento | 5 | 243,377 |
| Otra | 22 | 4,218 |
| Producto | 3 | 888 |
| Proveedor | 3 | 44 |
| Sensible | 126 | 2,287,517 |
| Stock | 8 | 3,230 |
| Ventas y finanzas | 83 | 527,879 |

## 2. Tablas candidatas para el inventario

Cantidad exacta con `COUNT(*)`.

| Tabla | Clasificación | Filas exactas | Columnas | Clave primaria |
|---|---|---:|---:|---|
| `almacen` | Almacén | 71 | 16 | idalmacen |
| `almacendire` | Almacén | 63 | 20 | idalmacen, idalmacendire |
| `almacenxcompania` | Almacén | 71 | 12 | idcompania, idalmacen |
| `almacenxserie` | Almacén | 100 | 14 | idtransaccion, idcompania, serie, idalmacen |
| `docdespalmacen` | Almacén | 0 | 11 | idcompania, idtransaccion, idnumero |
| `sucursal` | Almacén | 14 | 22 | idcompania, idsucursal |
| `categoria` | Catálogo | 29 | 13 | idcategoria |
| `laboratorio` | Catálogo | 363 | 13 | idlaboratorio |
| `tipoitem` | Catálogo | 7 | 12 | idtipoitem |
| `transaccion` | Catálogo | 25 | 18 | idtransaccion |
| `umedida` | Catálogo | 7 | 14 | idumedida |
| `compania` | Compañía | 2 | 17 | idcompania |
| `loteactivoventa` | Lote | 1,596 | 10 | idproducto, idalmacen, idlote |
| `lotes` | Lote | 210 | 14 | idlote |
| `movicab` | Movimiento | 45,472 | 23 | idcompania, idtransaccion, idnumero |
| `movicomp` | Movimiento | 290 | 21 | idcompania1, idtransaccion1, idnumero1, idcompania2, idtransaccion2, idnumero2, nitem, idtipoitem, iditem |
| `movidet` | Movimiento | 98,006 | 10 | idcompania, idtransaccion, idnumero, idproducto, nitemproducto |
| `movidxl` | Movimiento | 98,823 | 10 | idcompania, idtransaccion, idnumero, nitemproducto, idproducto, idlote |
| `transfalmacenes` | Movimiento | 1,351 | 13 | idcompania01, idtransaccion01, idnumero01, idcompania02, idtransaccion02, idnumero02 |
| `noproductorepgl` | Producto | 16 | 15 | idcompania, idtipo, idproducto, mes, anho |
| `productos` | Producto | 629 | 39 | idproductos |
| `prodxcompania` | Producto | 243 | 14 | idprodxcompania |
| `compraconversion` | Proveedor | 0 | 24 | idcompania, idtransaccion, idnumero, idtipomov, idnummov, nitem, idtipoitem, idproducto |
| `ocomprac` | Proveedor | 22 | 23 | idcompania, idnumero, idtransaccion |
| `ocomprad` | Proveedor | 22 | 20 | idordend |
| `kardexvsaldo` | Stock | 303 | 20 | idkardexvsaldo |
| `kardexvsaldo2` | Stock | 324 | 20 | idkardexvsaldo |
| `karprod` | Stock | 719 | 4 | idcompania, idalmacen, idproducto |
| `karprxl` | Stock | 289 | 4 | idcompania, idproducto, idlote |
| `karprxla` | Stock | 1,595 | 5 | idcompania, idalmacen, idproducto, idlote |
| `rotacionstockinicial` | Stock | 0 | 19 | id_stockinicial |
| `saldo_stock_rin` | Stock | 0 | 19 | idcompania, mes, anho, idtipoproducto, idproducto, idalmacen, idlote |
| `stock_mensual` | Stock | 0 | 16 | mes, anho, idcompania, idalmacen, idtipo, idproducto, cierre |

## 3. Estructura de las tablas candidatas

### `almacen` · Almacén

Motor InnoDB · filas exactas 71 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idalmacen` | int | No | PRI |  |  |  |
| 2 | `descripcion` | varchar(250) | No |  |  |  |  |
| 3 | `anulado` | varchar(1) | No |  |  |  |  |
| 4 | `usuario_crea` | varchar(15) | No |  |  |  |  |
| 5 | `fecha_crea` | date | No |  |  |  |  |
| 6 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 7 | `usuario_modifica` | varchar(15) | Sí |  |  |  |  |
| 8 | `fecha_modifica` | date | Sí |  |  |  |  |
| 9 | `hora_modifica` | varchar(8) | Sí |  |  |  |  |
| 10 | `usuario_elimina` | varchar(15) | Sí |  |  |  |  |
| 11 | `fecha_elimina` | date | Sí |  |  |  |  |
| 12 | `hora_elimina` | varchar(8) | Sí |  |  |  |  |
| 13 | `mostrarreporte` | int | No |  |  |  |  |
| 14 | `estado` | int | No |  |  |  |  |
| 15 | `principal` | int | No |  |  |  |  |
| 16 | `abreviatura` | varchar(5) | Sí |  |  |  |  |

### `almacendire` · Almacén

Motor InnoDB · filas exactas 63 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idalmacen` | int | No | PRI |  |  |  |
| 2 | `idalmacendire` | int | No | PRI |  |  |  |
| 3 | `direccion` | varchar(3000) | No |  |  |  |  |
| 4 | `idpais` | int | No |  |  |  |  |
| 5 | `iddepartamento` | int | No |  |  |  |  |
| 6 | `idprovincia` | int | No |  |  |  |  |
| 7 | `iddistrito` | int | No |  |  |  |  |
| 8 | `referencia` | varchar(3000) | No |  |  |  |  |
| 9 | `telefonos` | varchar(50) | No |  |  |  |  |
| 10 | `dprincipal` | int | No |  |  |  |  |
| 11 | `anulado` | varchar(1) | No |  |  |  |  |
| 12 | `usuario_crea` | varchar(15) | No |  |  |  |  |
| 13 | `fecha_crea` | date | No |  |  |  |  |
| 14 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 15 | `usuario_modifica` | varchar(15) | Sí |  |  |  |  |
| 16 | `fecha_modifica` | date | Sí |  |  |  |  |
| 17 | `hora_modifica` | varchar(8) | Sí |  |  |  |  |
| 18 | `usuario_elimina` | varchar(15) | Sí |  |  |  |  |
| 19 | `fecha_elimina` | date | Sí |  |  |  |  |
| 20 | `hora_elimina` | varchar(8) | Sí |  |  |  |  |

### `almacenxcompania` · Almacén

Motor InnoDB · filas exactas 71 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idcompania` | varchar(3) | No | PRI |  |  |  |
| 2 | `idalmacen` | int | No | PRI |  |  |  |
| 3 | `anulado` | varchar(1) | No |  |  |  |  |
| 4 | `usuario_crea` | int | No |  |  |  |  |
| 5 | `fecha_crea` | date | No |  |  |  |  |
| 6 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 7 | `usuario_modifica` | int | Sí |  |  |  |  |
| 8 | `fecha_modifica` | date | Sí |  |  |  |  |
| 9 | `hora_modifica` | varchar(8) | Sí |  |  |  |  |
| 10 | `usuario_anula` | int | Sí |  |  |  |  |
| 11 | `fecha_anula` | date | Sí |  |  |  |  |
| 12 | `hora_anula` | varchar(8) | Sí |  |  |  |  |

### `almacenxserie` · Almacén

Motor InnoDB · filas exactas 100 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idcompania` | varchar(3) | No | PRI |  |  |  |
| 2 | `idtransaccion` | int | No | PRI |  |  |  |
| 3 | `serie` | varchar(5) | No | PRI |  |  |  |
| 4 | `idalmacen` | int | No | PRI |  |  |  |
| 5 | `anulado` | varchar(1) | No |  |  |  |  |
| 6 | `usuario_crea` | varchar(15) | No |  |  |  |  |
| 7 | `fecha_crea` | date | No |  |  |  |  |
| 8 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 9 | `usuario_modifica` | varchar(15) | Sí |  |  |  |  |
| 10 | `fecha_modifica` | date | Sí |  |  |  |  |
| 11 | `hora_modifica` | varchar(8) | Sí |  |  |  |  |
| 12 | `usuario_elimina` | varchar(15) | Sí |  |  |  |  |
| 13 | `fecha_elimina` | date | Sí |  |  |  |  |
| 14 | `hora_elimina` | varchar(8) | Sí |  |  |  |  |

### `docdespalmacen` · Almacén

Motor InnoDB · filas exactas 0 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idcompania` | varchar(3) | No | PRI |  |  |  |
| 2 | `idtransaccion` | int | No | PRI |  |  |  |
| 3 | `idnumero` | int | No | PRI |  |  |  |
| 4 | `idusuario` | int | No |  |  |  |  |
| 5 | `anulado` | varchar(1) | No |  |  |  |  |
| 6 | `usuario_crea` | int | No |  |  |  |  |
| 7 | `fecha_crea` | date | No |  |  |  |  |
| 8 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 9 | `usuario_anula` | int | Sí |  |  |  |  |
| 10 | `fecha_anula` | date | Sí |  |  |  |  |
| 11 | `hora_anula` | varchar(8) | Sí |  |  |  |  |

### `sucursal` · Almacén

Motor InnoDB · filas exactas 14 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idcompania` | varchar(3) | No | PRI |  |  |  |
| 2 | `idsucursal` | int | No | PRI |  |  |  |
| 3 | `descripcion` | varchar(500) | No |  |  |  |  |
| 4 | `telefonos` | varchar(100) | No |  |  |  |  |
| 5 | `correo` | varchar(100) | No |  |  |  |  |
| 6 | `direccion` | varchar(500) | No |  |  |  |  |
| 7 | `idpais` | int | No |  |  |  |  |
| 8 | `iddepartamento` | int | No |  |  |  |  |
| 9 | `idprovincia` | int | No |  |  |  |  |
| 10 | `iddistrito` | int | No |  |  |  |  |
| 11 | `referencia` | varchar(500) | No |  |  |  |  |
| 12 | `codsunat` | varchar(5) | No |  |  |  |  |
| 13 | `anulado` | varchar(1) | No | MUL |  |  |  |
| 14 | `usuario_crea` | varchar(15) | No |  |  |  |  |
| 15 | `fecha_crea` | date | No |  |  |  |  |
| 16 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 17 | `usuario_modifica` | varchar(15) | Sí |  |  |  |  |
| 18 | `fecha_modifica` | date | Sí |  |  |  |  |
| 19 | `hora_modifica` | varchar(8) | Sí |  |  |  |  |
| 20 | `usuario_elimina` | varchar(15) | Sí |  |  |  |  |
| 21 | `fecha_elimina` | date | Sí |  |  |  |  |
| 22 | `hora_elimina` | varchar(8) | Sí |  |  |  |  |

Índices: `Segundo` (anulado)

### `categoria` · Catálogo

Motor InnoDB · filas exactas 29 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idcategoria` | int | No | PRI |  |  |  |
| 2 | `nombre` | varchar(2000) | No |  |  |  |  |
| 3 | `descripcion` | varchar(2000) | No |  |  |  |  |
| 4 | `anulado` | varchar(1) | No |  |  |  |  |
| 5 | `usuario_crea` | varchar(15) | No |  |  |  |  |
| 6 | `fecha_crea` | date | No |  |  |  |  |
| 7 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 8 | `usuario_modifica` | varchar(15) | Sí |  |  |  |  |
| 9 | `fecha_modifica` | date | Sí |  |  |  |  |
| 10 | `hora_modifica` | varchar(8) | Sí |  |  |  |  |
| 11 | `usuario_elimina` | varchar(15) | Sí |  |  |  |  |
| 12 | `fecha_elimina` | date | Sí |  |  |  |  |
| 13 | `hora_elimina` | varchar(8) | Sí |  |  |  |  |

### `laboratorio` · Catálogo

Motor InnoDB · filas exactas 363 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idlaboratorio` | int | No | PRI |  |  |  |
| 2 | `nombre` | varchar(2000) | No |  |  |  |  |
| 3 | `descripcion` | varchar(2000) | No |  |  |  |  |
| 4 | `anulado` | varchar(1) | No |  |  |  |  |
| 5 | `usuario_crea` | varchar(15) | No |  |  |  |  |
| 6 | `fecha_crea` | date | No |  |  |  |  |
| 7 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 8 | `usuario_modifica` | varchar(15) | Sí |  |  |  |  |
| 9 | `fecha_modifica` | date | Sí |  |  |  |  |
| 10 | `hora_modifica` | varchar(8) | Sí |  |  |  |  |
| 11 | `usuario_elimina` | varchar(15) | Sí |  |  |  |  |
| 12 | `fecha_elimina` | date | Sí |  |  |  |  |
| 13 | `hora_elimina` | varchar(8) | Sí |  |  |  |  |

### `tipoitem` · Catálogo

Motor InnoDB · filas exactas 7 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idtipoitem` | int | No | PRI |  |  |  |
| 2 | `descripcion` | varchar(100) | No |  |  |  |  |
| 3 | `anulado` | varchar(1) | No |  |  |  |  |
| 4 | `usuario_crea` | varchar(15) | No |  |  |  |  |
| 5 | `fecha_crea` | date | No |  |  |  |  |
| 6 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 7 | `usuario_modifica` | varchar(15) | Sí |  |  |  |  |
| 8 | `fecha_modifica` | date | Sí |  |  |  |  |
| 9 | `hora_modifica` | varchar(8) | Sí |  |  |  |  |
| 10 | `usuario_elimina` | varchar(15) | Sí |  |  |  |  |
| 11 | `fecha_elimina` | date | Sí |  |  |  |  |
| 12 | `hora_elimina` | varchar(8) | Sí |  |  |  |  |

### `transaccion` · Catálogo

Motor InnoDB · filas exactas 25 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idtransaccion` | int | No | PRI |  |  |  |
| 2 | `codigo` | varchar(3) | No |  |  |  |  |
| 3 | `descripcion` | varchar(200) | No |  |  |  |  |
| 4 | `tipo` | int | No |  |  |  | 1 - Venta; 2 - Almacen; 3 - Compra; 4 - Pedidos |
| 5 | `signo` | varchar(1) | No |  |  |  |  |
| 6 | `codsunat` | int | No |  |  |  |  |
| 7 | `anulado` | varchar(1) | No | MUL |  |  |  |
| 8 | `usuario_crea` | varchar(15) | No |  |  |  |  |
| 9 | `fecha_crea` | date | No |  |  |  |  |
| 10 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 11 | `usuario_modifica` | varchar(15) | Sí |  |  |  |  |
| 12 | `fecha_modifica` | date | Sí |  |  |  |  |
| 13 | `hora_modifica` | varchar(8) | Sí |  |  |  |  |
| 14 | `usuario_elimina` | varchar(15) | Sí |  |  |  |  |
| 15 | `fecha_elimina` | date | Sí |  |  |  |  |
| 16 | `hora_elimina` | varchar(8) | Sí |  |  |  |  |
| 17 | `nimpresion` | varchar(100) | Sí |  |  |  |  |
| 18 | `impresion_lote` | varchar(1) | Sí |  |  |  |  |

Índices: `Segundo` (anulado)

### `umedida` · Catálogo

Motor InnoDB · filas exactas 7 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idumedida` | int | No | PRI |  |  |  |
| 2 | `descripcion` | varchar(100) | No |  |  |  |  |
| 3 | `abreviatura` | varchar(10) | No |  |  |  |  |
| 4 | `codsunat` | varchar(5) | No |  |  |  |  |
| 5 | `anulado` | varchar(1) | No |  |  |  |  |
| 6 | `usuario_crea` | varchar(15) | No |  |  |  |  |
| 7 | `fecha_crea` | date | No |  |  |  |  |
| 8 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 9 | `usuario_modifica` | varchar(15) | Sí |  |  |  |  |
| 10 | `fecha_modifica` | date | Sí |  |  |  |  |
| 11 | `hora_modifca` | varchar(8) | Sí |  |  |  |  |
| 12 | `usuario_elimina` | varchar(15) | Sí |  |  |  |  |
| 13 | `fecha_elimina` | date | Sí |  |  |  |  |
| 14 | `hora_elimina` | varchar(8) | Sí |  |  |  |  |

### `compania` · Compañía

Motor InnoDB · filas exactas 2 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idcompania` | varchar(3) | No | PRI |  |  |  |
| 2 | `ruc` | varchar(20) | No | MUL |  |  |  |
| 3 | `razonsocial` | varchar(500) | No |  |  |  |  |
| 4 | `telefonos` | varchar(50) | No |  |  |  |  |
| 5 | `correo` | varchar(100) | No |  |  |  |  |
| 6 | `web` | varchar(100) | No |  |  |  |  |
| 7 | `anulado` | varchar(1) | No | MUL |  |  |  |
| 8 | `usuario_crea` | varchar(15) | No |  |  |  |  |
| 9 | `fecha_crea` | date | No |  |  |  |  |
| 10 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 11 | `usuario_modifica` | varchar(15) | Sí |  |  |  |  |
| 12 | `fecha_modifica` | date | Sí |  |  |  |  |
| 13 | `hora_modifica` | varchar(8) | Sí |  |  |  |  |
| 14 | `usuario_elimina` | varchar(15) | Sí |  |  |  |  |
| 15 | `fecha_elimina` | date | Sí |  |  |  |  |
| 16 | `hora_elimina` | varchar(8) | Sí |  |  |  |  |
| 17 | `ctadetraccion` | varchar(15) | Sí |  |  |  |  |

Índices: `idcompania_UNIQUE` (único) (idcompania); `Segundo` (ruc); `Tercero` (anulado)

### `loteactivoventa` · Lote

Motor InnoDB · filas exactas 1,596 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idproducto` | int | No | PRI |  |  |  |
| 2 | `idalmacen` | int | No | PRI |  |  |  |
| 3 | `idlote` | int | No | PRI |  |  |  |
| 4 | `activoventa` | int | No |  |  |  |  |
| 5 | `usuario_crea` | varchar(15) | No |  |  |  |  |
| 6 | `fecha_crea` | date | No |  |  |  |  |
| 7 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 8 | `usuario_modifica` | varchar(15) | Sí |  |  |  |  |
| 9 | `fecha_modifica` | date | Sí |  |  |  |  |
| 10 | `hora_modifica` | varchar(8) | Sí |  |  |  |  |

### `lotes` · Lote

Motor InnoDB · filas exactas 210 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idlote` | int | No | PRI |  |  |  |
| 2 | `idproducto` | int | No |  |  |  |  |
| 3 | `loterefe` | varchar(50) | No |  |  |  |  |
| 4 | `fechavencimiento` | date | Sí |  |  |  |  |
| 5 | `anulado` | varchar(1) | No |  |  |  |  |
| 6 | `usuario_crea` | varchar(15) | No |  |  |  |  |
| 7 | `fecha_crea` | date | No |  |  |  |  |
| 8 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 9 | `usuario_modifica` | varchar(15) | Sí |  |  |  |  |
| 10 | `fecha_modifica` | date | Sí |  |  |  |  |
| 11 | `hora_modifica` | varchar(8) | Sí |  |  |  |  |
| 12 | `usuario_elimina` | varchar(15) | Sí |  |  |  |  |
| 13 | `fecha_elimina` | date | Sí |  |  |  |  |
| 14 | `hora_elimina` | varchar(8) | Sí |  |  |  |  |

### `movicab` · Movimiento

Motor InnoDB · filas exactas 45,472 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idcompania` | varchar(3) | No | PRI |  |  |  |
| 2 | `idtransaccion` | int | No | PRI |  |  |  |
| 3 | `idnumero` | int | No | PRI |  |  |  |
| 4 | `fecha` | date | No | MUL |  |  |  |
| 5 | `idpersona` | int | No | MUL |  |  |  |
| 6 | `tipoenlace` | int | No | MUL |  |  |  |
| 7 | `numenlace` | int | No |  |  |  |  |
| 8 | `idalmacen` | int | No | MUL |  |  |  |
| 9 | `tipoalmacen` | varchar(1) | No |  |  |  |  |
| 10 | `observacion` | varchar(2000) | No |  |  |  |  |
| 11 | `anulado` | varchar(1) | No |  |  |  |  |
| 12 | `usuario_crea` | varchar(15) | No |  |  |  |  |
| 13 | `fecha_crea` | date | No |  |  |  |  |
| 14 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 15 | `usuario_modifica` | varchar(15) | Sí |  |  |  |  |
| 16 | `fecha_modifica` | date | Sí |  |  |  |  |
| 17 | `hora_modifica` | varchar(8) | Sí |  |  |  |  |
| 18 | `usuario_elimina` | varchar(15) | Sí |  |  |  |  |
| 19 | `fecha_elimina` | date | Sí |  |  |  |  |
| 20 | `hora_elimina` | varchar(8) | Sí |  |  |  |  |
| 21 | `tipo_refotro` | varchar(3) | Sí |  |  |  |  |
| 22 | `serie_refotro` | varchar(4) | Sí |  |  |  |  |
| 23 | `numero_refotro` | varchar(8) | Sí |  |  |  |  |

Índices: `Cuarto` (tipoenlace, numenlace); `Quinto` (idpersona); `Segundo` (idalmacen); `Tercero` (fecha)

### `movicomp` · Movimiento

Motor InnoDB · filas exactas 290 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idcompania1` | varchar(3) | No | PRI |  |  |  |
| 2 | `idtransaccion1` | int | No | PRI |  |  |  |
| 3 | `idnumero1` | int | No | PRI |  |  |  |
| 4 | `idcompania2` | varchar(3) | No | PRI |  |  |  |
| 5 | `idtransaccion2` | int | No | PRI |  |  |  |
| 6 | `idnumero2` | int | No | PRI |  |  |  |
| 7 | `nitem` | int | No | PRI |  |  |  |
| 8 | `idtipoitem` | int | No | PRI |  |  |  |
| 9 | `iditem` | int | No | PRI |  |  |  |
| 10 | `cantidad` | decimal(18,2) | No |  |  |  |  |
| 11 | `costo` | decimal(18,6) | No |  |  |  |  |
| 12 | `anulado` | varchar(1) | No |  |  |  |  |
| 13 | `usuario_crea` | int | No |  |  |  |  |
| 14 | `fecha_crea` | date | No |  |  |  |  |
| 15 | `hora_crea` | varchar(8) | Sí |  |  |  |  |
| 16 | `usuario_modifica` | int | Sí |  |  |  |  |
| 17 | `fecha_modifica` | date | Sí |  |  |  |  |
| 18 | `hora_modifica` | varchar(8) | Sí |  |  |  |  |
| 19 | `usuario_anula` | int | Sí |  |  |  |  |
| 20 | `fecha_anula` | date | Sí |  |  |  |  |
| 21 | `hora_anula` | varchar(8) | Sí |  |  |  |  |

### `movidet` · Movimiento

Motor InnoDB · filas exactas 98,006 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idcompania` | varchar(3) | No | PRI |  |  |  |
| 2 | `idtransaccion` | int | No | PRI |  |  |  |
| 3 | `idnumero` | int | No | PRI |  |  |  |
| 4 | `nitemproducto` | int | No | PRI |  |  |  |
| 5 | `idproducto` | int | No | PRI |  |  |  |
| 6 | `cantidad` | decimal(18,2) | No |  |  |  |  |
| 7 | `idumedida` | int | No |  |  |  |  |
| 8 | `idalmacen` | int | No |  |  |  |  |
| 9 | `tipoalmacen` | varchar(1) | No |  |  |  |  |
| 10 | `anulado` | varchar(1) | No |  |  |  |  |

### `movidxl` · Movimiento

Motor InnoDB · filas exactas 98,823 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idcompania` | varchar(3) | No | PRI |  |  |  |
| 2 | `idtransaccion` | int | No | PRI |  |  |  |
| 3 | `idnumero` | int | No | PRI |  |  |  |
| 4 | `nitemproducto` | int | No | PRI |  |  |  |
| 5 | `idproducto` | int | No | PRI |  |  |  |
| 6 | `idlote` | int | No | PRI |  |  |  |
| 7 | `cantidad` | decimal(18,2) | No |  |  |  |  |
| 8 | `idumedida` | int | No |  |  |  |  |
| 9 | `idalmacen` | int | No |  |  |  |  |
| 10 | `anulado` | varchar(1) | No |  |  |  |  |

### `transfalmacenes` · Movimiento

Motor InnoDB · filas exactas 1,351 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idcompania01` | varchar(3) | No | PRI |  |  |  |
| 2 | `idtransaccion01` | int | No | PRI |  |  |  |
| 3 | `idnumero01` | int | No | PRI |  |  |  |
| 4 | `idcompania02` | varchar(3) | No | PRI |  |  |  |
| 5 | `idtransaccion02` | int | No | PRI |  |  |  |
| 6 | `idnumero02` | int | No | PRI |  |  |  |
| 7 | `anulado` | varchar(1) | No |  |  |  |  |
| 8 | `usuario_crea` | int | No |  |  |  |  |
| 9 | `fecha_crea` | date | No |  |  |  |  |
| 10 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 11 | `usuario_anula` | int | Sí |  |  |  |  |
| 12 | `fecha_anula` | date | Sí |  |  |  |  |
| 13 | `hora_anula` | varchar(8) | Sí |  |  |  |  |

### `noproductorepgl` · Producto

Motor InnoDB · filas exactas 16 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idcompania` | varchar(3) | No | PRI |  |  |  |
| 2 | `mes` | int | No | PRI |  |  |  |
| 3 | `anho` | int | No | PRI |  |  |  |
| 4 | `idtipo` | int | No | PRI |  |  |  |
| 5 | `idproducto` | int | No | PRI |  |  |  |
| 6 | `anulado` | varchar(1) | No |  |  |  |  |
| 7 | `usuario_crea` | int | No |  |  |  |  |
| 8 | `fecha_crea` | date | No |  |  |  |  |
| 9 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 10 | `usuario_modifica` | int | Sí |  |  |  |  |
| 11 | `fecha_modifica` | date | Sí |  |  |  |  |
| 12 | `hora_modifica` | varchar(8) | Sí |  |  |  |  |
| 13 | `usuario_anula` | int | Sí |  |  |  |  |
| 14 | `fecha_anula` | date | Sí |  |  |  |  |
| 15 | `hora_anula` | varchar(8) | Sí |  |  |  |  |

### `productos` · Producto

Motor InnoDB · filas exactas 629 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idproductos` | int | No | PRI |  |  |  |
| 2 | `codigo` | varchar(50) | No |  |  |  |  |
| 3 | `descripcion` | varchar(500) | No |  |  |  |  |
| 4 | `tipo` | int | No | MUL |  |  |  |
| 5 | `principio_activo` | varchar(500) | No |  |  |  |  |
| 6 | `idlaboratorio` | int | No |  |  |  |  |
| 7 | `idcategoria` | int | No |  |  |  |  |
| 8 | `idumedida` | int | No |  |  |  |  |
| 9 | `pcompra` | decimal(16,4) | No |  |  |  |  |
| 10 | `pventa` | decimal(16,4) | No |  |  |  |  |
| 11 | `tipo_igv` | int | No |  |  |  |  |
| 12 | `plote` | int | No |  |  |  |  |
| 13 | `stock_minimo` | decimal(18,2) | No |  |  |  |  |
| 14 | `precio_minimo` | decimal(18,2) | No |  |  |  |  |
| 15 | `rsanitario` | varchar(50) | No |  |  |  |  |
| 16 | `receta` | int | No |  |  |  |  |
| 17 | `anulado` | varchar(1) | No | MUL |  |  |  |
| 18 | `usuario_crea` | varchar(15) | No |  |  |  |  |
| 19 | `fecha_crea` | date | No |  |  |  |  |
| 20 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 21 | `usuario_modifica` | varchar(15) | Sí |  |  |  |  |
| 22 | `fecha_modifica` | date | Sí |  |  |  |  |
| 23 | `hora_modifica` | varchar(8) | Sí |  |  |  |  |
| 24 | `usuario_elimina` | varchar(15) | Sí |  |  |  |  |
| 25 | `fecha_elimina` | date | Sí |  |  |  |  |
| 26 | `hora_elimina` | varchar(8) | Sí |  |  |  |  |
| 27 | `activaventa` | int | Sí | MUL |  |  |  |
| 28 | `activapedido` | int | Sí |  |  |  |  |
| 29 | `activamovil` | int | Sí |  |  |  |  |
| 30 | `dci` | varchar(150) | Sí |  |  |  |  |
| 31 | `indicaciones` | varchar(250) | Sí |  |  |  |  |
| 32 | `kvalorizado` | int | Sí |  |  |  |  |
| 33 | `reposicion` | decimal(18,2) | Sí |  |  |  |  |
| 34 | `iddetraccionbien` | int | Sí |  |  |  |  |
| 35 | `iddetraccionmpago` | int | Sí |  |  |  |  |
| 36 | `pdetraccion` | decimal(18,2) | Sí |  |  |  |  |
| 37 | `promocion` | int | No |  |  |  |  |
| 38 | `presentacion` | varchar(50) | No |  |  |  |  |
| 39 | `procedencia` | varchar(50) | No |  |  |  |  |

Índices: `Cuarto` (anulado, promocion); `Segundo` (tipo); `Tercero` (activaventa)

### `prodxcompania` · Producto

Motor InnoDB · filas exactas 243 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idprodxcompania` | int | No | PRI |  |  |  |
| 2 | `idcompania` | varchar(3) | No |  |  |  |  |
| 3 | `idtipo` | int | No |  |  |  |  |
| 4 | `idproducto` | int | No |  |  |  |  |
| 5 | `anulado` | varchar(1) | No |  |  |  |  |
| 6 | `usuario_crea` | int | No |  |  |  |  |
| 7 | `fecha_crea` | date | No |  |  |  |  |
| 8 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 9 | `usuario_modifica` | int | Sí |  |  |  |  |
| 10 | `fecha_modifica` | date | Sí |  |  |  |  |
| 11 | `hora_modifica` | varchar(8) | Sí |  |  |  |  |
| 12 | `usuario_anula` | int | Sí |  |  |  |  |
| 13 | `fecha_anula` | date | Sí |  |  |  |  |
| 14 | `hora_anula` | varchar(8) | Sí |  |  |  |  |

### `compraconversion` · Proveedor

Motor InnoDB · filas exactas 0 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idcompania` | varchar(3) | No | PRI |  |  |  |
| 2 | `idtransaccion` | int | No | PRI |  |  |  |
| 3 | `idnumero` | int | No | PRI |  |  |  |
| 4 | `idtipomov` | int | No | PRI |  |  |  |
| 5 | `idnummov` | int | No | PRI |  |  |  |
| 6 | `nitem` | int | No | PRI |  |  |  |
| 7 | `idtipoitem` | int | No | PRI |  |  |  |
| 8 | `idproducto` | int | No | PRI |  |  |  |
| 9 | `idumedida` | int | No |  |  |  |  |
| 10 | `cantidad` | decimal(18,6) | No |  |  |  |  |
| 11 | `idumconversion` | int | No |  |  |  |  |
| 12 | `operacion` | varchar(1) | No |  |  |  |  |
| 13 | `numconversion` | decimal(18,6) | No |  |  |  |  |
| 14 | `cantconversion` | decimal(18,6) | No |  |  |  |  |
| 15 | `anulado` | varchar(1) | No |  |  |  |  |
| 16 | `usuario_crea` | int | No |  |  |  |  |
| 17 | `fecha_crea` | date | No |  |  |  |  |
| 18 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 19 | `usuario_modifica` | int | Sí |  |  |  |  |
| 20 | `fecha_modifica` | date | Sí |  |  |  |  |
| 21 | `hora_modifica` | varchar(8) | Sí |  |  |  |  |
| 22 | `usuario_anula` | int | Sí |  |  |  |  |
| 23 | `fecha_anula` | date | Sí |  |  |  |  |
| 24 | `hora_anula` | varchar(8) | Sí |  |  |  |  |

### `ocomprac` · Proveedor

Motor InnoDB · filas exactas 22 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idcompania` | varchar(3) | No | PRI |  |  |  |
| 2 | `idtransaccion` | int | No | PRI |  |  |  |
| 3 | `idnumero` | int | No | PRI |  |  |  |
| 4 | `femision` | date | No |  |  |  |  |
| 5 | `idmoneda` | int | No |  |  |  |  |
| 6 | `idproveedor` | int | No |  |  |  |  |
| 7 | `atencion` | varchar(200) | No |  |  |  |  |
| 8 | `conigv` | varchar(1) | No |  |  |  |  |
| 9 | `pigv` | decimal(18,2) | No |  |  |  |  |
| 10 | `observacion` | varchar(2000) | No |  |  |  |  |
| 11 | `subtotal` | decimal(18,2) | No |  |  |  |  |
| 12 | `migv` | decimal(18,2) | No |  |  |  |  |
| 13 | `total` | decimal(18,2) | No |  |  |  |  |
| 14 | `anulado` | varchar(1) | No |  |  |  |  |
| 15 | `usuario_crea` | int | No |  |  |  |  |
| 16 | `fecha_crea` | date | No |  |  |  |  |
| 17 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 18 | `usuario_modifica` | int | Sí |  |  |  |  |
| 19 | `fecha_modifica` | date | Sí |  |  |  |  |
| 20 | `hora_modifica` | varchar(8) | Sí |  |  |  |  |
| 21 | `usuario_anula` | int | Sí |  |  |  |  |
| 22 | `fecha_anula` | date | Sí |  |  |  |  |
| 23 | `hora_anula` | varchar(8) | Sí |  |  |  |  |

### `ocomprad` · Proveedor

Motor InnoDB · filas exactas 22 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idordend` | int | No | PRI |  |  |  |
| 2 | `idcompania` | varchar(3) | No |  |  |  |  |
| 3 | `idtransaccion` | int | No |  |  |  |  |
| 4 | `idnumero` | int | No |  |  |  |  |
| 5 | `nitem` | int | No |  |  |  |  |
| 6 | `idtipoitem` | int | No |  |  |  |  |
| 7 | `iditem` | int | No |  |  |  |  |
| 8 | `cantidad` | decimal(18,2) | No |  |  |  |  |
| 9 | `precio` | decimal(18,4) | No |  |  |  |  |
| 10 | `importe` | decimal(18,2) | No |  |  |  |  |
| 11 | `anulado` | varchar(1) | No |  |  |  |  |
| 12 | `usuario_crea` | int | No |  |  |  |  |
| 13 | `fecha_crea` | date | No |  |  |  |  |
| 14 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 15 | `usuario_modifica` | int | Sí |  |  |  |  |
| 16 | `fecha_modifica` | date | Sí |  |  |  |  |
| 17 | `hora_modifica` | varchar(8) | Sí |  |  |  |  |
| 18 | `usuario_anula` | int | Sí |  |  |  |  |
| 19 | `fecha_anula` | date | Sí |  |  |  |  |
| 20 | `hora_anula` | varchar(8) | Sí |  |  |  |  |

### `kardexvsaldo` · Stock

Motor InnoDB · filas exactas 303 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idkardexvsaldo` | int | No | PRI |  |  |  |
| 2 | `idcompania` | varchar(3) | No |  |  |  |  |
| 3 | `mes` | int | No |  |  |  |  |
| 4 | `anho` | int | No |  |  |  |  |
| 5 | `idtipoproducto` | int | No |  |  |  |  |
| 6 | `idproducto` | int | No |  |  |  |  |
| 7 | `cantidad` | decimal(18,6) | No |  |  |  |  |
| 8 | `precio` | decimal(18,6) | No |  |  |  |  |
| 9 | `total` | decimal(18,6) | No |  |  |  |  |
| 10 | `cerrado` | varchar(1) | No |  |  |  |  |
| 11 | `anulado` | varchar(1) | No |  |  |  |  |
| 12 | `usuario_crea` | int | No |  |  |  |  |
| 13 | `fecha_crea` | date | No |  |  |  |  |
| 14 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 15 | `usuario_modifica` | int | Sí |  |  |  |  |
| 16 | `fecha_modifica` | date | Sí |  |  |  |  |
| 17 | `hora_modifica` | varchar(8) | Sí |  |  |  |  |
| 18 | `usuario_anula` | int | Sí |  |  |  |  |
| 19 | `fecha_anula` | date | Sí |  |  |  |  |
| 20 | `hora_anula` | varchar(8) | Sí |  |  |  |  |

### `kardexvsaldo2` · Stock

Motor InnoDB · filas exactas 324 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idkardexvsaldo` | int | No | PRI |  |  |  |
| 2 | `idcompania` | varchar(3) | No |  |  |  |  |
| 3 | `mes` | int | No |  |  |  |  |
| 4 | `anho` | int | No |  |  |  |  |
| 5 | `idtipoproducto` | int | No |  |  |  |  |
| 6 | `idproducto` | int | No |  |  |  |  |
| 7 | `cantidad` | decimal(18,6) | No |  |  |  |  |
| 8 | `precio` | decimal(18,6) | No |  |  |  |  |
| 9 | `total` | decimal(18,6) | No |  |  |  |  |
| 10 | `cerrado` | varchar(1) | No |  |  |  |  |
| 11 | `anulado` | varchar(1) | No |  |  |  |  |
| 12 | `usuario_crea` | int | No |  |  |  |  |
| 13 | `fecha_crea` | date | No |  |  |  |  |
| 14 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 15 | `usuario_modifica` | int | Sí |  |  |  |  |
| 16 | `fecha_modifica` | date | Sí |  |  |  |  |
| 17 | `hora_modifica` | varchar(8) | Sí |  |  |  |  |
| 18 | `usuario_anula` | int | Sí |  |  |  |  |
| 19 | `fecha_anula` | date | Sí |  |  |  |  |
| 20 | `hora_anula` | varchar(8) | Sí |  |  |  |  |

### `karprod` · Stock

Motor InnoDB · filas exactas 719 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idcompania` | varchar(3) | No | PRI |  |  |  |
| 2 | `idalmacen` | int | No | PRI |  |  |  |
| 3 | `idproducto` | int | No | PRI |  |  |  |
| 4 | `stock` | decimal(18,2) | No |  |  |  |  |

### `karprxl` · Stock

Motor InnoDB · filas exactas 289 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idcompania` | varchar(3) | No | PRI |  |  |  |
| 2 | `idproducto` | int | No | PRI |  |  |  |
| 3 | `idlote` | int | No | PRI |  |  |  |
| 4 | `stock` | decimal(18,2) | No |  |  |  |  |

### `karprxla` · Stock

Motor InnoDB · filas exactas 1,595 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idcompania` | varchar(3) | No | PRI |  |  |  |
| 2 | `idalmacen` | int | No | PRI |  |  |  |
| 3 | `idproducto` | int | No | PRI |  |  |  |
| 4 | `idlote` | int | No | PRI |  |  |  |
| 5 | `stock` | decimal(18,2) | No |  |  |  |  |

### `rotacionstockinicial` · Stock

Motor InnoDB · filas exactas 0 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `id_stockinicial` | int | No | PRI |  | auto_increment |  |
| 2 | `idvendedor` | int | No | MUL |  |  |  |
| 3 | `idproducto` | int | No | MUL |  |  |  |
| 4 | `mes` | int | No |  |  |  |  |
| 5 | `anho` | int | No | MUL |  |  |  |
| 6 | `stock` | int | No |  | 0 |  |  |
| 7 | `stock_original` | int | No |  | 0 |  |  |
| 8 | `stock_anterior` | int | Sí |  |  |  |  |
| 9 | `fecha` | date | Sí |  |  |  |  |
| 10 | `hora` | varchar(8) | No |  |  |  |  |
| 11 | `idusuario_crea` | int | No |  | 0 |  |  |
| 12 | `usuario_crea` | varchar(120) | No |  |  |  |  |
| 13 | `fecha_crea` | date | Sí |  |  |  |  |
| 14 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 15 | `idusuario_modifica` | int | No |  | 0 |  |  |
| 16 | `usuario_modifica` | varchar(120) | No |  |  |  |  |
| 17 | `fecha_modifica` | date | Sí |  |  |  |  |
| 18 | `hora_modifica` | varchar(8) | No |  |  |  |  |
| 19 | `anulado` | char(1) | No |  | N |  |  |

Índices: `ix_stockinicial_periodo` (anho, mes, idvendedor); `ix_stockinicial_producto` (idproducto); `uk_stockinicial` (único) (idvendedor, idproducto, mes, anho)

### `saldo_stock_rin` · Stock

Motor InnoDB · filas exactas 0 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `idcompania` | varchar(3) | No | PRI |  |  |  |
| 2 | `mes` | int | No | PRI |  |  |  |
| 3 | `anho` | int | No | PRI |  |  |  |
| 4 | `idtipoproducto` | int | No | PRI |  |  |  |
| 5 | `idproducto` | int | No | PRI |  |  |  |
| 6 | `idalmacen` | int | No | PRI |  |  |  |
| 7 | `idlote` | int | No | PRI |  |  |  |
| 8 | `ingresos` | decimal(18,2) | No |  |  |  |  |
| 9 | `salidas` | decimal(18,2) | No |  |  |  |  |
| 10 | `anulado` | varchar(1) | No |  |  |  |  |
| 11 | `usuario_crea` | int | No |  |  |  |  |
| 12 | `fecha_crea` | date | No |  |  |  |  |
| 13 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 14 | `usuario_modifica` | int | Sí |  |  |  |  |
| 15 | `fecha_modifica` | date | Sí |  |  |  |  |
| 16 | `hora_modifica` | varchar(8) | Sí |  |  |  |  |
| 17 | `usuario_anula` | int | Sí |  |  |  |  |
| 18 | `fecha_anula` | date | Sí |  |  |  |  |
| 19 | `hora_anula` | varchar(8) | Sí |  |  |  |  |

Índices: `Segundo` (idproducto, anho, mes, anulado)

### `stock_mensual` · Stock

Motor InnoDB · filas exactas 0 · collation utf8mb4_0900_ai_ci

| # | Columna | Tipo | Nulo | Clave | Por defecto | Extra | Comentario |
|---:|---|---|:-:|:-:|---|---|---|
| 1 | `mes` | int | No | PRI |  |  |  |
| 2 | `anho` | int | No | PRI |  |  |  |
| 3 | `idcompania` | varchar(3) | No | PRI |  |  |  |
| 4 | `idalmacen` | int | No | PRI |  |  |  |
| 5 | `idtipo` | int | No | PRI |  |  |  |
| 6 | `idproducto` | int | No | PRI |  |  |  |
| 7 | `ingresos` | decimal(18,2) | No |  |  |  |  |
| 8 | `salidas` | decimal(18,2) | No |  |  |  |  |
| 9 | `stock_final` | decimal(18,2) | No |  |  |  |  |
| 10 | `cierre` | varchar(1) | No | PRI |  |  |  |
| 11 | `usuario_crea` | int | No |  |  |  |  |
| 12 | `fecha_crea` | date | No |  |  |  |  |
| 13 | `hora_crea` | varchar(8) | No |  |  |  |  |
| 14 | `usuario_modifica` | int | Sí |  |  |  |  |
| 15 | `fecha_modifica` | date | Sí |  |  |  |  |
| 16 | `hora_modifica` | varchar(8) | Sí |  |  |  |  |

## 4. Tablas sensibles (solo estructura y cantidad de filas)

Clientes, personas, usuarios, médicos, pacientes, vendedores y otros datos personales. No se migran
y de ellas no se copia ningún valor. `personas` solo se lee para obtener RUC y razón social de los
proveedores que son personas jurídicas (ver `04_proveedor.sql`).

| Tabla | Filas exactas | Columnas |
|---|---:|---|
| `anticipos` | 0 | idcompania, tipo, idnumero, idpersona, femision, importe, saldo, observacion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_elimina, fecha_elimina, hora_elimina |
| `anulapoliclinico` | 31 | id_anulapoliclinico, id_policlinico, motivo, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina |
| `basecomisiongl` | 47 | idbasecomision, mes, anho, idtipovendedor, idvendedor, monto, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anulad, hora_anula |
| `canjec` | 0 | idcompania, idtipo, idnumero, femision, idpersona, idmoneda, tcambio, totalcanje, anulado, usuario_crea, fecha_crea, hora_crea, usuario_elimina, fecha_elimina, hora_elimina |
| `canjecd` | 0 | idcompania, idtipo, idnumero, idtransaccion, idnumerof, idpersona, saldo, importe, anulado |
| `canjecl` | 0 | idcompania, idtipo, idnumero, idtransaccion, idnumerol, numerol, femision, ndias, fvencimiento, importe, saldo, idcliente, razonsocial, iddirfiscal, direccion, ruc, telefono, nombreaval, docaval, diraval, telfaval, anulado |
| `clientecredito` | 86 | idclientecredito, idpersona, lineacredito, deuda, bloqueo, desbloqueo, cerrado, usuario_bloqueoauto, fecha_bloqueoauto, hora_bloqueoauto, usuario_desbloqueoauto, fecha_desbloqueoauto, hora_desbloqueoauto, usuario_bloqueomanual, fecha_bloqueomanual, hora_bloqueomanual, usuario_desbloqueomanual, fecha_desbloqueomanual, hora_desbloqueomanual, usuario_cerrado, fecha_cerrado, hora_cerrado |
| `clinicapaciente` | 60 | idclinicapaciente, descripcion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `clinicas` | 38 | idclinicas, descripcion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `cobrador` | 123 | idcobrador, idtipo, idtipodocumento, numdocumento, apellidos, nombres, toficina, tcasa, tcelular, email, direccion, idpais, iddepartamento, idprovincia, iddistrito, referencia, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina |
| `comisionnodoccliente` | 0 | idcomisionnodoccliente, mes, anho, idvendedortipo, idvendedor, idcompania, idtransaccion, idnumero, monto, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `comisionreppro` | 2,086 | mes, anho, idtipo, idvendedor, idtipo2, idcodigo, monto, div1, importe, porcentaje, total, anulado, usuario_crea, fecha_crea, hora_crea, usuario_anula, fecha_anula, hora_anula |
| `comisionsuperconf` | 24 | idcompania, mes, anho, idproducto, preciomayor, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `compusu` | 238 | idcompania, idusuario, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina |
| `consultorios` | 0 | idconsultorios, nombre, direccion, idpais, iddepartamento, idprovincia, iddistrito, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `conveniopaciente` | 3 | idconveniopaciente, descripcion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `ctaplanillacobranza` | 139 | idctacontable, idcompania, mes, anho, idtipopago, idbanco, ctacontable, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `ddtinformacion` | 0 | idddtinformacion, idcompania, idtransaccion, idnumero, nbulto, observaciones, iddespacha, idrecibe, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `ddtpersonal` | 10 | idddtpersonal, ndocumento, nombres, estado, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `despacho` | 32,991 | iddespacho, idcompania, idtipocobrador, idcobrador, idtransaccion, idnumero, cierre, usuario_cierre, fechacierre, horacierre, turno, liquidado, idliquidado, nplanilla, usuarioliquidado, fechaliquidado, horaliquidado, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina |
| `despachoautoriza` | 0 | id, tipo, estado, finaliza, iddespacho, usuario_apertura, fecha_apertura, hora_apertura, usuario_finaliza, fecha_finaliza, hora_finaliza |
| `despacholiq` | 4,551 | idliquidado, iddespacho, idcompania, tplanilla, nplanilla, monto, anulado, usuario_crea, fecha_crea, hora_crea, usuario_elimina, fecha_elimina, hora_elimina |
| `despachorecepcion` | 3,173 | iddespacho, idestado, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina |
| `entrega_producto` | 18,113 | idcompania, idtransaccion, idnumero, personaentrega, observacion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina |
| `farmacovigilancia` | 0 | idfarmacovigilancia, fregistro, nombre, edad, sexo, peso, diagnostico, msncomercial, msfabricantepais, mslote, msdosis, msvia, msfinicio, msffinal, msmotivopresc, mssuspension01, mssuspension02, msreexposicion01, msreexposicion02, msrecibetratamiento, msrecibetratamiento01, msrsanitario, msfvencimiento, rasradversa, rasemedicacion, raspcalidad, rasotro, rasespecifique, rasdescripcion, rasfinicioram, rasffinalram, rasleve, rasmoderada, rasgrave, rasmuerte, rasfmuerte, raspusograve, rasprolongo, rasdiscapacidad, rasanomalia, rasrecuperado, rasconsecuela, rasnorecuperado, rasmortal, rasdesconocido, rasresultados, mopncomercial, mopdosis, mopvia, mopfinicio, mopffinal, mopmotivopresc, drenombres, dretelefonos, drecorreo, drefiliacion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `guiacab` | 2,562 | idcompania, idtransaccion, idnumero, serie, numero, femision, ftraslado, idtipoguia, idpersona, dirpartida, dirllegada, modotraslado, idtipodocumento, numdocumento, nombretransp, nplaca, referencia, observacion, idalmacen, refrigerado, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, usuario_elimina, fecha_elimina, hora_elimina, peso, idalsalida, idalingreso, numinterno |
| `infomedisaludc` | 0 | idinfomedisaludc, fecha, dreferencia, idmedico, npaciente, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `infomedisaludd` | 0 | idinfomedisaludd, idinfomedisaludc, idproducto, nproducto, cantidad, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `kardexv` | 54,500 | idkvalorizado, idcompania, mes, anho, fecha, tipo1, numero1, tipo2, serie2, numero2, tipo3, serie3, numero3, idpersona, npersona, idtipoproducto, idproducto, nproducto, idumedida, cingreso, pingreso, tingreso, csalida, psalida, tsalida, csaldo, psaldo, tsaldo, observacion, tipoalmacen, nitem, cerrado, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `kardexv2` | 50,404 | idkvalorizado, idcompania, mes, anho, fecha, tipo1, numero1, tipo2, serie2, numero2, tipo3, serie3, numero3, idpersona, npersona, idtipoproducto, idproducto, nproducto, idumedida, cingreso, pingreso, tingreso, csalida, psalida, tsalida, csaldo, psaldo, tsaldo, observacion, tipoalmacen, nitem, cerrado, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `listapreciocli` | 63 | idlistaprecioc, idcompania, idcliente, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `listapreciomedico` | 0 | idlistapreciomedico, idlistaprecioc, idvendedortipo, idvendedor, idtipoproducto, idproducto, precio, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `listapreciopro` | 1,140 | idlistaprecioc, idcompania, idcliente, idtipoproducto, idproducto, precio, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula, directoprecio |
| `medico_adicional` | 495 | idmedico, codigo, cmp, movil, usuario, clave, valida_ingreso_movil, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina |
| `medicoalta` | 1,575 | idmedicoalta, mes, anho, idtipo, idtipdocumento, numdocumento, apellidos, nombres, toficina, tcasa, tcelular, cmp, rne, idmespecialidad, direccion, idpais, iddepartamento, idprovincia, iddistrito, estado, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina, idvendedor, institucion, idcategoria |
| `medicoapmovil` | 237,685 | idmedico, tipo, fecha, hora |
| `medicos_medisalud` | 0 | idmedico, idlatpharma, nmedico, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `medicostarget` | 2,354 | idmedicostarget, idtipodocumento, numdocumento, apellidos, nombres, telefono, cmp, rne, idmespecialidad, categoria, estado, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `medicostargetdir` | 4,120 | idmedicostarget, iddireccion, direccion, idpais, iddepartamento, idprovincia, iddistrito, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula, institucion |
| `medicotargetbaja` | 652 | idmedicotargetbaja, idmedicostarget, idjustifacion, observacion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `menuusuario` | 138 | id_menuusuario, idusuario, id_menuopcion, visible, usuario_modifica, fecha_modifica, hora_modifica |
| `modificaventa` | 3,524 | idmodificaventa, idcompania, idtransaccion, idnumero, idvendedortipo, idvendedor, anulado, usuario_crea, fecha_crea, hora_crea, usuario_anula, fecha_anula, hora_anula |
| `motivoreclamo` | 8 | idmotivoreclamo, descripcion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `pacienteseguro` | 2,096 | idpacienteseguro, idtipodocumento, numdocumento, nombre, apellidos, telefonos, email, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `pacienteseguro_old` | 0 | idpacienteseguro, idtipodocumento, numdocumento, nombre, apellidos, toficina, tcasa, tcelular, email, idtipovendedor, idvendedor, idseguro, idclinica, idconvenio, estado, observacion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `pacienteseguroarchivos` | 1,358 | idpacienteseguroarchivos, idpaciente, idregistro, rutaarchivo, nombrearchivo, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `pacienteseguroarchivos1` | 8,541 | idpacienteseguroarchivos, idpaciente, idpacienteseguroreg1, idpacienteseguroreg2, tiporegistro, rutaarchivo, nombrearchivo, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula, rutaalterna |
| `pacientesegurocorreos` | 3 | idconvenio, para, copia, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `pacienteseguropagos` | 567 | idpacienteseguropagos, numero, idpacienteseguro, idpacienteseguroreg1, idpacienteseguroreg2, cantidad, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula, tipopago, observacion |
| `pacienteseguroprod` | 12 | idproducto, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `pacienteseguroreg1` | 2,369 | idpacienteseguroreg1, fecha, idpacienteseguro, idtipovendedor, idvendedor, idseguro, idclinica, idconvenio, estado, observacion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula, usuarioreal |
| `pacienteseguroreg2` | 2,391 | idpacienteseguroreg2, idpacienteseguroreg1, idpacienteseguro, idtipoproducto, idproducto, cantidad, aprueba, faprobacion, aplica, faplicacion, idestado, observacion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula, observado, entregado, fentregado, fenproceso, frechazado, usuarioreal |
| `pacienteseguroregistro1` | 350 | idregistro, idpaciente, idtipoproducto, idproducto, cantidad, aprueba, faprobacion, aplica, faplicacion, idestado, observacion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `pedicab` | 28,583 | idcompania, idtransaccion, idnumero, serie, numero, femision, idcondpago, ndias, idmoneda, idpersona, iddfiscal, iddentrega, refentrega, idvendedortipo, idvendedor, observacion, fentrega, turnoentrega, idestado, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina, idalmacen, lugar_adicional, distrito_adicional, pweb, tipo_adicional, idclinica_adicional, nclinica_adicional, iddistrito_adicional |
| `persbloqueo` | 8 | idpersbloqueo, idcompania, idpersona, numdocumento, permitecondpago, estado, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `persdire` | 173,343 | idpersona, idperdire, direccion, pais, departamento, provincia, distrito, referencia, dfiscal, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina |
| `personas` | 137,310 | idpersonas, idtipdocumento, numdocumento, razonsocial, apellidos, nombres, toficina, tcasa, tcelular, contacto, idtipovendedor, idvendedor, idcondpago, cliente, proveedor, empleado, email, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina, agente_retencion, activalineacredito, montolineacredito, muestravendedor |
| `planillapersonal` | 757 | idplanillapersonal, idcompania, rcompania, mes, anho, codpersona, nompersona, dias, horas, faltas, dmedico, dsubsidio, dvacaciones, cargo, afp, cuspp, fingreso, docidentidad, basico, rembasica, asigfamiliar, comision, remvacaciones, movilidadcondtrab, otrosreintegros, gratificaciones, bonifextraordinario, totalingresos, snp, afpfondopens, primaseguro, afpcomvar, qtacategoria, otrosdsctosvar, adelanto, totaldsctos, netopagar, essalud, totalaportes, anulado, usuario_crea, fecha_crea, hora_crea, usuario_anula, fecha_anula, hora_anula |
| `policlinicos` | 1,159 | id_policlinico, mes, anho, fecha_atencion, idvendedor, id_establecimiento, id_tipo, idmespecialidad, turno, cantidad_pacientes, importe, total, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina |
| `privilegio1` | 260 | idusuario, menu1, menu2, menu3, menu4, menu5, menu6, menu7, menu8, menu9, menu10, menu11, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica |
| `privilegio2` | 266 | idusuario, menu11, menu12, menu13, menu14, menu15, menu16, menu17, menu18, menu19, menu110, menu111, menu112, menu113, menu114, menu115, menu116, menu117, menu118, menu21, menu22, menu23, menu24, menu25, menu26, menu27, menu28, menu29, menu210, menu31, menu32, menu33, menu34, menu35, menu41, menu42, menu51, menu52, menu53, menu54, menu55, menu56, menu57, menu58, menu59, menu510, menu511, menu512, menu61, menu62, menu63, menu64, menu65, menu66, menu67, menu68, menu69, menu610, menu71, menu72, menu73, menu74, menu81, menu82, menu83, menu84, menu85, menu86, menu87, menu88, menu89, menu91, menu92, menu93, menu94, menu95, menu96, menu97, menu98, menu101, menu102, menu103, menu104, menu105, menu106, menu107, menu108, menu1101, menu1102, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica |
| `privilegio3` | 248 | idusuario, menu1181, menu1182, menu1183, menu1184, menu211, menu212, menu213, menu231, menu232, menu351, menu352, menu353, menu354, menu355, menu356, menu551, menu552, menu553, menu554, menu555, menu556, menu561, menu562, menu563, menu564, menu565, menu566, menu567, menu568, menu569, menu631, menu632, menu691, menu6101, menu6102, menu741, menu742, menu743, menu744, menu745, menu746, menu841, menu842, menu861, menu862, menu881, menu882, menu883, menu911, menu912, menu913, menu914, menu915, menu921, menu922, menu931, menu932, menu941, menu942, menu943, menu944, menu945, menu946, menu947, menu948, menu949, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica |
| `privilegios` | 184 | idprivilegios, nivel, nombre_menu, descripcion, texto_mostrar, idpadre, orden, activo, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `receta` | 0 | idreceta, idcompania, idtransaccion, idnumero, fecha, idconsultorio, npaciente, edadpaciente, idmedico, cmp, rne, idproducto, cantidad, dci, diagnostico, indicaciones, observaciones, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `reclamopacientea` | 0 | idreclamopacientea, idreclamopacientec, idreclamopaciented, rutaarchivo, nombrearchivo, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `reclamopacientec` | 2 | idreclamopacientec, fecha, idcompania, idtransaccion, idnumero, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `reclamopaciented` | 2 | idreclamopaciented, idreclamopacientec, idtipoproducto, idproducto, idmotivoreclamo, reclamo, solucion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `record_alerta` | 2,976 | idusuario, idcliente, idproducto, fecha, hora, prioridad, cerrado |
| `record_alerta_u4` | 0 | idusuario, idcliente, idproducto, fecha, hora, prioridad, cerrado |
| `record_base` | 223,618 | idcliente, idproducto, dias, vencimiento, llamada, compra, baja, observacion, estado, usuario, diasvencidos, usuario_anterior |
| `record_base_u4` | 0 | idcliente, idproducto, dias, vencimiento, llamada, compra, baja, observacion, estado, usuario, diasvencidos, usuario_anterior |
| `record_comision` | 163 | mes, anho, idproducto, valor, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina |
| `record_comusuario` | 21 | mes, anho, idusuario, idrusuario, descripcion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_elimina, fecha_elimina, hora_elimina |
| `record_llamada` | 327,421 | idusuario, idcliente, idproducto, llamada, baja, idsituacion, observacion, fecha_compro, anulado, fecha_crea, hora_crea, pc_registro, usuario_crea, compro |
| `record_llamada_u4` | 0 | idusuario, idcliente, idproducto, llamada, baja, idsituacion, observacion, fecha_compro, anulado, fecha_crea, hora_crea, pc_registro |
| `record_producto` | 33 | id_producto, dias, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `record_producto_ps` | 7 | id_producto, dias, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `record_rcomision` | 345 | mes, anho, idrusuario, idproducto, cantidad, valor, total, cerrado, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula, usuario_cierra, fecha_cierra, hora_cierra |
| `record_situacion` | 15 | idsituacion, descripcion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina |
| `record_usuario` | 14 | idrusuario, descripcion, anulado, usuario_crea, fecha_crea, hora_crea, idusuario |
| `regvenprom` | 0 | idregvenprom, fecha, centro, paciente, dni, celular, idtipomedico, idmedico, nmedico, observacion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `rhdatousuario` | 93 | idusuario, idtipodocumento, numdocumento, fnacimiento, nombres, apellidos, telefonos, email, hijosmenores, direccion, idpais, iddepartamento, idprovincia, iddistrito, referencia, extpadres, extabuelos, exthijos, exthermanos, rutaarchivo1, nomarchivo1, rutaarchivo2, nomarchivo2, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `rotacionprodrepre` | 0 | idrotacionprodrepre, idusuario, mes, anho, idvendedortipo, idvendedor, idmedico, idproducto, cantidad, cierre1, cierre2, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `seguropaciente` | 19 | idseguropaciente, descripcion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `solapaanula` | 0 | idcompania, mes, anho, idmedico, idproducto, cantidad, valor, total, observacion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_anula, fecha_anula, hora_anula |
| `solapacong` | 0 | idsolapacong, idmedico, item, idtipo, descripcion, completo, valor, idproducto, estado, anulado, usuario_crea, feha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `solapadesc` | 0 | idcompania, mes, anho, idmedico, idtipo, item, descripcion, monto, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina, idsolapacong |
| `solapadocadicional` | 0 | mes, anho, idcompania, idtransaccion, idnumero, idtipovendedor, idvendedor, idproducto, cantidad, totalventa, svalor, stotal, sdiferencia, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica |
| `solapamed2` | 1,098 | idcompania, mes, anho, idmedico1, idmedico2, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina |
| `solapanodocumento` | 9,482 | idsolapanodocumento, mes, anho, idcompania, idtransaccion, idnumero, idtipovendedor, idvendedor, idproducto, cantidad, monto, anulado, usuario_crea, fecha_crea, hora_crea, usuario_anula, fecha_anula, hora_anula, rgconsidera |
| `solapapmed` | 0 | idcompania, mes, anho, idmedico, idproducto, valor, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina |
| `solapaprod` | 2 | idcompania, mes, anho, idproducto, valor, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina |
| `solapaprodadi` | 0 | idsolapaprodadi, idcompania, mes, anho, idvendedortipo, idvendedor, idproducto, valor, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `solapareg` | 0 | idcompania, mes, anho, idmedico, idproducto, cantidad, valor, total, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina |
| `targetvisita` | 39,873 | mes, anho, idtipo, idvendedor, idmedico, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `tipocobrador` | 3 | idtipocobrador, descripcion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina |
| `tipomedico` | 2 | idtipomedico, descripcion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `tmtipocontacto` | 8 | idtipocontacto, descripcion, anulado |
| `tomallamada` | 32,365 | idtomallamada, idpersona, idtipodocumento, numdocumento, nombres, apellidos, toficina, tcasa, tcelular, idtipovendedor, idvendedor, idtipocontacto, obscontacto, idmotivorechazo, obsrechazo, generapedido, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula, idfllamada, fllamada, estadofllamada, razonsocial, usuario_cierre, fecha_cierre, hora_cierre, idtomallamadacierre, idtomallamadaanterior, idtranspedido, idnumpedido, motivocierredirecto |
| `tomallamadaprod` | 40,013 | idtomallamada, idtipoproducto, idproducto, cantidad, anulado, usuario_crea, fecha_crea, hora_crea, usuario_anula, fecha_anula, hora_anula |
| `transportista` | 7 | idtransportista, idtipotransporte, idtipodocumento, numdocumento, nombres, numlicencia, placa, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula, modelo |
| `usuariobitacora` | 62,641 | idusuariobitacora, idusuario, tipo, opcion, equipo, fecha, hora |
| `usuarios` | 306 | idpersona, nusuario, clave, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina, anulaventa, validapedido, autorizadespacho, usuariosede, alertastock, alertadeuda, adminrecordatorio, adelantabaserecor, tusuariopedido, autorizamodificaventa, tipoweb, anulapedido, admintomallamada, autorizanccsiningreso, autorizacreditocliente, modificaventa, estado, alertarin, modificacobranza, autorizacredito, claveweb, adminrhdatousuario, admincajachica |
| `usuarios_privilegios` | 24,356 | idusuario, idprivilegios, activo, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica |
| `usuariosnomodifica` | 576 | idcompania, idusuario, mprecio, mimporte, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `usuariosxserie` | 585 | idcompania, idtransaccion, serie, idusuario, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina |
| `usuarioxalmacen` | 646 | idusuario, idalmacen, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica |
| `usuarioxsucursal` | 17 | idusuario, idcompania, idsucursal, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `vcliente` | 9,640 | mes, anho, idtipo, idvendedor, idpersona, pcomision, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina |
| `vcproducto` | 332,064 | mes, anho, idtipo, idvendedor, idpersona, idproducto, pcomision, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina |
| `vecabfa` | 45,355 | idcompania, idtransaccion, idnumero, serie, numero, idpedido, femision, fvencimiento, idmoneda, tipocambio, idcondpago, idpersona, iddfiscal, iddentrega, idvendedortipo, idvendedor, subtotal, tipoimpuesto, porcentaje, montoimpuesto, gravada, exonerada, inafecta, descuento, gratuito, total, saldo, idmotivo, observacion, conguia, conpedido, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina, diascredito, retencion, pretencion, mretencion, otro_npaciente, pagoproceso, otro_cpaciente, exportacion, docrelacionado, refopcional, idlistaprecio |
| `vendedire` | 1,783 | idvendedire, idtipovendedor, idvendedor, direccion, pais, departamento, provincia, distrito, referencia, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina |
| `vendedor` | 2,633 | idvendedor, idtipo, idtipdocumento, numdocumento, apellidos, nombres, toficina, tcasa, tcelular, pcomision, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina, codigo, cmp, sigla, rne, idmespecialidad, idtipomedico |
| `vendedortipo` | 7 | idvendedortipo, descripcion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifca, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina |
| `ventapromocion` | 0 | idventapromocion, idcompania, idtransaccion, idnumero, idcliente, femision, idpromocion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_anula, fecha_anula, hora_anula |
| `visitamedicaacompañante` | 5 | idvisitamedicaacompañante, numdocumento, nombres, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `visitamedicabjustificacion` | 3 | idvisitamedicabjustificacion, descripcion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `visitamedicalistaentregas` | 5 | idlistaentregas, descripcion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `visitamedicano` | 1,616 | idvisitamedicano, idvisita, observacion, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `visitamedicaprograma` | 37,373 | idvisitamedicaprograma, idusuario, mes, anho, semana, idmedico, fecha, turno, pencuentro, horario, visitado, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula, iddireccion, visitaadicional |
| `visitamedicaregistro` | 23,827 | idvisitamedicaregistro, idvisitamedicaprograma, comentario, compromiso, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula, idacompañante |
| `visitamedicaregistroentrega` | 25,270 | idregistroentrega, idvisitamedicaregistro, identrega, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `visitamedicaregistroproducto` | 121,916 | idregistroproducto, idvisitamedicaregistro, orden, idproducto, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `visitamedicasemanas` | 557 | mes, anho, semana, fecha, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_anula, fecha_anula, hora_anula |
| `vmedico` | 91,074 | mes, anho, idtipo, idvendedor, idmedico, pcomision, anulado, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica, usuario_elimina, fecha_elimina, hora_elimina, activogl |
| `vrpmedico` | 60,876 | idtipo, idvendedor, mes, anho, idmedico, idproducto, activo, usuario_crea, fecha_crea, hora_crea, usuario_modifica, fecha_modifica, hora_modifica |

## 5. Otras tablas (ventas, finanzas y módulos no relacionados con el inventario)

| Tabla | Clasificación | Filas (estimadas) | Columnas |
|---|---|---:|---:|
| `cocabfa` | Otra | 0 | 31 |
| `codetfa` | Otra | 3 | 23 |
| `compdire` | Otra | 18 | 20 |
| `departamento` | Otra | 25 | 14 |
| `distrito` | Otra | 1,867 | 16 |
| `establecimiento` | Otra | 17 | 12 |
| `menuopcion` | Otra | 75 | 8 |
| `mespecialidad` | Otra | 28 | 12 |
| `modotransporte` | Otra | 2 | 13 |
| `modulos` | Otra | 6 | 12 |
| `modulos_estado` | Otra | 144 | 11 |
| `pais` | Otra | 0 | 14 |
| `parametros` | Otra | 7 | 16 |
| `prodcomp` | Otra | 0 | 12 |
| `prodsumi` | Otra | 81 | 15 |
| `provincia` | Otra | 196 | 15 |
| `relaciondoc` | Otra | 0 | 13 |
| `servdescripcion` | Otra | 219 | 17 |
| `tipodocumento` | Otra | 5 | 16 |
| `tipoestablecimiento` | Otra | 22 | 12 |
| `tmmotivorechazo` | Otra | 3 | 3 |
| `vrepre` | Otra | 1,500 | 17 |
| `anulafelectronica` | Ventas y finanzas | 1,963 | 19 |
| `anulasolicita` | Ventas y finanzas | 2,137 | 18 |
| `anulaventa` | Ventas y finanzas | 2,850 | 8 |
| `aplic` | Ventas y finanzas | 3,332 | 12 |
| `aplicd1` | Ventas y finanzas | 3,334 | 8 |
| `aplicd2` | Ventas y finanzas | 3,336 | 8 |
| `banco` | Ventas y finanzas | 7 | 15 |
| `banco_cuenta` | Ventas y finanzas | 11 | 16 |
| `banco_tipo_cuenta` | Ventas y finanzas | 3 | 12 |
| `cajachica_cierre` | Ventas y finanzas | 139 | 19 |
| `cajachica_egreso` | Ventas y finanzas | 1,949 | 27 |
| `cajachica_ingreso` | Ventas y finanzas | 125 | 23 |
| `cajachica_num` | Ventas y finanzas | 2 | 13 |
| `companiatransf` | Ventas y finanzas | 2 | 13 |
| `compcta` | Ventas y finanzas | 8 | 13 |
| `compfelec` | Ventas y finanzas | 2 | 17 |
| `condpago` | Ventas y finanzas | 8 | 13 |
| `contaconcilbancaria` | Ventas y finanzas | 26,699 | 14 |
| `contaconcilopexterno` | Ventas y finanzas | 4,111 | 19 |
| `contaconcilopexternod` | Ventas y finanzas | 18,468 | 15 |
| `correnum` | Ventas y finanzas | 22 | 10 |
| `correxanho` | Ventas y finanzas | 2 | 5 |
| `detcfac` | Ventas y finanzas | 196 | 18 |
| `detdfac` | Ventas y finanzas | 205 | 17 |
| `detraccionbien` | Ventas y finanzas | 2 | 13 |
| `detraccionmpago` | Ventas y finanzas | 0 | 13 |
| `facanti` | Ventas y finanzas | 0 | 15 |
| `felectronica` | Ventas y finanzas | 47,611 | 19 |
| `gastorepresentacion` | Ventas y finanzas | 169 | 26 |
| `guiadet` | Ventas y finanzas | 8,589 | 12 |
| `guiafac` | Ventas y finanzas | 4,779 | 20 |
| `guiafac_respaldo_anulados` | Ventas y finanzas | 4,267 | 20 |
| `listaprecio` | Ventas y finanzas | 0 | 14 |
| `listaprecio_tipo` | Ventas y finanzas | 0 | 12 |
| `listaprecioc` | Ventas y finanzas | 54 | 15 |
| `moneda` | Ventas y finanzas | 3 | 14 |
| `motguia` | Ventas y finanzas | 2 | 13 |
| `motivoanula` | Ventas y finanzas | 24 | 13 |
| `motivoguia` | Ventas y finanzas | 10 | 13 |
| `movifac` | Ventas y finanzas | 42,210 | 12 |
| `movifac2` | Ventas y finanzas | 169 | 17 |
| `movifac3` | Ventas y finanzas | 0 | 17 |
| `moviguia` | Ventas y finanzas | 849 | 12 |
| `notafac` | Ventas y finanzas | 6,398 | 21 |
| `notasxdoc` | Ventas y finanzas | 0 | 12 |
| `notasxitem` | Ventas y finanzas | 140 | 15 |
| `numrelativo` | Ventas y finanzas | 356 | 23 |
| `numrelativopago` | Ventas y finanzas | 3 | 17 |
| `pagoprocesodoc` | Ventas y finanzas | 0 | 15 |
| `pagoprocesoruta` | Ventas y finanzas | 179 | 13 |
| `pagoprocesoruta2` | Ventas y finanzas | 14,235 | 23 |
| `pagoprocesosede1` | Ventas y finanzas | 0 | 12 |
| `pagoprocesosede2` | Ventas y finanzas | 0 | 12 |
| `pedidet` | Ventas y finanzas | 41,296 | 19 |
| `pedido_archivo` | Ventas y finanzas | 0 | 13 |
| `pedifac` | Ventas y finanzas | 56,870 | 21 |
| `plancob1` | Ventas y finanzas | 6,016 | 15 |
| `plancob2` | Ventas y finanzas | 40,058 | 18 |
| `plancob3` | Ventas y finanzas | 30,126 | 23 |
| `plancob4` | Ventas y finanzas | 0 | 16 |
| `pmovilidadc` | Ventas y finanzas | 116 | 18 |
| `pmovilidadd` | Ventas y finanzas | 194 | 15 |
| `promocion` | Ventas y finanzas | 10 | 21 |
| `puntoventa` | Ventas y finanzas | 12 | 15 |
| `regvenpromdet` | Ventas y finanzas | 0 | 16 |
| `rinprodregistro` | Ventas y finanzas | 56 | 21 |
| `rinproductos` | Ventas y finanzas | 15 | 15 |
| `rinproductos2` | Ventas y finanzas | 28 | 15 |
| `riprodconsulta` | Ventas y finanzas | 224 | 9 |
| `riprodconsulta2` | Ventas y finanzas | 1,705 | 9 |
| `rotacioncierrefarmacia` | Ventas y finanzas | 0 | 12 |
| `serienum` | Ventas y finanzas | 74 | 14 |
| `series` | Ventas y finanzas | 74 | 20 |
| `tipocambio` | Ventas y finanzas | 0 | 14 |
| `tipoigv` | Ventas y finanzas | 17 | 12 |
| `tiponotas` | Ventas y finanzas | 14 | 15 |
| `tipopago` | Ventas y finanzas | 18 | 12 |
| `vedetfa` | Ventas y finanzas | 92,872 | 16 |
| `vedetlt` | Ventas y finanzas | 57,792 | 10 |
| `venta_credito` | Ventas y finanzas | 0 | 8 |
| `ventacantidadfija` | Ventas y finanzas | 3 | 15 |
| `ventamodificaautoriza` | Ventas y finanzas | 1,329 | 18 |
| `ventanualprod_ha` | Ventas y finanzas | 0 | 13 |

## 6. Vistas, procedimientos y disparadores

Solo se listan los nombres; nunca se ejecutan.

- Vistas: ninguna
- Procedimientos y funciones: ninguno
- Disparadores: ninguno
