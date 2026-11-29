# Diagrama entidad-relación · Base `PharmaElite_SBI`

Generado desde los metadatos reales de la base (`sys.tables`, `sys.columns`, `sys.foreign_key_columns`)
el 11/10/2026: es exactamente el modelo que usa la aplicación. Detalle de cada tabla y regla en
`docs/MODELO_DATOS.md`; decisiones de diseño en `docs/DECISIONES.md`.

Resumen: **42 tablas** en cinco esquemas (sin contar `dbo.__EFMigrationsHistory`), más las vistas
`inv.vw_stock_lote`, `inv.vw_stock_producto`, `dw.vw_stock_vigente`, `dw.vw_historico_stock` y `dw.vw_exactitud_conteo`.

| Esquema | Tablas | Contenido |
|---|---|---|
| `seg` | 9 | Usuarios, perfiles (roles) y permisos (claims) de ASP.NET Core Identity, parámetros y auditoría |
| `inv` | 11 | Datos vigentes: catálogos, productos, lotes, stock por almacén, movimientos y conteos |
| `etl` | 13 | Cargas, rechazos, diferencias con la fuente y tablas de staging |
| `dw` | 7 | Esquema estrella por cortes: dimensiones y hechos para reportes históricos y Power BI |
| `rpt` | 2 | Catálogo de reportes y registro de cada consulta (tiempo de generación) |

## Cómo ver los diagramas como imagen

- **En línea:** copia un bloque `mermaid` (sin las líneas ```) en https://mermaid.live y descárgalo con
  *Actions › PNG* o *SVG* para tu informe.
- **En Visual Studio Code:** con la extensión «Markdown Preview Mermaid Support», abre este archivo y la
  vista previa (Ctrl+Mayús+V) dibuja los diagramas.
- **Desde la base real (SSMS):** conéctate a `DESKTOP-F1JOSS0\SQLEXPRESS`, despliega
  `PharmaElite_SBI › Diagramas de base de datos`, clic derecho › *Nuevo diagrama de base de datos*, agrega
  las tablas de `inv` (o de `dw`) y SSMS dibuja las relaciones. Es la evidencia más directa de que el modelo
  existe en la base; guárdalo con un nombre como `Inventario`.

Notación: `||--o{` = uno a muchos con clave foránea obligatoria; `|o--o{` = clave foránea opcional. `PK` clave
primaria, `FK` clave foránea, `UK` valor único.

## 1. Esquema `inv` · datos operativos

```mermaid
erDiagram
    almacen {
        int id PK
        nvarchar codigo UK
        nvarchar nombre UK
        varchar tipo
        bit cuenta_disponible
        bit activo
        varchar origen
        nvarchar id_origen
        datetime2 fecha_creacion
        datetime2 fecha_modificacion
    }
    categoria {
        int id PK
        nvarchar nombre UK
        nvarchar descripcion
        bit activo
        varchar origen
        nvarchar id_origen
        datetime2 fecha_creacion
        datetime2 fecha_modificacion
    }
    conteo {
        int id PK
        date fecha_conteo
        int id_almacen FK
        varchar estado
        nvarchar observacion
        int id_usuario_responsable FK
        datetime2 fecha_apertura
        datetime2 fecha_cierre
        int id_usuario_cierre FK
    }
    conteo_detalle {
        int id PK
        int id_conteo FK
        int id_lote FK
        decimal stock_sistema
        decimal cantidad_contada
        decimal diferencia
        nvarchar observacion
    }
    laboratorio {
        int id PK
        nvarchar nombre UK
        bit activo
        varchar origen
        nvarchar id_origen
        datetime2 fecha_creacion
        datetime2 fecha_modificacion
    }
    lote {
        int id PK
        int id_producto FK
        nvarchar numero_lote
        date fecha_fabricacion
        date fecha_vencimiento
        int id_proveedor FK
        decimal costo_unitario
        varchar estado
        nvarchar motivo_anulacion
        bit modificado_en_sbi
        timestamp version
        varchar origen
        nvarchar id_origen
        datetime2 fecha_creacion
        datetime2 fecha_modificacion
    }
    movimiento {
        bigint id PK
        datetime2 fecha_hora
        int id_lote FK
        int id_almacen FK
        varchar tipo
        decimal cantidad
        decimal stock_anterior
        decimal stock_nuevo
        nvarchar motivo
        nvarchar documento_referencia
        int id_carga FK
        int id_usuario FK
        varchar origen
        nvarchar id_origen
    }
    producto {
        int id PK
        nvarchar codigo UK
        nvarchar nombre
        int id_categoria FK
        int id_laboratorio FK
        int id_unidad_medida FK
        int id_proveedor FK
        nvarchar presentacion
        nvarchar concentracion
        nvarchar registro_sanitario
        nvarchar principio_activo
        decimal stock_minimo
        decimal stock_maximo
        bit activo
        bit modificado_en_sbi
        timestamp version
        varchar origen
        nvarchar id_origen
        datetime2 fecha_creacion
        datetime2 fecha_modificacion
    }
    proveedor {
        int id PK
        char ruc UK
        nvarchar razon_social
        bit activo
        varchar origen
        nvarchar id_origen
        datetime2 fecha_creacion
        datetime2 fecha_modificacion
    }
    stock {
        int id PK
        int id_lote FK
        int id_almacen FK
        decimal cantidad
        datetime2 fecha_actualizacion
        varchar origen
        timestamp version
    }
    unidad_medida {
        int id PK
        nvarchar codigo UK
        nvarchar nombre
        bit activo
        varchar origen
        nvarchar id_origen
        datetime2 fecha_creacion
        datetime2 fecha_modificacion
    }
    etl_carga {
        int id PK "tabla del esquema etl"
    }
    seg_usuario {
        int id PK "tabla del esquema seg"
    }
    almacen ||--o{ conteo : "id_almacen"
    almacen ||--o{ movimiento : "id_almacen"
    almacen ||--o{ stock : "id_almacen"
    categoria ||--o{ producto : "id_categoria"
    conteo ||--o{ conteo_detalle : "id_conteo"
    etl_carga |o--o{ movimiento : "id_carga"
    laboratorio |o--o{ producto : "id_laboratorio"
    lote ||--o{ conteo_detalle : "id_lote"
    lote ||--o{ movimiento : "id_lote"
    lote ||--o{ stock : "id_lote"
    producto ||--o{ lote : "id_producto"
    proveedor |o--o{ lote : "id_proveedor"
    proveedor |o--o{ producto : "id_proveedor"
    seg_usuario |o--o{ conteo : "id_usuario_cierre"
    seg_usuario |o--o{ movimiento : "id_usuario"
    seg_usuario ||--o{ conteo : "id_usuario_responsable"
    unidad_medida ||--o{ producto : "id_unidad_medida"
```

## 2. Esquema `dw` · esquema estrella por cortes

```mermaid
erDiagram
    corte {
        int id_corte PK
        datetime2 fecha_hora
        int id_fecha FK
        int id_carga FK
        varchar origen
        nvarchar usuario
    }
    dim_almacen {
        int id_almacen PK
        nvarchar codigo
        nvarchar nombre
        varchar tipo
    }
    dim_producto {
        int id_producto PK
        nvarchar codigo
        nvarchar nombre
        nvarchar categoria
        nvarchar laboratorio
        nvarchar unidad_medida
        nvarchar presentacion
        bit activo
    }
    dim_proveedor {
        int id_proveedor PK
        char ruc
        nvarchar razon_social
    }
    dim_tiempo {
        int id_fecha PK
        date fecha UK
        tinyint dia
        tinyint mes
        nvarchar nombre_mes
        tinyint trimestre
        smallint anio
        tinyint dia_semana
        nvarchar nombre_dia
        bit es_fin_de_semana
    }
    hecho_conteo {
        bigint id PK
        int id_conteo
        int id_fecha FK
        int id_producto FK
        int id_almacen FK
        nvarchar numero_lote
        decimal stock_sistema
        decimal cantidad_contada
        decimal diferencia_absoluta
    }
    hecho_inventario {
        bigint id PK
        int id_corte FK
        int id_fecha FK
        int id_producto FK
        int id_almacen FK
        int id_proveedor FK
        nvarchar numero_lote
        date fecha_vencimiento
        nvarchar estado_vencimiento
        decimal cantidad
        decimal cantidad_disponible
        decimal stock_minimo
        decimal stock_maximo
        decimal costo_unitario
        decimal valor
    }
    etl_carga {
        int id PK "tabla del esquema etl"
    }
    corte ||--o{ hecho_inventario : "id_corte"
    dim_almacen ||--o{ hecho_conteo : "id_almacen"
    dim_almacen ||--o{ hecho_inventario : "id_almacen"
    dim_producto ||--o{ hecho_conteo : "id_producto"
    dim_producto ||--o{ hecho_inventario : "id_producto"
    dim_proveedor |o--o{ hecho_inventario : "id_proveedor"
    dim_tiempo ||--o{ corte : "id_fecha"
    dim_tiempo ||--o{ hecho_conteo : "id_fecha"
    dim_tiempo ||--o{ hecho_inventario : "id_fecha"
    etl_carga |o--o{ corte : "id_carga"
```

## 3. Esquema `seg` · seguridad, parámetros y auditoría

```mermaid
erDiagram
    auditoria {
        bigint id PK
        datetime2 fecha_hora
        int id_usuario
        nvarchar nombre_usuario
        varchar accion
        nvarchar entidad
        nvarchar id_registro
        nvarchar valores_anteriores
        nvarchar valores_nuevos
        varchar direccion_ip
    }
    parametro {
        nvarchar clave PK
        nvarchar valor
        varchar tipo
        nvarchar descripcion
        datetime2 fecha_modificacion
        nvarchar modificado_por
    }
    rol {
        int id PK
        nvarchar descripcion
        bit es_sistema
        int orden
        nvarchar name
        nvarchar normalized_name UK
        nvarchar concurrency_stamp
    }
    rol_claim {
        int id PK
        int role_id FK
        nvarchar claim_type
        nvarchar claim_value
    }
    usuario {
        int id PK
        nvarchar nombre_completo
        nvarchar area
        nvarchar cargo
        tinyint estado
        nvarchar motivo_solicitud
        nvarchar motivo_rechazo
        bit debe_cambiar_clave
        datetime2 fecha_registro
        datetime2 fecha_aprobacion
        int id_aprobado_por FK
        datetime2 ultimo_acceso
        nvarchar user_name
        nvarchar normalized_user_name UK
        nvarchar email
        nvarchar normalized_email UK
        bit email_confirmed
        nvarchar password_hash
        nvarchar security_stamp
        nvarchar concurrency_stamp
        nvarchar phone_number
        bit phone_number_confirmed
        bit two_factor_enabled
        datetimeoffset lockout_end
        bit lockout_enabled
        int access_failed_count
    }
    usuario_claim {
        int id PK
        int user_id FK
        nvarchar claim_type
        nvarchar claim_value
    }
    usuario_login {
        nvarchar login_provider PK
        nvarchar provider_key PK
        nvarchar provider_display_name
        int user_id FK
    }
    usuario_rol {
        int user_id PK, FK
        int role_id PK, FK
    }
    usuario_token {
        int user_id PK, FK
        nvarchar login_provider PK
        nvarchar name PK
        nvarchar value
    }
    rol ||--o{ rol_claim : "role_id"
    rol ||--o{ usuario_rol : "role_id"
    usuario |o--o{ usuario : "id_aprobado_por"
    usuario ||--o{ usuario_claim : "user_id"
    usuario ||--o{ usuario_login : "user_id"
    usuario ||--o{ usuario_rol : "user_id"
    usuario ||--o{ usuario_token : "user_id"
```

## 4. Esquema `etl` · cargas y staging

Las tablas de staging guardan todo como texto para validar antes de cargar; aquí se muestran solo sus claves.

```mermaid
erDiagram
    carga {
        int id PK
        varchar tipo
        nvarchar origen
        bit simulada
        datetime2 fecha_inicio
        datetime2 fecha_fin
        int id_usuario FK
        nvarchar usuario_sistema
        int filas_leidas
        int filas_insertadas
        int filas_actualizadas
        int filas_rechazadas
        int advertencias
        decimal porcentaje_rechazo
        int productos_fuente
        varchar estado
        nvarchar mensaje
    }
    diferencia {
        bigint id PK
        int id_carga FK
        nvarchar entidad
        nvarchar id_registro
        nvarchar campo
        nvarchar valor_sbi
        nvarchar valor_fuente
    }
    rechazo {
        bigint id PK
        int id_carga FK
        nvarchar entidad
        int fila
        nvarchar clave_origen
        varchar severidad
        nvarchar motivo
        nvarchar valor
    }
    stg_almacen {
        bigint id_stg PK
        texto mas_9_columnas "columnas de texto de la fuente"
    }
    stg_categoria {
        bigint id_stg PK
        texto mas_8_columnas "columnas de texto de la fuente"
    }
    stg_inventario {
        bigint id_stg PK
        texto mas_21_columnas "columnas de texto de la fuente"
    }
    stg_laboratorio {
        bigint id_stg PK
        texto mas_7_columnas "columnas de texto de la fuente"
    }
    stg_lote {
        bigint id_stg PK
        texto mas_13_columnas "columnas de texto de la fuente"
    }
    stg_movimiento {
        bigint id_stg PK
        texto mas_11_columnas "columnas de texto de la fuente"
    }
    stg_producto {
        bigint id_stg PK
        texto mas_18_columnas "columnas de texto de la fuente"
    }
    stg_proveedor {
        bigint id_stg PK
        texto mas_8_columnas "columnas de texto de la fuente"
    }
    stg_stock {
        bigint id_stg PK
        texto mas_8_columnas "columnas de texto de la fuente"
    }
    stg_unidad_medida {
        bigint id_stg PK
        texto mas_8_columnas "columnas de texto de la fuente"
    }
    seg_usuario {
        int id PK "tabla del esquema seg"
    }
    carga ||--o{ diferencia : "id_carga"
    carga ||--o{ rechazo : "id_carga"
    seg_usuario |o--o{ carga : "id_usuario"
```

## 5. Esquema `rpt` · reportes

```mermaid
erDiagram
    consulta {
        bigint id PK
        datetime2 fecha_hora
        int id_usuario
        char codigo_reporte
        nvarchar filtros
        int duracion_ms
        int filas
    }
    reporte {
        int id PK
        char codigo UK
        nvarchar nombre
        nvarchar descripcion
        nvarchar tipo
        nvarchar ruta
        nvarchar permiso
        tinyint sprint
        int orden
        bit activo
        nvarchar historias
    }
```
