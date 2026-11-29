IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    IF SCHEMA_ID(N'inv') IS NULL EXEC(N'CREATE SCHEMA [inv];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    IF SCHEMA_ID(N'seg') IS NULL EXEC(N'CREATE SCHEMA [seg];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    IF SCHEMA_ID(N'etl') IS NULL EXEC(N'CREATE SCHEMA [etl];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    IF SCHEMA_ID(N'rpt') IS NULL EXEC(N'CREATE SCHEMA [rpt];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    IF SCHEMA_ID(N'dw') IS NULL EXEC(N'CREATE SCHEMA [dw];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [inv].[almacen] (
        [id] int NOT NULL IDENTITY,
        [codigo] nvarchar(20) NOT NULL,
        [nombre] nvarchar(100) NOT NULL,
        [tipo] varchar(15) NOT NULL,
        [cuenta_disponible] bit NOT NULL,
        [activo] bit NOT NULL,
        [origen] varchar(10) NOT NULL,
        [id_origen] nvarchar(50) NULL,
        [fecha_creacion] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [fecha_modificacion] datetime2(0) NULL,
        CONSTRAINT [pk_almacen] PRIMARY KEY ([id]),
        CONSTRAINT [ck_almacen_origen] CHECK ([origen] IN ('LATGROUP', 'ARCHIVO', 'SBI')),
        CONSTRAINT [ck_almacen_tipo] CHECK ([tipo] IN ('APROBADOS', 'CUARENTENA', 'CONTRAMUESTRA', 'DEVOLUCIONES', 'BAJAS', 'OTRO'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [seg].[auditoria] (
        [id] bigint NOT NULL IDENTITY,
        [fecha_hora] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [id_usuario] int NULL,
        [nombre_usuario] nvarchar(100) NULL,
        [accion] varchar(30) NOT NULL,
        [entidad] nvarchar(60) NOT NULL,
        [id_registro] nvarchar(50) NULL,
        [valores_anteriores] nvarchar(max) NULL,
        [valores_nuevos] nvarchar(max) NULL,
        [direccion_ip] varchar(45) NULL,
        CONSTRAINT [pk_auditoria] PRIMARY KEY ([id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [inv].[categoria] (
        [id] int NOT NULL IDENTITY,
        [nombre] nvarchar(100) NOT NULL,
        [descripcion] nvarchar(200) NULL,
        [activo] bit NOT NULL,
        [origen] varchar(10) NOT NULL,
        [id_origen] nvarchar(50) NULL,
        [fecha_creacion] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [fecha_modificacion] datetime2(0) NULL,
        CONSTRAINT [pk_categoria] PRIMARY KEY ([id]),
        CONSTRAINT [ck_categoria_origen] CHECK ([origen] IN ('LATGROUP', 'ARCHIVO', 'SBI'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [rpt].[consulta] (
        [id] bigint NOT NULL IDENTITY,
        [fecha_hora] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [id_usuario] int NULL,
        [codigo_reporte] char(3) NOT NULL,
        [filtros] nvarchar(1000) NULL,
        [duracion_ms] int NOT NULL,
        [filas] int NOT NULL,
        CONSTRAINT [pk_consulta] PRIMARY KEY ([id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [dw].[dim_almacen] (
        [id_almacen] int NOT NULL,
        [codigo] nvarchar(20) NOT NULL,
        [nombre] nvarchar(100) NOT NULL,
        [tipo] varchar(15) NULL,
        CONSTRAINT [pk_dim_almacen] PRIMARY KEY ([id_almacen])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [dw].[dim_producto] (
        [id_producto] int NOT NULL,
        [codigo] nvarchar(50) NOT NULL,
        [nombre] nvarchar(200) NOT NULL,
        [categoria] nvarchar(100) NOT NULL,
        [laboratorio] nvarchar(150) NULL,
        [unidad_medida] nvarchar(50) NULL,
        [presentacion] nvarchar(100) NULL,
        [activo] bit NOT NULL,
        CONSTRAINT [pk_dim_producto] PRIMARY KEY ([id_producto])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [dw].[dim_proveedor] (
        [id_proveedor] int NOT NULL,
        [ruc] char(11) NULL,
        [razon_social] nvarchar(200) NOT NULL,
        CONSTRAINT [pk_dim_proveedor] PRIMARY KEY ([id_proveedor])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [dw].[dim_tiempo] (
        [id_fecha] int NOT NULL,
        [fecha] date NOT NULL,
        [dia] tinyint NOT NULL,
        [mes] tinyint NOT NULL,
        [nombre_mes] nvarchar(15) NOT NULL,
        [trimestre] tinyint NOT NULL,
        [anio] smallint NOT NULL,
        [dia_semana] tinyint NOT NULL,
        [nombre_dia] nvarchar(15) NOT NULL,
        [es_fin_de_semana] bit NOT NULL,
        CONSTRAINT [pk_dim_tiempo] PRIMARY KEY ([id_fecha])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [inv].[laboratorio] (
        [id] int NOT NULL IDENTITY,
        [nombre] nvarchar(150) NOT NULL,
        [activo] bit NOT NULL,
        [origen] varchar(10) NOT NULL,
        [id_origen] nvarchar(50) NULL,
        [fecha_creacion] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [fecha_modificacion] datetime2(0) NULL,
        CONSTRAINT [pk_laboratorio] PRIMARY KEY ([id]),
        CONSTRAINT [ck_laboratorio_origen] CHECK ([origen] IN ('LATGROUP', 'ARCHIVO', 'SBI'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [seg].[parametro] (
        [clave] nvarchar(50) NOT NULL,
        [valor] nvarchar(200) NOT NULL,
        [tipo] varchar(10) NOT NULL,
        [descripcion] nvarchar(200) NULL,
        [fecha_modificacion] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [modificado_por] nvarchar(100) NULL,
        CONSTRAINT [pk_parametro] PRIMARY KEY ([clave]),
        CONSTRAINT [ck_parametro_tipo] CHECK ([tipo] IN ('entero', 'decimal', 'texto'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [inv].[proveedor] (
        [id] int NOT NULL IDENTITY,
        [ruc] char(11) NULL,
        [razon_social] nvarchar(200) NOT NULL,
        [activo] bit NOT NULL,
        [origen] varchar(10) NOT NULL,
        [id_origen] nvarchar(50) NULL,
        [fecha_creacion] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [fecha_modificacion] datetime2(0) NULL,
        CONSTRAINT [pk_proveedor] PRIMARY KEY ([id]),
        CONSTRAINT [ck_proveedor_origen] CHECK ([origen] IN ('LATGROUP', 'ARCHIVO', 'SBI')),
        CONSTRAINT [ck_proveedor_ruc] CHECK ([ruc] IS NULL OR (LEN([ruc]) = 11 AND [ruc] NOT LIKE '%[^0-9]%'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [rpt].[reporte] (
        [id] int NOT NULL IDENTITY,
        [codigo] char(3) NOT NULL,
        [nombre] nvarchar(100) NOT NULL,
        [descripcion] nvarchar(300) NULL,
        [tipo] nvarchar(30) NOT NULL,
        [ruta] nvarchar(100) NOT NULL,
        [permiso] nvarchar(60) NOT NULL,
        [sprint] tinyint NOT NULL,
        [orden] int NOT NULL,
        [activo] bit NOT NULL,
        [historias] nvarchar(50) NULL,
        CONSTRAINT [pk_reporte] PRIMARY KEY ([id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [seg].[rol] (
        [id] int NOT NULL IDENTITY,
        [descripcion] nvarchar(200) NULL,
        [es_sistema] bit NOT NULL,
        [orden] int NOT NULL,
        [name] nvarchar(256) NULL,
        [normalized_name] nvarchar(256) NULL,
        [concurrency_stamp] nvarchar(max) NULL,
        CONSTRAINT [pk_rol] PRIMARY KEY ([id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [etl].[stg_almacen] (
        [id_stg] bigint NOT NULL IDENTITY,
        [codigo] nvarchar(500) NULL,
        [nombre] nvarchar(500) NULL,
        [tipo] nvarchar(500) NULL,
        [activo] nvarchar(500) NULL,
        [id_carga] int NOT NULL,
        [fila] int NOT NULL,
        [clave_origen] nvarchar(100) NULL,
        [motivo_rechazo] nvarchar(300) NULL,
        [id_destino] int NULL,
        CONSTRAINT [pk_stg_almacen] PRIMARY KEY ([id_stg])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [etl].[stg_categoria] (
        [id_stg] bigint NOT NULL IDENTITY,
        [nombre] nvarchar(500) NULL,
        [descripcion] nvarchar(500) NULL,
        [activo] nvarchar(500) NULL,
        [id_carga] int NOT NULL,
        [fila] int NOT NULL,
        [clave_origen] nvarchar(100) NULL,
        [motivo_rechazo] nvarchar(300) NULL,
        [id_destino] int NULL,
        CONSTRAINT [pk_stg_categoria] PRIMARY KEY ([id_stg])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [etl].[stg_inventario] (
        [id_stg] bigint NOT NULL IDENTITY,
        [codigo_producto] nvarchar(500) NULL,
        [nombre_producto] nvarchar(500) NULL,
        [categoria] nvarchar(500) NULL,
        [presentacion] nvarchar(500) NULL,
        [unidad_medida] nvarchar(500) NULL,
        [laboratorio] nvarchar(500) NULL,
        [codigo_proveedor] nvarchar(500) NULL,
        [proveedor] nvarchar(500) NULL,
        [ruc_proveedor] nvarchar(500) NULL,
        [almacen] nvarchar(500) NULL,
        [lote] nvarchar(500) NULL,
        [fecha_vencimiento] nvarchar(500) NULL,
        [stock_actual] nvarchar(500) NULL,
        [stock_minimo] nvarchar(500) NULL,
        [stock_maximo] nvarchar(500) NULL,
        [costo_unitario] nvarchar(500) NULL,
        [id_carga] int NOT NULL,
        [fila] int NOT NULL,
        [clave_origen] nvarchar(100) NULL,
        [motivo_rechazo] nvarchar(300) NULL,
        [id_destino] int NULL,
        CONSTRAINT [pk_stg_inventario] PRIMARY KEY ([id_stg])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [etl].[stg_laboratorio] (
        [id_stg] bigint NOT NULL IDENTITY,
        [nombre] nvarchar(500) NULL,
        [activo] nvarchar(500) NULL,
        [id_carga] int NOT NULL,
        [fila] int NOT NULL,
        [clave_origen] nvarchar(100) NULL,
        [motivo_rechazo] nvarchar(300) NULL,
        [id_destino] int NULL,
        CONSTRAINT [pk_stg_laboratorio] PRIMARY KEY ([id_stg])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [etl].[stg_lote] (
        [id_stg] bigint NOT NULL IDENTITY,
        [clave_producto] nvarchar(500) NULL,
        [numero_lote] nvarchar(500) NULL,
        [fecha_fabricacion] nvarchar(500) NULL,
        [fecha_vencimiento] nvarchar(500) NULL,
        [clave_proveedor] nvarchar(500) NULL,
        [costo_unitario] nvarchar(500) NULL,
        [fuente_costo] nvarchar(500) NULL,
        [estado] nvarchar(500) NULL,
        [id_carga] int NOT NULL,
        [fila] int NOT NULL,
        [clave_origen] nvarchar(100) NULL,
        [motivo_rechazo] nvarchar(300) NULL,
        [id_destino] int NULL,
        CONSTRAINT [pk_stg_lote] PRIMARY KEY ([id_stg])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [etl].[stg_movimiento] (
        [id_stg] bigint NOT NULL IDENTITY,
        [fecha] nvarchar(500) NULL,
        [clave_lote] nvarchar(500) NULL,
        [clave_almacen] nvarchar(500) NULL,
        [tipo] nvarchar(500) NULL,
        [cantidad] nvarchar(500) NULL,
        [documento_referencia] nvarchar(500) NULL,
        [id_carga] int NOT NULL,
        [fila] int NOT NULL,
        [clave_origen] nvarchar(100) NULL,
        [motivo_rechazo] nvarchar(300) NULL,
        [id_destino] int NULL,
        CONSTRAINT [pk_stg_movimiento] PRIMARY KEY ([id_stg])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [etl].[stg_producto] (
        [id_stg] bigint NOT NULL IDENTITY,
        [codigo] nvarchar(500) NULL,
        [nombre] nvarchar(500) NULL,
        [clave_categoria] nvarchar(500) NULL,
        [clave_laboratorio] nvarchar(500) NULL,
        [clave_unidad_medida] nvarchar(500) NULL,
        [clave_proveedor] nvarchar(500) NULL,
        [presentacion] nvarchar(500) NULL,
        [concentracion] nvarchar(500) NULL,
        [registro_sanitario] nvarchar(500) NULL,
        [principio_activo] nvarchar(500) NULL,
        [stock_minimo] nvarchar(500) NULL,
        [stock_maximo] nvarchar(500) NULL,
        [activo] nvarchar(500) NULL,
        [id_carga] int NOT NULL,
        [fila] int NOT NULL,
        [clave_origen] nvarchar(100) NULL,
        [motivo_rechazo] nvarchar(300) NULL,
        [id_destino] int NULL,
        CONSTRAINT [pk_stg_producto] PRIMARY KEY ([id_stg])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [etl].[stg_proveedor] (
        [id_stg] bigint NOT NULL IDENTITY,
        [ruc] nvarchar(500) NULL,
        [razon_social] nvarchar(500) NULL,
        [activo] nvarchar(500) NULL,
        [id_carga] int NOT NULL,
        [fila] int NOT NULL,
        [clave_origen] nvarchar(100) NULL,
        [motivo_rechazo] nvarchar(300) NULL,
        [id_destino] int NULL,
        CONSTRAINT [pk_stg_proveedor] PRIMARY KEY ([id_stg])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [etl].[stg_stock] (
        [id_stg] bigint NOT NULL IDENTITY,
        [clave_lote] nvarchar(500) NULL,
        [clave_almacen] nvarchar(500) NULL,
        [cantidad] nvarchar(500) NULL,
        [id_carga] int NOT NULL,
        [fila] int NOT NULL,
        [clave_origen] nvarchar(100) NULL,
        [motivo_rechazo] nvarchar(300) NULL,
        [id_destino] int NULL,
        CONSTRAINT [pk_stg_stock] PRIMARY KEY ([id_stg])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [etl].[stg_unidad_medida] (
        [id_stg] bigint NOT NULL IDENTITY,
        [codigo] nvarchar(500) NULL,
        [nombre] nvarchar(500) NULL,
        [activo] nvarchar(500) NULL,
        [id_carga] int NOT NULL,
        [fila] int NOT NULL,
        [clave_origen] nvarchar(100) NULL,
        [motivo_rechazo] nvarchar(300) NULL,
        [id_destino] int NULL,
        CONSTRAINT [pk_stg_unidad_medida] PRIMARY KEY ([id_stg])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [inv].[unidad_medida] (
        [id] int NOT NULL IDENTITY,
        [codigo] nvarchar(10) NOT NULL,
        [nombre] nvarchar(50) NOT NULL,
        [activo] bit NOT NULL,
        [origen] varchar(10) NOT NULL,
        [id_origen] nvarchar(50) NULL,
        [fecha_creacion] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [fecha_modificacion] datetime2(0) NULL,
        CONSTRAINT [pk_unidad_medida] PRIMARY KEY ([id]),
        CONSTRAINT [ck_unidad_medida_origen] CHECK ([origen] IN ('LATGROUP', 'ARCHIVO', 'SBI'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [seg].[usuario] (
        [id] int NOT NULL IDENTITY,
        [nombre_completo] nvarchar(120) NOT NULL,
        [area] nvarchar(80) NULL,
        [cargo] nvarchar(80) NULL,
        [estado] tinyint NOT NULL,
        [motivo_solicitud] nvarchar(300) NULL,
        [motivo_rechazo] nvarchar(300) NULL,
        [debe_cambiar_clave] bit NOT NULL,
        [fecha_registro] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [fecha_aprobacion] datetime2(0) NULL,
        [id_aprobado_por] int NULL,
        [ultimo_acceso] datetime2(0) NULL,
        [user_name] nvarchar(256) NULL,
        [normalized_user_name] nvarchar(256) NULL,
        [email] nvarchar(256) NULL,
        [normalized_email] nvarchar(256) NULL,
        [email_confirmed] bit NOT NULL,
        [password_hash] nvarchar(max) NULL,
        [security_stamp] nvarchar(max) NULL,
        [concurrency_stamp] nvarchar(max) NULL,
        [phone_number] nvarchar(max) NULL,
        [phone_number_confirmed] bit NOT NULL,
        [two_factor_enabled] bit NOT NULL,
        [lockout_end] datetimeoffset NULL,
        [lockout_enabled] bit NOT NULL,
        [access_failed_count] int NOT NULL,
        CONSTRAINT [pk_usuario] PRIMARY KEY ([id]),
        CONSTRAINT [ck_usuario_estado] CHECK ([estado] BETWEEN 1 AND 4),
        CONSTRAINT [fk_usuario_usuario_id_aprobado_por] FOREIGN KEY ([id_aprobado_por]) REFERENCES [seg].[usuario] ([id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [dw].[hecho_conteo] (
        [id] bigint NOT NULL IDENTITY,
        [id_conteo] int NOT NULL,
        [id_fecha] int NOT NULL,
        [id_producto] int NOT NULL,
        [id_almacen] int NOT NULL,
        [numero_lote] nvarchar(50) NOT NULL,
        [stock_sistema] decimal(18,2) NOT NULL,
        [cantidad_contada] decimal(18,2) NOT NULL,
        [diferencia_absoluta] decimal(18,2) NOT NULL,
        CONSTRAINT [pk_hecho_conteo] PRIMARY KEY ([id]),
        CONSTRAINT [fk_hecho_conteo_dim_almacen_id_almacen] FOREIGN KEY ([id_almacen]) REFERENCES [dw].[dim_almacen] ([id_almacen]) ON DELETE NO ACTION,
        CONSTRAINT [fk_hecho_conteo_dim_producto_id_producto] FOREIGN KEY ([id_producto]) REFERENCES [dw].[dim_producto] ([id_producto]) ON DELETE NO ACTION,
        CONSTRAINT [fk_hecho_conteo_dim_tiempo_id_fecha] FOREIGN KEY ([id_fecha]) REFERENCES [dw].[dim_tiempo] ([id_fecha]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [seg].[rol_claim] (
        [id] int NOT NULL IDENTITY,
        [role_id] int NOT NULL,
        [claim_type] nvarchar(50) NULL,
        [claim_value] nvarchar(100) NULL,
        CONSTRAINT [pk_rol_claim] PRIMARY KEY ([id]),
        CONSTRAINT [fk_rol_claim_rol_role_id] FOREIGN KEY ([role_id]) REFERENCES [seg].[rol] ([id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [inv].[producto] (
        [id] int NOT NULL IDENTITY,
        [codigo] nvarchar(50) NOT NULL,
        [nombre] nvarchar(200) NOT NULL,
        [id_categoria] int NOT NULL,
        [id_laboratorio] int NULL,
        [id_unidad_medida] int NOT NULL,
        [id_proveedor] int NULL,
        [presentacion] nvarchar(100) NULL,
        [concentracion] nvarchar(100) NULL,
        [registro_sanitario] nvarchar(30) NULL,
        [principio_activo] nvarchar(200) NULL,
        [stock_minimo] decimal(18,2) NOT NULL,
        [stock_maximo] decimal(18,2) NULL,
        [activo] bit NOT NULL,
        [modificado_en_sbi] bit NOT NULL,
        [version] rowversion NOT NULL,
        [origen] varchar(10) NOT NULL,
        [id_origen] nvarchar(50) NULL,
        [fecha_creacion] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [fecha_modificacion] datetime2(0) NULL,
        CONSTRAINT [pk_producto] PRIMARY KEY ([id]),
        CONSTRAINT [ck_producto_origen] CHECK ([origen] IN ('LATGROUP', 'ARCHIVO', 'SBI')),
        CONSTRAINT [ck_producto_stock_maximo] CHECK ([stock_maximo] IS NULL OR [stock_maximo] >= [stock_minimo]),
        CONSTRAINT [ck_producto_stock_minimo] CHECK ([stock_minimo] >= 0),
        CONSTRAINT [fk_producto_categoria_id_categoria] FOREIGN KEY ([id_categoria]) REFERENCES [inv].[categoria] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [fk_producto_laboratorio_id_laboratorio] FOREIGN KEY ([id_laboratorio]) REFERENCES [inv].[laboratorio] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [fk_producto_proveedor_id_proveedor] FOREIGN KEY ([id_proveedor]) REFERENCES [inv].[proveedor] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [fk_producto_unidad_medida_id_unidad_medida] FOREIGN KEY ([id_unidad_medida]) REFERENCES [inv].[unidad_medida] ([id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [etl].[carga] (
        [id] int NOT NULL IDENTITY,
        [tipo] varchar(20) NOT NULL,
        [origen] nvarchar(255) NOT NULL,
        [simulada] bit NOT NULL,
        [fecha_inicio] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [fecha_fin] datetime2(0) NULL,
        [id_usuario] int NULL,
        [usuario_sistema] nvarchar(100) NULL,
        [filas_leidas] int NOT NULL,
        [filas_insertadas] int NOT NULL,
        [filas_actualizadas] int NOT NULL,
        [filas_rechazadas] int NOT NULL,
        [advertencias] int NOT NULL,
        [porcentaje_rechazo] decimal(5,2) NOT NULL,
        [productos_fuente] int NULL,
        [estado] varchar(15) NOT NULL,
        [mensaje] nvarchar(1000) NULL,
        CONSTRAINT [pk_carga] PRIMARY KEY ([id]),
        CONSTRAINT [ck_carga_estado] CHECK ([estado] IN ('En proceso', 'Completada', 'Fallida', 'Simulada')),
        CONSTRAINT [ck_carga_tipo] CHECK ([tipo] IN ('MIGRACION_COMPLETA', 'SINCRONIZACION', 'ARCHIVO')),
        CONSTRAINT [fk_carga_usuario_id_usuario] FOREIGN KEY ([id_usuario]) REFERENCES [seg].[usuario] ([id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [inv].[conteo] (
        [id] int NOT NULL IDENTITY,
        [fecha_conteo] date NOT NULL,
        [id_almacen] int NOT NULL,
        [estado] varchar(10) NOT NULL,
        [observacion] nvarchar(300) NULL,
        [id_usuario_responsable] int NOT NULL,
        [fecha_apertura] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [fecha_cierre] datetime2(0) NULL,
        [id_usuario_cierre] int NULL,
        CONSTRAINT [pk_conteo] PRIMARY KEY ([id]),
        CONSTRAINT [ck_conteo_estado] CHECK ([estado] IN ('Abierto', 'Cerrado')),
        CONSTRAINT [fk_conteo_almacen_id_almacen] FOREIGN KEY ([id_almacen]) REFERENCES [inv].[almacen] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [fk_conteo_usuario_id_usuario_cierre] FOREIGN KEY ([id_usuario_cierre]) REFERENCES [seg].[usuario] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [fk_conteo_usuario_id_usuario_responsable] FOREIGN KEY ([id_usuario_responsable]) REFERENCES [seg].[usuario] ([id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [seg].[usuario_claim] (
        [id] int NOT NULL IDENTITY,
        [user_id] int NOT NULL,
        [claim_type] nvarchar(max) NULL,
        [claim_value] nvarchar(max) NULL,
        CONSTRAINT [pk_usuario_claim] PRIMARY KEY ([id]),
        CONSTRAINT [fk_usuario_claim_usuario_user_id] FOREIGN KEY ([user_id]) REFERENCES [seg].[usuario] ([id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [seg].[usuario_login] (
        [login_provider] nvarchar(450) NOT NULL,
        [provider_key] nvarchar(450) NOT NULL,
        [provider_display_name] nvarchar(max) NULL,
        [user_id] int NOT NULL,
        CONSTRAINT [pk_usuario_login] PRIMARY KEY ([login_provider], [provider_key]),
        CONSTRAINT [fk_usuario_login_usuario_user_id] FOREIGN KEY ([user_id]) REFERENCES [seg].[usuario] ([id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [seg].[usuario_rol] (
        [user_id] int NOT NULL,
        [role_id] int NOT NULL,
        CONSTRAINT [pk_usuario_rol] PRIMARY KEY ([user_id], [role_id]),
        CONSTRAINT [fk_usuario_rol_rol_role_id] FOREIGN KEY ([role_id]) REFERENCES [seg].[rol] ([id]) ON DELETE CASCADE,
        CONSTRAINT [fk_usuario_rol_usuario_user_id] FOREIGN KEY ([user_id]) REFERENCES [seg].[usuario] ([id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [seg].[usuario_token] (
        [user_id] int NOT NULL,
        [login_provider] nvarchar(450) NOT NULL,
        [name] nvarchar(450) NOT NULL,
        [value] nvarchar(max) NULL,
        CONSTRAINT [pk_usuario_token] PRIMARY KEY ([user_id], [login_provider], [name]),
        CONSTRAINT [fk_usuario_token_usuario_user_id] FOREIGN KEY ([user_id]) REFERENCES [seg].[usuario] ([id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [inv].[lote] (
        [id] int NOT NULL IDENTITY,
        [id_producto] int NOT NULL,
        [numero_lote] nvarchar(50) NOT NULL,
        [fecha_fabricacion] date NULL,
        [fecha_vencimiento] date NULL,
        [id_proveedor] int NULL,
        [costo_unitario] decimal(18,4) NOT NULL,
        [estado] varchar(10) NOT NULL,
        [motivo_anulacion] nvarchar(300) NULL,
        [modificado_en_sbi] bit NOT NULL,
        [version] rowversion NOT NULL,
        [origen] varchar(10) NOT NULL,
        [id_origen] nvarchar(50) NULL,
        [fecha_creacion] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [fecha_modificacion] datetime2(0) NULL,
        CONSTRAINT [pk_lote] PRIMARY KEY ([id]),
        CONSTRAINT [ck_lote_costo] CHECK ([costo_unitario] >= 0),
        CONSTRAINT [ck_lote_estado] CHECK ([estado] IN ('Activo', 'Anulado')),
        CONSTRAINT [ck_lote_origen] CHECK ([origen] IN ('LATGROUP', 'ARCHIVO', 'SBI')),
        CONSTRAINT [ck_lote_vencimiento] CHECK ([fecha_vencimiento] IS NULL OR [fecha_fabricacion] IS NULL OR [fecha_vencimiento] >= [fecha_fabricacion]),
        CONSTRAINT [fk_lote_producto_id_producto] FOREIGN KEY ([id_producto]) REFERENCES [inv].[producto] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [fk_lote_proveedor_id_proveedor] FOREIGN KEY ([id_proveedor]) REFERENCES [inv].[proveedor] ([id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [dw].[corte] (
        [id_corte] int NOT NULL IDENTITY,
        [fecha_hora] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [id_fecha] int NOT NULL,
        [id_carga] int NULL,
        [origen] varchar(10) NOT NULL,
        [usuario] nvarchar(100) NULL,
        CONSTRAINT [pk_corte] PRIMARY KEY ([id_corte]),
        CONSTRAINT [ck_corte_origen] CHECK ([origen] IN ('Carga', 'Manual', 'Programado')),
        CONSTRAINT [fk_corte_carga_id_carga] FOREIGN KEY ([id_carga]) REFERENCES [etl].[carga] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [fk_corte_dim_tiempo_id_fecha] FOREIGN KEY ([id_fecha]) REFERENCES [dw].[dim_tiempo] ([id_fecha]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [etl].[diferencia] (
        [id] bigint NOT NULL IDENTITY,
        [id_carga] int NOT NULL,
        [entidad] nvarchar(30) NOT NULL,
        [id_registro] nvarchar(50) NOT NULL,
        [campo] nvarchar(60) NOT NULL,
        [valor_sbi] nvarchar(200) NULL,
        [valor_fuente] nvarchar(200) NULL,
        CONSTRAINT [pk_diferencia] PRIMARY KEY ([id]),
        CONSTRAINT [fk_diferencia_carga_id_carga] FOREIGN KEY ([id_carga]) REFERENCES [etl].[carga] ([id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [etl].[rechazo] (
        [id] bigint NOT NULL IDENTITY,
        [id_carga] int NOT NULL,
        [entidad] nvarchar(30) NOT NULL,
        [fila] int NOT NULL,
        [clave_origen] nvarchar(100) NULL,
        [severidad] varchar(12) NOT NULL,
        [motivo] nvarchar(300) NOT NULL,
        [valor] nvarchar(200) NULL,
        CONSTRAINT [pk_rechazo] PRIMARY KEY ([id]),
        CONSTRAINT [ck_rechazo_severidad] CHECK ([severidad] IN ('Rechazo', 'Advertencia')),
        CONSTRAINT [fk_rechazo_carga_id_carga] FOREIGN KEY ([id_carga]) REFERENCES [etl].[carga] ([id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [inv].[conteo_detalle] (
        [id] int NOT NULL IDENTITY,
        [id_conteo] int NOT NULL,
        [id_lote] int NOT NULL,
        [stock_sistema] decimal(18,2) NOT NULL,
        [cantidad_contada] decimal(18,2) NULL,
        [diferencia] AS [cantidad_contada] - [stock_sistema] PERSISTED,
        [observacion] nvarchar(200) NULL,
        CONSTRAINT [pk_conteo_detalle] PRIMARY KEY ([id]),
        CONSTRAINT [ck_conteo_detalle_cantidad] CHECK ([cantidad_contada] IS NULL OR [cantidad_contada] >= 0),
        CONSTRAINT [fk_conteo_detalle_conteo_id_conteo] FOREIGN KEY ([id_conteo]) REFERENCES [inv].[conteo] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [fk_conteo_detalle_lote_id_lote] FOREIGN KEY ([id_lote]) REFERENCES [inv].[lote] ([id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [inv].[movimiento] (
        [id] bigint NOT NULL IDENTITY,
        [fecha_hora] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [id_lote] int NOT NULL,
        [id_almacen] int NOT NULL,
        [tipo] varchar(20) NOT NULL,
        [cantidad] decimal(18,2) NOT NULL,
        [stock_anterior] decimal(18,2) NULL,
        [stock_nuevo] decimal(18,2) NULL,
        [motivo] nvarchar(300) NULL,
        [documento_referencia] nvarchar(50) NULL,
        [id_carga] int NULL,
        [id_usuario] int NULL,
        [origen] varchar(10) NOT NULL,
        [id_origen] nvarchar(50) NULL,
        CONSTRAINT [pk_movimiento] PRIMARY KEY ([id]),
        CONSTRAINT [ck_movimiento_cantidad] CHECK ([cantidad] > 0),
        CONSTRAINT [ck_movimiento_origen] CHECK ([origen] IN ('LATGROUP', 'ARCHIVO', 'SBI')),
        CONSTRAINT [ck_movimiento_tipo] CHECK ([tipo] IN ('INGRESO', 'SALIDA', 'AJUSTE_POSITIVO', 'AJUSTE_NEGATIVO', 'SINCRONIZACION')),
        CONSTRAINT [fk_movimiento_almacen_id_almacen] FOREIGN KEY ([id_almacen]) REFERENCES [inv].[almacen] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [fk_movimiento_carga_id_carga] FOREIGN KEY ([id_carga]) REFERENCES [etl].[carga] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [fk_movimiento_lote_id_lote] FOREIGN KEY ([id_lote]) REFERENCES [inv].[lote] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [fk_movimiento_usuario_id_usuario] FOREIGN KEY ([id_usuario]) REFERENCES [seg].[usuario] ([id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [inv].[stock] (
        [id] int NOT NULL IDENTITY,
        [id_lote] int NOT NULL,
        [id_almacen] int NOT NULL,
        [cantidad] decimal(18,2) NOT NULL,
        [fecha_actualizacion] datetime2(0) NOT NULL DEFAULT (SYSDATETIME()),
        [origen] varchar(10) NOT NULL,
        [version] rowversion NOT NULL,
        CONSTRAINT [pk_stock] PRIMARY KEY ([id]),
        CONSTRAINT [ck_stock_cantidad] CHECK ([cantidad] >= 0),
        CONSTRAINT [ck_stock_origen] CHECK ([origen] IN ('LATGROUP', 'ARCHIVO', 'SBI')),
        CONSTRAINT [fk_stock_almacen_id_almacen] FOREIGN KEY ([id_almacen]) REFERENCES [inv].[almacen] ([id]) ON DELETE NO ACTION,
        CONSTRAINT [fk_stock_lote_id_lote] FOREIGN KEY ([id_lote]) REFERENCES [inv].[lote] ([id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE TABLE [dw].[hecho_inventario] (
        [id] bigint NOT NULL IDENTITY,
        [id_corte] int NOT NULL,
        [id_fecha] int NOT NULL,
        [id_producto] int NOT NULL,
        [id_almacen] int NOT NULL,
        [id_proveedor] int NULL,
        [numero_lote] nvarchar(50) NOT NULL,
        [fecha_vencimiento] date NULL,
        [estado_vencimiento] nvarchar(15) NOT NULL,
        [cantidad] decimal(18,2) NOT NULL,
        [cantidad_disponible] decimal(18,2) NOT NULL,
        [stock_minimo] decimal(18,2) NOT NULL,
        [stock_maximo] decimal(18,2) NULL,
        [costo_unitario] decimal(18,4) NOT NULL,
        [valor] decimal(18,2) NOT NULL,
        CONSTRAINT [pk_hecho_inventario] PRIMARY KEY ([id]),
        CONSTRAINT [fk_hecho_inventario_corte_id_corte] FOREIGN KEY ([id_corte]) REFERENCES [dw].[corte] ([id_corte]) ON DELETE NO ACTION,
        CONSTRAINT [fk_hecho_inventario_dim_almacen_id_almacen] FOREIGN KEY ([id_almacen]) REFERENCES [dw].[dim_almacen] ([id_almacen]) ON DELETE NO ACTION,
        CONSTRAINT [fk_hecho_inventario_dim_producto_id_producto] FOREIGN KEY ([id_producto]) REFERENCES [dw].[dim_producto] ([id_producto]) ON DELETE NO ACTION,
        CONSTRAINT [fk_hecho_inventario_dim_proveedor_id_proveedor] FOREIGN KEY ([id_proveedor]) REFERENCES [dw].[dim_proveedor] ([id_proveedor]) ON DELETE NO ACTION,
        CONSTRAINT [fk_hecho_inventario_dim_tiempo_id_fecha] FOREIGN KEY ([id_fecha]) REFERENCES [dw].[dim_tiempo] ([id_fecha]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [ux_almacen_codigo] ON [inv].[almacen] ([codigo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [ux_almacen_nombre] ON [inv].[almacen] ([nombre]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [ux_almacen_origen_id_origen] ON [inv].[almacen] ([origen], [id_origen]) WHERE [id_origen] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_auditoria_entidad_id_registro] ON [seg].[auditoria] ([entidad], [id_registro]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_auditoria_fecha_hora] ON [seg].[auditoria] ([fecha_hora]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_carga_fecha_inicio] ON [etl].[carga] ([fecha_inicio]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_carga_id_usuario] ON [etl].[carga] ([id_usuario]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [ux_categoria_nombre] ON [inv].[categoria] ([nombre]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [ux_categoria_origen_id_origen] ON [inv].[categoria] ([origen], [id_origen]) WHERE [id_origen] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_consulta_codigo_reporte_fecha_hora] ON [rpt].[consulta] ([codigo_reporte], [fecha_hora]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_conteo_id_almacen_fecha_conteo] ON [inv].[conteo] ([id_almacen], [fecha_conteo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_conteo_id_usuario_cierre] ON [inv].[conteo] ([id_usuario_cierre]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_conteo_id_usuario_responsable] ON [inv].[conteo] ([id_usuario_responsable]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_conteo_detalle_id_lote] ON [inv].[conteo_detalle] ([id_lote]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [ux_conteo_detalle_id_conteo_id_lote] ON [inv].[conteo_detalle] ([id_conteo], [id_lote]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_corte_id_carga] ON [dw].[corte] ([id_carga]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_corte_id_fecha] ON [dw].[corte] ([id_fecha]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_diferencia_id_carga] ON [etl].[diferencia] ([id_carga]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [ux_dim_tiempo_fecha] ON [dw].[dim_tiempo] ([fecha]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_hecho_conteo_id_almacen] ON [dw].[hecho_conteo] ([id_almacen]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_hecho_conteo_id_conteo] ON [dw].[hecho_conteo] ([id_conteo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_hecho_conteo_id_fecha] ON [dw].[hecho_conteo] ([id_fecha]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_hecho_conteo_id_producto] ON [dw].[hecho_conteo] ([id_producto]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_hecho_inventario_id_almacen] ON [dw].[hecho_inventario] ([id_almacen]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_hecho_inventario_id_corte] ON [dw].[hecho_inventario] ([id_corte]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_hecho_inventario_id_fecha] ON [dw].[hecho_inventario] ([id_fecha]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_hecho_inventario_id_producto_id_corte] ON [dw].[hecho_inventario] ([id_producto], [id_corte]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_hecho_inventario_id_proveedor] ON [dw].[hecho_inventario] ([id_proveedor]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [ux_laboratorio_nombre] ON [inv].[laboratorio] ([nombre]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [ux_laboratorio_origen_id_origen] ON [inv].[laboratorio] ([origen], [id_origen]) WHERE [id_origen] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_lote_fecha_vencimiento] ON [inv].[lote] ([fecha_vencimiento]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_lote_id_proveedor] ON [inv].[lote] ([id_proveedor]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [ux_lote_id_producto_numero_lote] ON [inv].[lote] ([id_producto], [numero_lote]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [ux_lote_origen_id_origen] ON [inv].[lote] ([origen], [id_origen]) WHERE [id_origen] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_movimiento_fecha_hora] ON [inv].[movimiento] ([fecha_hora]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_movimiento_id_almacen] ON [inv].[movimiento] ([id_almacen]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_movimiento_id_carga] ON [inv].[movimiento] ([id_carga]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_movimiento_id_lote_fecha_hora] ON [inv].[movimiento] ([id_lote], [fecha_hora]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_movimiento_id_usuario] ON [inv].[movimiento] ([id_usuario]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [ux_movimiento_origen_id_origen] ON [inv].[movimiento] ([origen], [id_origen]) WHERE [id_origen] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_producto_id_categoria] ON [inv].[producto] ([id_categoria]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_producto_id_laboratorio] ON [inv].[producto] ([id_laboratorio]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_producto_id_proveedor] ON [inv].[producto] ([id_proveedor]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_producto_id_unidad_medida] ON [inv].[producto] ([id_unidad_medida]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_producto_nombre] ON [inv].[producto] ([nombre]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [ux_producto_codigo] ON [inv].[producto] ([codigo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [ux_producto_origen_id_origen] ON [inv].[producto] ([origen], [id_origen]) WHERE [id_origen] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [ux_proveedor_origen_id_origen] ON [inv].[proveedor] ([origen], [id_origen]) WHERE [id_origen] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [ux_proveedor_ruc] ON [inv].[proveedor] ([ruc]) WHERE [ruc] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_rechazo_id_carga] ON [etl].[rechazo] ([id_carga]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [ux_reporte_codigo] ON [rpt].[reporte] ([codigo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [ux_rol_normalized_name] ON [seg].[rol] ([normalized_name]) WHERE [normalized_name] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_rol_claim_role_id_claim_type_claim_value] ON [seg].[rol_claim] ([role_id], [claim_type], [claim_value]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_stg_almacen_id_carga_clave_origen] ON [etl].[stg_almacen] ([id_carga], [clave_origen]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_stg_categoria_id_carga_clave_origen] ON [etl].[stg_categoria] ([id_carga], [clave_origen]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_stg_inventario_id_carga_clave_origen] ON [etl].[stg_inventario] ([id_carga], [clave_origen]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_stg_laboratorio_id_carga_clave_origen] ON [etl].[stg_laboratorio] ([id_carga], [clave_origen]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_stg_lote_id_carga_clave_origen] ON [etl].[stg_lote] ([id_carga], [clave_origen]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_stg_movimiento_id_carga_clave_origen] ON [etl].[stg_movimiento] ([id_carga], [clave_origen]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_stg_producto_id_carga_clave_origen] ON [etl].[stg_producto] ([id_carga], [clave_origen]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_stg_proveedor_id_carga_clave_origen] ON [etl].[stg_proveedor] ([id_carga], [clave_origen]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_stg_stock_id_carga_clave_origen] ON [etl].[stg_stock] ([id_carga], [clave_origen]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_stg_unidad_medida_id_carga_clave_origen] ON [etl].[stg_unidad_medida] ([id_carga], [clave_origen]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_stock_id_almacen] ON [inv].[stock] ([id_almacen]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [ux_stock_id_lote_id_almacen] ON [inv].[stock] ([id_lote], [id_almacen]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE UNIQUE INDEX [ux_unidad_medida_codigo] ON [inv].[unidad_medida] ([codigo]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [ux_unidad_medida_origen_id_origen] ON [inv].[unidad_medida] ([origen], [id_origen]) WHERE [id_origen] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_usuario_estado] ON [seg].[usuario] ([estado]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_usuario_id_aprobado_por] ON [seg].[usuario] ([id_aprobado_por]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [ux_usuario_normalized_email] ON [seg].[usuario] ([normalized_email]) WHERE [normalized_email] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [ux_usuario_normalized_user_name] ON [seg].[usuario] ([normalized_user_name]) WHERE [normalized_user_name] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_usuario_claim_user_id] ON [seg].[usuario_claim] ([user_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_usuario_login_user_id] ON [seg].[usuario_login] ([user_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    CREATE INDEX [ix_usuario_rol_role_id] ON [seg].[usuario_rol] ([role_id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'-- =====================================================================================
    -- SBI-PE · 010 · Vistas y funciones del esquema inv (datos vigentes)
    -- =====================================================================================
    -- inv.vw_stock_lote      una fila por registro de stock de un lote activo (lote × almacén)
    -- inv.fn_stock_producto  una fila por producto activo; @id_almacen NULL = todos los almacenes
    -- inv.vw_stock_producto  inv.fn_stock_producto(NULL)
    --
    -- Reglas (REQUISITOS §7.2 y §7.4, DD26, DD31):
    --   * stock total      = suma de los lotes activos
    --   * stock disponible = sin lotes vencidos y solo en almacenes activos que cuentan como disponibles
    --   * estado           = Sin stock (<= 0) · Bajo mínimo (< mínimo) · Sobreinventario (> máximo
    --                        definido) · Normal. Idéntico a SBI.Dominio.Reglas.ReglasStock.Estado.
    --   * vencimiento      = Vencido (< hoy) · Por vencer (0 a DiasAlertaVencimiento días) · Vigente
    -- =====================================================================================

    CREATE OR ALTER VIEW inv.vw_stock_lote
    AS
    SELECT s.id                                  AS id_stock,
           l.id                                  AS id_lote,
           p.id                                  AS id_producto,
           p.codigo                              AS codigo_producto,
           p.nombre                              AS nombre_producto,
           p.activo                              AS producto_activo,
           p.id_categoria,
           c.nombre                              AS categoria,
           p.id_laboratorio,
           lab.nombre                            AS laboratorio,
           p.id_unidad_medida,
           u.codigo                              AS unidad_medida,
           COALESCE(l.id_proveedor, p.id_proveedor) AS id_proveedor,
           pr.razon_social                       AS proveedor,
           a.id                                  AS id_almacen,
           a.codigo                              AS codigo_almacen,
           a.nombre                              AS almacen,
           a.tipo                                AS tipo_almacen,
           CAST(CASE WHEN a.activo = 1 AND a.cuenta_disponible = 1 THEN 1 ELSE 0 END AS bit) AS almacen_disponible,
           l.numero_lote,
           l.fecha_fabricacion,
           l.fecha_vencimiento,
           DATEDIFF(DAY, h.hoy, l.fecha_vencimiento) AS dias_restantes,
           CAST(CASE WHEN l.fecha_vencimiento IS NULL THEN N''Vigente''
                     WHEN l.fecha_vencimiento < h.hoy THEN N''Vencido''
                     WHEN DATEDIFF(DAY, h.hoy, l.fecha_vencimiento) <= h.horizonte THEN N''Por vencer''
                     ELSE N''Vigente'' END AS nvarchar(15)) AS estado_vencimiento,
           s.cantidad,
           CAST(CASE WHEN (l.fecha_vencimiento IS NULL OR l.fecha_vencimiento >= h.hoy)
                      AND a.activo = 1 AND a.cuenta_disponible = 1
                     THEN s.cantidad ELSE 0 END AS decimal(18, 2)) AS cantidad_disponible,
           l.costo_unitario,
           CAST(s.cantidad * l.costo_unitario AS decimal(18, 2)) AS valor,
           l.origen,
           s.fecha_actualizacion
    FROM inv.stock s
    JOIN inv.lote l           ON l.id = s.id_lote AND l.estado = ''Activo''
    JOIN inv.producto p       ON p.id = l.id_producto
    JOIN inv.categoria c      ON c.id = p.id_categoria
    JOIN inv.unidad_medida u  ON u.id = p.id_unidad_medida
    JOIN inv.almacen a        ON a.id = s.id_almacen
    LEFT JOIN inv.laboratorio lab ON lab.id = p.id_laboratorio
    LEFT JOIN inv.proveedor pr    ON pr.id = COALESCE(l.id_proveedor, p.id_proveedor)
    CROSS JOIN (SELECT CAST(GETDATE() AS date) AS hoy,
                       ISNULL((SELECT TRY_CAST(valor AS int) FROM seg.parametro WHERE clave = N''DiasAlertaVencimiento''), 90) AS horizonte) h;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'CREATE OR ALTER FUNCTION inv.fn_stock_producto(@id_almacen int)
    RETURNS TABLE
    AS
    RETURN
    SELECT p.id                                   AS id_producto,
           p.codigo,
           p.nombre,
           p.id_categoria,
           c.nombre                               AS categoria,
           p.id_laboratorio,
           lab.nombre                             AS laboratorio,
           p.id_unidad_medida,
           u.codigo                               AS unidad_medida,
           u.nombre                               AS nombre_unidad_medida,
           p.id_proveedor,
           pr.razon_social                        AS proveedor,
           p.presentacion,
           p.principio_activo,
           p.stock_minimo,
           p.stock_maximo,
           p.origen,
           CAST(ISNULL(x.stock_total, 0) AS decimal(18, 2))      AS stock_total,
           CAST(ISNULL(x.stock_disponible, 0) AS decimal(18, 2)) AS stock_disponible,
           CAST(ISNULL(x.valor_total, 0) AS decimal(18, 2))      AS valor_total,
           CAST(ISNULL(x.valor_disponible, 0) AS decimal(18, 2)) AS valor_disponible,
           CAST(CASE WHEN ISNULL(x.stock_disponible, 0) <= 0 THEN N''Sin stock''
                     WHEN x.stock_disponible < p.stock_minimo THEN N''Bajo mínimo''
                     WHEN p.stock_maximo IS NOT NULL AND x.stock_disponible > p.stock_maximo THEN N''Sobreinventario''
                     ELSE N''Normal'' END AS nvarchar(20)) AS estado,
           x.vence_primero,
           ISNULL(x.lotes, 0)                     AS lotes
    FROM inv.producto p
    JOIN inv.categoria c          ON c.id = p.id_categoria
    JOIN inv.unidad_medida u      ON u.id = p.id_unidad_medida
    LEFT JOIN inv.laboratorio lab ON lab.id = p.id_laboratorio
    LEFT JOIN inv.proveedor pr    ON pr.id = p.id_proveedor
    OUTER APPLY (
        SELECT SUM(v.cantidad)                                               AS stock_total,
               SUM(v.cantidad_disponible)                                    AS stock_disponible,
               SUM(v.valor)                                                  AS valor_total,
               SUM(CAST(v.cantidad_disponible * v.costo_unitario AS decimal(18, 2))) AS valor_disponible,
               MIN(CASE WHEN v.cantidad > 0 THEN v.fecha_vencimiento END)    AS vence_primero,
               COUNT(DISTINCT CASE WHEN v.cantidad > 0 THEN v.id_lote END)   AS lotes
        FROM inv.vw_stock_lote v
        WHERE v.id_producto = p.id
          AND (@id_almacen IS NULL OR v.id_almacen = @id_almacen)
    ) x
    WHERE p.activo = 1;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'CREATE OR ALTER VIEW inv.vw_stock_producto
    AS
    SELECT * FROM inv.fn_stock_producto(NULL);');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'-- =====================================================================================
    -- SBI-PE · 020 · Funciones auxiliares del esquema etl
    -- =====================================================================================

    -- Texto a decimal con las reglas del Sprint 1: se quitan espacios; si hay coma y punto, el último
    -- es el separador decimal; si solo hay coma, es el separador decimal. NULL si no es un número.
    CREATE OR ALTER FUNCTION etl.fn_a_decimal(@texto nvarchar(500))
    RETURNS decimal(18, 4)
    AS
    BEGIN
        DECLARE @t nvarchar(500) = REPLACE(LTRIM(RTRIM(@texto)), N'' '', N'''');
        IF @t IS NULL OR @t = N'''' RETURN NULL;

        DECLARE @coma int = LEN(@t) - CHARINDEX(N'','', REVERSE(@t)) + 1;
        DECLARE @punto int = LEN(@t) - CHARINDEX(N''.'', REVERSE(@t)) + 1;

        IF CHARINDEX(N'','', @t) > 0 AND CHARINDEX(N''.'', @t) > 0
            SET @t = CASE WHEN @coma > @punto THEN REPLACE(REPLACE(@t, N''.'', N''''), N'','', N''.'')
                          ELSE REPLACE(@t, N'','', N'''') END;
        ELSE
            SET @t = REPLACE(@t, N'','', N''.'');

        IF @t LIKE N''%[^0-9.+-]%'' RETURN NULL;
        RETURN TRY_CAST(@t AS decimal(18, 4));
    END');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'-- Texto a fecha: AAAA-MM-DD, DD/MM/AAAA, DD-MM-AAAA, AAAA/MM/DD o número de serie de Excel.
    CREATE OR ALTER FUNCTION etl.fn_a_fecha(@texto nvarchar(500))
    RETURNS date
    AS
    BEGIN
        DECLARE @t nvarchar(500) = LTRIM(RTRIM(@texto));
        IF @t IS NULL OR @t = N'''' RETURN NULL;

        IF @t NOT LIKE N''%[^0-9]%'' AND LEN(@t) BETWEEN 1 AND 6
        BEGIN
            DECLARE @serie int = TRY_CAST(@t AS int);
            -- Fecha de Excel: 1 = 01/01/1900, con el 29/02/1900 inexistente que Excel cuenta.
            IF @serie BETWEEN 1 AND 2958465
                RETURN DATEADD(DAY, @serie - 2, CAST(''1900-01-01'' AS date));
            RETURN NULL;
        END

        SET @t = LEFT(@t, 10);
        RETURN COALESCE(
            CASE WHEN @t LIKE N''[0-9][0-9][0-9][0-9]-[0-9][0-9]-[0-9][0-9]'' THEN TRY_CONVERT(date, @t, 23) END,
            CASE WHEN @t LIKE N''[0-9][0-9]/[0-9][0-9]/[0-9][0-9][0-9][0-9]'' THEN TRY_CONVERT(date, @t, 103) END,
            CASE WHEN @t LIKE N''[0-9][0-9]-[0-9][0-9]-[0-9][0-9][0-9][0-9]'' THEN TRY_CONVERT(date, @t, 105) END,
            CASE WHEN @t LIKE N''[0-9][0-9][0-9][0-9]/[0-9][0-9]/[0-9][0-9]'' THEN TRY_CONVERT(date, @t, 111) END);
    END');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'-- RUC completo (REQUISITOS §7.5): 11 dígitos, prefijo 10, 15, 16, 17 o 20 y dígito verificador.
    -- Idéntico a SBI.Dominio.Reglas.Ruc.EsValido.
    CREATE OR ALTER FUNCTION etl.fn_ruc_valido(@ruc nvarchar(50))
    RETURNS bit
    AS
    BEGIN
        IF @ruc IS NULL OR LEN(@ruc) <> 11 OR @ruc LIKE N''%[^0-9]%'' RETURN 0;
        IF LEFT(@ruc, 2) NOT IN (N''10'', N''15'', N''16'', N''17'', N''20'') RETURN 0;

        DECLARE @suma int =
              CAST(SUBSTRING(@ruc, 1, 1) AS int) * 5 + CAST(SUBSTRING(@ruc, 2, 1) AS int) * 4
            + CAST(SUBSTRING(@ruc, 3, 1) AS int) * 3 + CAST(SUBSTRING(@ruc, 4, 1) AS int) * 2
            + CAST(SUBSTRING(@ruc, 5, 1) AS int) * 7 + CAST(SUBSTRING(@ruc, 6, 1) AS int) * 6
            + CAST(SUBSTRING(@ruc, 7, 1) AS int) * 5 + CAST(SUBSTRING(@ruc, 8, 1) AS int) * 4
            + CAST(SUBSTRING(@ruc, 9, 1) AS int) * 3 + CAST(SUBSTRING(@ruc, 10, 1) AS int) * 2;
        DECLARE @digito int = 11 - @suma % 11;
        SET @digito = CASE @digito WHEN 10 THEN 0 WHEN 11 THEN 1 ELSE @digito END;
        RETURN CASE WHEN @digito = CAST(RIGHT(@ruc, 1) AS int) THEN 1 ELSE 0 END;
    END');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'-- Texto recortado y sin espacios dobles; NULL si queda vacío.
    CREATE OR ALTER FUNCTION etl.fn_limpiar(@texto nvarchar(500))
    RETURNS nvarchar(500)
    AS
    BEGIN
        DECLARE @t nvarchar(500) = LTRIM(RTRIM(REPLACE(REPLACE(REPLACE(@texto, NCHAR(9), N'' ''), NCHAR(13), N'' ''), NCHAR(10), N'' '')));
        WHILE CHARINDEX(N''  '', @t) > 0 SET @t = REPLACE(@t, N''  '', N'' '');
        RETURN NULLIF(@t, N'''');
    END');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'-- =====================================================================================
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
            THROW 50001, N''La carga indicada no existe.'', 1;

        DELETE FROM etl.rechazo WHERE id_carga = @id_carga;

        DECLARE @leidas int = 0, @rechazadas int = 0, @advertencias int = 0;
        -- Advertencias capturadas con OUTPUT (etl.rechazo tiene FK y CHECK, no admite OUTPUT INTO).
        DECLARE @adv TABLE (entidad varchar(30), fila int, clave_origen nvarchar(100), motivo nvarchar(300), valor nvarchar(200));

        IF @tipo = ''ARCHIVO''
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
                WHEN s.codigo_producto IS NULL THEN N''Campo obligatorio vacío: codigo_producto.''
                WHEN s.nombre_producto IS NULL THEN N''Campo obligatorio vacío: nombre_producto.''
                WHEN s.categoria IS NULL THEN N''Campo obligatorio vacío: categoria.''
                WHEN s.almacen IS NULL THEN N''Campo obligatorio vacío: almacen.''
                WHEN s.lote IS NULL THEN N''Campo obligatorio vacío: lote.''
                WHEN s.stock_actual IS NULL THEN N''Campo obligatorio vacío: stock_actual.''
                WHEN s.stock_minimo IS NULL THEN N''Campo obligatorio vacío: stock_minimo.''
                WHEN s.stock_maximo IS NULL THEN N''Campo obligatorio vacío: stock_maximo.''
                WHEN s.costo_unitario IS NULL THEN N''Campo obligatorio vacío: costo_unitario.''
                WHEN LEN(s.codigo_producto) > 50 THEN N''El código de producto supera los 50 caracteres.''
                WHEN LEN(s.lote) > 50 THEN N''El número de lote supera los 50 caracteres.''
                WHEN etl.fn_a_decimal(s.stock_actual) IS NULL THEN LEFT(CONCAT(N''Valor no numérico en stock_actual: «'', s.stock_actual, N''».''), 300)
                WHEN etl.fn_a_decimal(s.stock_actual) < 0 THEN N''Valor negativo en stock_actual.''
                WHEN etl.fn_a_decimal(s.stock_minimo) IS NULL THEN LEFT(CONCAT(N''Valor no numérico en stock_minimo: «'', s.stock_minimo, N''».''), 300)
                WHEN etl.fn_a_decimal(s.stock_minimo) < 0 THEN N''Valor negativo en stock_minimo.''
                WHEN etl.fn_a_decimal(s.stock_maximo) IS NULL THEN LEFT(CONCAT(N''Valor no numérico en stock_maximo: «'', s.stock_maximo, N''».''), 300)
                WHEN etl.fn_a_decimal(s.stock_maximo) < 0 THEN N''Valor negativo en stock_maximo.''
                WHEN etl.fn_a_decimal(s.costo_unitario) IS NULL THEN LEFT(CONCAT(N''Valor no numérico en costo_unitario: «'', s.costo_unitario, N''».''), 300)
                WHEN etl.fn_a_decimal(s.costo_unitario) < 0 THEN N''Valor negativo en costo_unitario.''
                WHEN etl.fn_a_decimal(s.stock_minimo) > etl.fn_a_decimal(s.stock_maximo) THEN N''El stock mínimo es mayor que el stock máximo.''
                WHEN s.fecha_vencimiento IS NOT NULL AND etl.fn_a_fecha(s.fecha_vencimiento) IS NULL
                    THEN LEFT(CONCAT(N''Fecha de vencimiento inválida: «'', s.fecha_vencimiento, N''».''), 300)
                WHEN s.ruc_proveedor IS NOT NULL AND (LEN(s.ruc_proveedor) <> 11 OR s.ruc_proveedor LIKE N''%[^0-9]%'')
                    THEN N''El RUC del proveedor debe tener 11 dígitos.''
                WHEN EXISTS (SELECT 1 FROM inv.producto p WHERE p.codigo = s.codigo_producto AND p.origen = ''LATGROUP'')
                    THEN N''El producto se administra desde latgroup; actualízalo mediante la sincronización.''
                WHEN EXISTS (SELECT 1 FROM inv.producto p WHERE p.codigo = s.codigo_producto AND p.origen = ''SBI'')
                    THEN N''El producto fue registrado en el SBI; modifícalo desde el mantenimiento de productos.''
                WHEN EXISTS (SELECT 1 FROM inv.producto p JOIN inv.lote l ON l.id_producto = p.id
                             WHERE p.codigo = s.codigo_producto AND l.numero_lote = s.lote AND l.origen <> ''ARCHIVO'')
                    THEN LEFT(CONCAT(N''El lote «'', s.lote, N''» fue registrado en el SBI; no se modifica.''), 300)
                END
            FROM etl.stg_inventario s
            WHERE s.id_carga = @id_carga;

            WITH d AS (
                SELECT motivo_rechazo,
                       ROW_NUMBER() OVER (PARTITION BY codigo_producto, lote, almacen ORDER BY fila) AS n
                FROM etl.stg_inventario
                WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
            UPDATE d SET motivo_rechazo = N''Fila duplicada: mismo producto, lote y almacén.'' WHERE n > 1;

            INSERT etl.rechazo (id_carga, entidad, fila, clave_origen, severidad, motivo)
            SELECT @id_carga, ''inventario'', fila, LEFT(codigo_producto, 100), ''Rechazo'', motivo_rechazo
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
                WHEN nombre IS NULL THEN N''Campo obligatorio vacío: nombre.''
                WHEN LEN(nombre) > 100 THEN N''El nombre de la categoría supera los 100 caracteres.'' END
            WHERE id_carga = @id_carga;

            WITH d AS (SELECT motivo_rechazo, ROW_NUMBER() OVER (PARTITION BY nombre ORDER BY fila) AS n
                       FROM etl.stg_categoria WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
            UPDATE d SET motivo_rechazo = N''Fila duplicada: mismo nombre de categoría.'' WHERE n > 1;

            -- ---------------------------------------------------------------- laboratorio
            UPDATE etl.stg_laboratorio
            SET motivo_rechazo = NULL, nombre = etl.fn_limpiar(nombre), clave_origen = etl.fn_limpiar(clave_origen)
            WHERE id_carga = @id_carga;

            UPDATE etl.stg_laboratorio
            SET motivo_rechazo = CASE
                WHEN nombre IS NULL THEN N''Campo obligatorio vacío: nombre.''
                WHEN LEN(nombre) > 150 THEN N''El nombre del laboratorio supera los 150 caracteres.'' END
            WHERE id_carga = @id_carga;

            WITH d AS (SELECT motivo_rechazo, ROW_NUMBER() OVER (PARTITION BY nombre ORDER BY fila) AS n
                       FROM etl.stg_laboratorio WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
            UPDATE d SET motivo_rechazo = N''Fila duplicada: mismo nombre de laboratorio.'' WHERE n > 1;

            -- ---------------------------------------------------------------- unidad de medida
            UPDATE etl.stg_unidad_medida
            SET motivo_rechazo = NULL, codigo = UPPER(etl.fn_limpiar(codigo)), nombre = etl.fn_limpiar(nombre),
                clave_origen = etl.fn_limpiar(clave_origen)
            WHERE id_carga = @id_carga;

            UPDATE etl.stg_unidad_medida
            SET motivo_rechazo = CASE
                WHEN codigo IS NULL THEN N''Campo obligatorio vacío: codigo.''
                WHEN nombre IS NULL THEN N''Campo obligatorio vacío: nombre.''
                WHEN LEN(codigo) > 10 THEN N''El código de la unidad supera los 10 caracteres.''
                WHEN LEN(nombre) > 50 THEN N''El nombre de la unidad supera los 50 caracteres.'' END
            WHERE id_carga = @id_carga;

            WITH d AS (SELECT motivo_rechazo, ROW_NUMBER() OVER (PARTITION BY codigo ORDER BY fila) AS n
                       FROM etl.stg_unidad_medida WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
            UPDATE d SET motivo_rechazo = N''Fila duplicada: mismo código de unidad.'' WHERE n > 1;

            -- ---------------------------------------------------------------- proveedor
            UPDATE etl.stg_proveedor
            SET motivo_rechazo = NULL, ruc = etl.fn_limpiar(ruc), razon_social = LEFT(etl.fn_limpiar(razon_social), 200),
                clave_origen = etl.fn_limpiar(clave_origen)
            WHERE id_carga = @id_carga;

            UPDATE etl.stg_proveedor
            SET motivo_rechazo = CASE WHEN razon_social IS NULL THEN N''Campo obligatorio vacío: razon_social.'' END
            WHERE id_carga = @id_carga;

            -- RUC inválido en latgroup: se migra sin RUC con advertencia (no cuenta para el umbral).
            INSERT etl.rechazo (id_carga, entidad, fila, clave_origen, severidad, motivo, valor)
            SELECT @id_carga, ''proveedor'', fila, clave_origen, ''Advertencia'',
                   N''RUC con longitud o dígito verificador inválido: el proveedor se migra sin RUC.'', LEFT(ruc, 200)
            FROM etl.stg_proveedor
            WHERE id_carga = @id_carga AND motivo_rechazo IS NULL AND ruc IS NOT NULL AND etl.fn_ruc_valido(ruc) = 0;

            UPDATE etl.stg_proveedor SET ruc = NULL
            WHERE id_carga = @id_carga AND ruc IS NOT NULL AND etl.fn_ruc_valido(ruc) = 0;

            WITH d AS (SELECT ruc, fila, clave_origen, ROW_NUMBER() OVER (PARTITION BY ruc ORDER BY fila) AS n
                       FROM etl.stg_proveedor WHERE id_carga = @id_carga AND motivo_rechazo IS NULL AND ruc IS NOT NULL)
            UPDATE d SET ruc = NULL
            OUTPUT ''proveedor'', inserted.fila, inserted.clave_origen,
                   N''RUC repetido en la carga: el proveedor se migra sin RUC.'', LEFT(deleted.ruc, 200)
            INTO @adv (entidad, fila, clave_origen, motivo, valor)
            WHERE n > 1;

            -- ---------------------------------------------------------------- almacén
            UPDATE etl.stg_almacen
            SET motivo_rechazo = NULL, codigo = UPPER(etl.fn_limpiar(codigo)), nombre = etl.fn_limpiar(nombre),
                tipo = UPPER(etl.fn_limpiar(tipo)), clave_origen = etl.fn_limpiar(clave_origen)
            WHERE id_carga = @id_carga;

            UPDATE etl.stg_almacen
            SET motivo_rechazo = CASE
                WHEN codigo IS NULL THEN N''Campo obligatorio vacío: codigo.''
                WHEN nombre IS NULL THEN N''Campo obligatorio vacío: nombre.''
                WHEN LEN(codigo) > 20 THEN N''El código del almacén supera los 20 caracteres.''
                WHEN LEN(nombre) > 100 THEN N''El nombre del almacén supera los 100 caracteres.'' END
            WHERE id_carga = @id_carga;

            INSERT etl.rechazo (id_carga, entidad, fila, clave_origen, severidad, motivo, valor)
            SELECT @id_carga, ''almacen'', fila, clave_origen, ''Advertencia'', N''Tipo de almacén no reconocido: se registra como OTRO.'', LEFT(tipo, 200)
            FROM etl.stg_almacen
            WHERE id_carga = @id_carga AND motivo_rechazo IS NULL
              AND (tipo IS NULL OR tipo NOT IN (''APROBADOS'', ''CUARENTENA'', ''CONTRAMUESTRA'', ''DEVOLUCIONES'', ''BAJAS'', ''OTRO''));

            UPDATE etl.stg_almacen SET tipo = ''OTRO''
            WHERE id_carga = @id_carga AND (tipo IS NULL OR tipo NOT IN (''APROBADOS'', ''CUARENTENA'', ''CONTRAMUESTRA'', ''DEVOLUCIONES'', ''BAJAS'', ''OTRO''));

            WITH d AS (SELECT motivo_rechazo, ROW_NUMBER() OVER (PARTITION BY codigo ORDER BY fila) AS n
                       FROM etl.stg_almacen WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
            UPDATE d SET motivo_rechazo = N''Fila duplicada: mismo código de almacén.'' WHERE n > 1;

            WITH d AS (SELECT motivo_rechazo, ROW_NUMBER() OVER (PARTITION BY nombre ORDER BY fila) AS n
                       FROM etl.stg_almacen WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
            UPDATE d SET motivo_rechazo = N''Fila duplicada: mismo nombre de almacén.'' WHERE n > 1;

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
                WHEN s.codigo IS NULL THEN N''Campo obligatorio vacío: codigo.''
                WHEN s.nombre IS NULL THEN N''Campo obligatorio vacío: nombre.''
                WHEN s.clave_categoria IS NULL THEN N''Campo obligatorio vacío: categoria.''
                WHEN s.clave_unidad_medida IS NULL THEN N''Campo obligatorio vacío: unidad_medida.''
                WHEN s.stock_minimo IS NULL THEN N''Campo obligatorio vacío: stock_minimo.''
                WHEN LEN(s.codigo) > 50 THEN N''El código de producto supera los 50 caracteres.''
                WHEN LEN(s.nombre) > 200 THEN N''El nombre del producto supera los 200 caracteres.''
                WHEN NOT EXISTS (SELECT 1 FROM etl.stg_categoria c WHERE c.id_carga = s.id_carga AND c.clave_origen = s.clave_categoria AND c.motivo_rechazo IS NULL)
                    THEN LEFT(CONCAT(N''Categoría no válida o rechazada: «'', s.clave_categoria, N''».''), 300)
                WHEN NOT EXISTS (SELECT 1 FROM etl.stg_unidad_medida u WHERE u.id_carga = s.id_carga AND u.clave_origen = s.clave_unidad_medida AND u.motivo_rechazo IS NULL)
                    THEN LEFT(CONCAT(N''Unidad de medida no válida o rechazada: «'', s.clave_unidad_medida, N''».''), 300)
                WHEN etl.fn_a_decimal(s.stock_minimo) IS NULL THEN LEFT(CONCAT(N''Valor no numérico en stock_minimo: «'', s.stock_minimo, N''».''), 300)
                WHEN etl.fn_a_decimal(s.stock_minimo) < 0 THEN N''Valor negativo en stock_minimo.''
                WHEN s.stock_maximo IS NOT NULL AND etl.fn_a_decimal(s.stock_maximo) IS NULL
                    THEN LEFT(CONCAT(N''Valor no numérico en stock_maximo: «'', s.stock_maximo, N''».''), 300)
                WHEN etl.fn_a_decimal(s.stock_maximo) < 0 THEN N''Valor negativo en stock_maximo.''
                WHEN etl.fn_a_decimal(s.stock_minimo) > etl.fn_a_decimal(s.stock_maximo) THEN N''El stock mínimo es mayor que el stock máximo.''
                WHEN EXISTS (SELECT 1 FROM inv.producto p WHERE p.codigo = s.codigo AND p.origen = ''LATGROUP'' AND p.id_origen <> s.clave_origen)
                    THEN N''Fila duplicada: mismo código de producto.''
                WHEN EXISTS (SELECT 1 FROM inv.producto p WHERE p.codigo = s.codigo AND p.origen <> ''LATGROUP'')
                    THEN LEFT(CONCAT(N''Ya existe un producto con el código «'', s.codigo, N''» registrado con otro origen; no se modifica.''), 300)
                END
            FROM etl.stg_producto s
            WHERE s.id_carga = @id_carga;

            WITH d AS (SELECT motivo_rechazo, ROW_NUMBER() OVER (PARTITION BY codigo ORDER BY fila) AS n
                       FROM etl.stg_producto WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
            UPDATE d SET motivo_rechazo = N''Fila duplicada: mismo código de producto.'' WHERE n > 1;

            -- Laboratorio y proveedor son opcionales: si la clave no existe se quita con advertencia.
            UPDATE s SET clave_laboratorio = NULL
            OUTPUT ''producto'', inserted.fila, inserted.clave_origen,
                   N''Laboratorio no encontrado: el producto se registra sin laboratorio.'', LEFT(deleted.clave_laboratorio, 200)
            INTO @adv (entidad, fila, clave_origen, motivo, valor)
            FROM etl.stg_producto s
            WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL AND s.clave_laboratorio IS NOT NULL
              AND NOT EXISTS (SELECT 1 FROM etl.stg_laboratorio l WHERE l.id_carga = s.id_carga AND l.clave_origen = s.clave_laboratorio AND l.motivo_rechazo IS NULL);

            UPDATE s SET clave_proveedor = NULL
            OUTPUT ''producto'', inserted.fila, inserted.clave_origen,
                   N''Proveedor no encontrado: el producto se registra sin proveedor.'', LEFT(deleted.clave_proveedor, 200)
            INTO @adv (entidad, fila, clave_origen, motivo, valor)
            FROM etl.stg_producto s
            WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL AND s.clave_proveedor IS NOT NULL
              AND NOT EXISTS (SELECT 1 FROM etl.stg_proveedor p WHERE p.id_carga = s.id_carga AND p.clave_origen = s.clave_proveedor AND p.motivo_rechazo IS NULL);

            -- ---------------------------------------------------------------- lote
            UPDATE etl.stg_lote
            SET motivo_rechazo = NULL, clave_origen = etl.fn_limpiar(clave_origen), clave_producto = etl.fn_limpiar(clave_producto),
                numero_lote = etl.fn_limpiar(numero_lote), fecha_fabricacion = etl.fn_limpiar(fecha_fabricacion),
                fecha_vencimiento = etl.fn_limpiar(fecha_vencimiento), clave_proveedor = etl.fn_limpiar(clave_proveedor),
                costo_unitario = etl.fn_limpiar(costo_unitario), estado = ISNULL(etl.fn_limpiar(estado), N''Activo'')
            WHERE id_carga = @id_carga;

            UPDATE s
            SET motivo_rechazo = CASE
                WHEN NOT EXISTS (SELECT 1 FROM etl.stg_producto p WHERE p.id_carga = s.id_carga AND p.clave_origen = s.clave_producto AND p.motivo_rechazo IS NULL)
                    THEN LEFT(CONCAT(N''El producto del lote fue rechazado o no existe en la carga: «'', s.clave_producto, N''».''), 300)
                WHEN s.numero_lote IS NULL THEN N''Campo obligatorio vacío: lote.''
                WHEN LEN(s.numero_lote) > 50 THEN N''El número de lote supera los 50 caracteres.''
                WHEN s.fecha_vencimiento IS NOT NULL AND etl.fn_a_fecha(s.fecha_vencimiento) IS NULL
                    THEN LEFT(CONCAT(N''Fecha de vencimiento inválida: «'', s.fecha_vencimiento, N''».''), 300)
                WHEN s.fecha_fabricacion IS NOT NULL AND etl.fn_a_fecha(s.fecha_fabricacion) IS NULL
                    THEN LEFT(CONCAT(N''Fecha de fabricación inválida: «'', s.fecha_fabricacion, N''».''), 300)
                WHEN etl.fn_a_fecha(s.fecha_vencimiento) < etl.fn_a_fecha(s.fecha_fabricacion)
                    THEN N''La fecha de vencimiento es anterior a la de fabricación.''
                WHEN s.costo_unitario IS NOT NULL AND etl.fn_a_decimal(s.costo_unitario) IS NULL
                    THEN LEFT(CONCAT(N''Valor no numérico en costo_unitario: «'', s.costo_unitario, N''».''), 300)
                WHEN etl.fn_a_decimal(s.costo_unitario) < 0 THEN N''Valor negativo en costo_unitario.''
                WHEN s.estado NOT IN (N''Activo'', N''Anulado'') THEN LEFT(CONCAT(N''Estado de lote no válido: «'', s.estado, N''».''), 300)
                WHEN EXISTS (SELECT 1 FROM inv.lote l JOIN inv.producto p ON p.id = l.id_producto
                             WHERE p.origen = ''LATGROUP'' AND p.id_origen = s.clave_producto AND l.numero_lote = s.numero_lote
                               AND l.origen = ''LATGROUP'' AND l.id_origen <> s.clave_origen)
                    THEN N''Lote duplicado: mismo producto y número de lote.''
                WHEN EXISTS (SELECT 1 FROM inv.lote l JOIN inv.producto p ON p.id = l.id_producto
                             WHERE p.origen = ''LATGROUP'' AND p.id_origen = s.clave_producto AND l.numero_lote = s.numero_lote
                               AND l.origen <> ''LATGROUP'')
                    THEN LEFT(CONCAT(N''Ya existe el lote «'', s.numero_lote, N''» del producto con otro origen; no se modifica.''), 300)
                END
            FROM etl.stg_lote s
            WHERE s.id_carga = @id_carga;

            -- Dos lotes del mismo producto que coinciden al recortar espacios: se conserva el de menor id (DD35).
            WITH d AS (SELECT motivo_rechazo,
                              ROW_NUMBER() OVER (PARTITION BY clave_producto, numero_lote
                                                 ORDER BY TRY_CAST(clave_origen AS bigint), clave_origen, fila) AS n
                       FROM etl.stg_lote WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
            UPDATE d SET motivo_rechazo = N''Lote duplicado: mismo producto y número de lote.'' WHERE n > 1;

            -- Vencimiento de relleno (01/01/2050 o posterior): sin vencimiento, con advertencia (DD35).
            UPDATE etl.stg_lote SET fecha_vencimiento = NULL
            OUTPUT ''lote'', inserted.fila, inserted.clave_origen,
                   N''Vencimiento de relleno (01/01/2050 o posterior): se registra sin vencimiento.'', LEFT(deleted.fecha_vencimiento, 200)
            INTO @adv (entidad, fila, clave_origen, motivo, valor)
            WHERE id_carga = @id_carga AND motivo_rechazo IS NULL AND etl.fn_a_fecha(fecha_vencimiento) >= ''2050-01-01'';

            INSERT etl.rechazo (id_carga, entidad, fila, clave_origen, severidad, motivo)
            SELECT @id_carga, ''lote'', fila, clave_origen, ''Advertencia'', N''Lote sin fecha de vencimiento: se considera vigente.''
            FROM etl.stg_lote
            WHERE id_carga = @id_carga AND motivo_rechazo IS NULL AND fecha_vencimiento IS NULL;

            INSERT etl.rechazo (id_carga, entidad, fila, clave_origen, severidad, motivo)
            SELECT @id_carga, ''lote'', fila, clave_origen, ''Advertencia'', N''Lote sin costo unitario: se registra 0.''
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
                    THEN LEFT(CONCAT(N''El lote fue rechazado o no existe en la carga: «'', s.clave_lote, N''».''), 300)
                WHEN NOT EXISTS (SELECT 1 FROM etl.stg_almacen a WHERE a.id_carga = s.id_carga AND a.clave_origen = s.clave_almacen AND a.motivo_rechazo IS NULL)
                    THEN LEFT(CONCAT(N''El almacén fue rechazado o no existe en la carga: «'', s.clave_almacen, N''».''), 300)
                WHEN s.cantidad IS NULL THEN N''Campo obligatorio vacío: cantidad.''
                WHEN etl.fn_a_decimal(s.cantidad) IS NULL THEN LEFT(CONCAT(N''Valor no numérico en cantidad: «'', s.cantidad, N''».''), 300)
                WHEN etl.fn_a_decimal(s.cantidad) < 0 THEN N''Valor negativo en cantidad.''
                END
            FROM etl.stg_stock s
            WHERE s.id_carga = @id_carga;

            WITH d AS (SELECT motivo_rechazo, ROW_NUMBER() OVER (PARTITION BY clave_lote, clave_almacen ORDER BY fila) AS n
                       FROM etl.stg_stock WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
            UPDATE d SET motivo_rechazo = N''Fila duplicada: mismo lote y almacén.'' WHERE n > 1;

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
                    THEN LEFT(CONCAT(N''El lote fue rechazado o no existe en la carga: «'', s.clave_lote, N''».''), 300)
                WHEN NOT EXISTS (SELECT 1 FROM etl.stg_almacen a WHERE a.id_carga = s.id_carga AND a.clave_origen = s.clave_almacen AND a.motivo_rechazo IS NULL)
                    THEN LEFT(CONCAT(N''El almacén fue rechazado o no existe en la carga: «'', s.clave_almacen, N''».''), 300)
                WHEN etl.fn_a_fecha(s.fecha) IS NULL THEN LEFT(CONCAT(N''Fecha de movimiento inválida: «'', s.fecha, N''».''), 300)
                WHEN s.tipo IS NULL OR s.tipo NOT IN (''INGRESO'', ''SALIDA'') THEN LEFT(CONCAT(N''Tipo de movimiento no válido: «'', s.tipo, N''».''), 300)
                WHEN ISNULL(etl.fn_a_decimal(s.cantidad), 0) <= 0 THEN N''La cantidad del movimiento debe ser mayor que cero.''
                END
            FROM etl.stg_movimiento s
            WHERE s.id_carga = @id_carga;

            WITH d AS (SELECT motivo_rechazo, ROW_NUMBER() OVER (PARTITION BY clave_origen ORDER BY fila) AS n
                       FROM etl.stg_movimiento WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
            UPDATE d SET motivo_rechazo = N''Fila duplicada: mismo movimiento.'' WHERE n > 1;

            -- ---------------------------------------------------------------- registro de rechazos
            INSERT etl.rechazo (id_carga, entidad, fila, clave_origen, severidad, motivo)
            SELECT @id_carga, ''categoria'', fila, clave_origen, ''Rechazo'', motivo_rechazo FROM etl.stg_categoria WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL
            UNION ALL SELECT @id_carga, ''laboratorio'', fila, clave_origen, ''Rechazo'', motivo_rechazo FROM etl.stg_laboratorio WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL
            UNION ALL SELECT @id_carga, ''unidad_medida'', fila, clave_origen, ''Rechazo'', motivo_rechazo FROM etl.stg_unidad_medida WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL
            UNION ALL SELECT @id_carga, ''proveedor'', fila, clave_origen, ''Rechazo'', motivo_rechazo FROM etl.stg_proveedor WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL
            UNION ALL SELECT @id_carga, ''almacen'', fila, clave_origen, ''Rechazo'', motivo_rechazo FROM etl.stg_almacen WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL
            UNION ALL SELECT @id_carga, ''producto'', fila, clave_origen, ''Rechazo'', motivo_rechazo FROM etl.stg_producto WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL
            UNION ALL SELECT @id_carga, ''lote'', fila, clave_origen, ''Rechazo'', motivo_rechazo FROM etl.stg_lote WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL
            UNION ALL SELECT @id_carga, ''stock'', fila, clave_origen, ''Rechazo'', motivo_rechazo FROM etl.stg_stock WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL
            UNION ALL SELECT @id_carga, ''movimiento'', fila, clave_origen, ''Rechazo'', motivo_rechazo FROM etl.stg_movimiento WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL;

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
        SELECT @id_carga, entidad, fila, clave_origen, ''Advertencia'', motivo, valor FROM @adv;

        SET @advertencias = (SELECT COUNT(*) FROM etl.rechazo WHERE id_carga = @id_carga AND severidad = ''Advertencia'');

        DECLARE @porcentaje decimal(5, 2) =
            CASE WHEN ISNULL(@leidas, 0) = 0 THEN 0 ELSE CAST(ROUND(@rechazadas * 100.0 / @leidas, 2) AS decimal(5, 2)) END;

        UPDATE etl.carga
        SET filas_leidas = ISNULL(@leidas, 0), filas_rechazadas = ISNULL(@rechazadas, 0),
            advertencias = @advertencias, porcentaje_rechazo = @porcentaje
        WHERE id = @id_carga;

        SELECT ISNULL(@leidas, 0) AS filas_leidas, ISNULL(@rechazadas, 0) AS filas_rechazadas,
               @advertencias AS advertencias, @porcentaje AS porcentaje_rechazo;
    END');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'-- =====================================================================================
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

        IF NOT EXISTS (SELECT 1 FROM etl.carga WHERE id = @id_carga AND tipo = ''ARCHIVO'')
            THROW 50002, N''La carga indicada no existe o no es de tipo ARCHIVO.'', 1;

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
               LEFT(UPPER(ISNULL(s.unidad_medida, N''UND'')), 10)       AS unidad,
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
        SELECT @id_carga, MIN(fila), categoria, categoria, N''1'' FROM #filas GROUP BY categoria;

        INSERT etl.stg_laboratorio (id_carga, fila, clave_origen, nombre, activo)
        SELECT @id_carga, MIN(fila), laboratorio, laboratorio, N''1'' FROM #filas WHERE laboratorio IS NOT NULL GROUP BY laboratorio;

        INSERT etl.stg_unidad_medida (id_carga, fila, clave_origen, codigo, nombre, activo)
        SELECT @id_carga, MIN(fila), unidad, unidad, unidad, N''1'' FROM #filas GROUP BY unidad;

        INSERT etl.stg_proveedor (id_carga, fila, clave_origen, ruc, razon_social, activo)
        SELECT @id_carga, MIN(fila), LEFT(clave_proveedor, 100), MAX(ruc), MAX(proveedor), N''1''
        FROM #filas WHERE clave_proveedor IS NOT NULL GROUP BY clave_proveedor;

        -- Un almacén nuevo creado desde un archivo recibe el código ARC-<carga>-<n> y el tipo APROBADOS.
        INSERT etl.stg_almacen (id_carga, fila, clave_origen, codigo, nombre, tipo, activo)
        SELECT @id_carga, MIN(fila), almacen,
               LEFT(ISNULL((SELECT a.codigo FROM inv.almacen a WHERE a.nombre = f.almacen),
                           CONCAT(N''ARC-'', @id_carga, N''-'', ROW_NUMBER() OVER (ORDER BY MIN(fila)))), 20),
               almacen, N''APROBADOS'', N''1''
        FROM #filas f GROUP BY almacen;

        -- Producto: la primera fila de cada código define sus datos.
        INSERT etl.stg_producto (id_carga, fila, clave_origen, codigo, nombre, clave_categoria, clave_laboratorio,
                                 clave_unidad_medida, clave_proveedor, presentacion, stock_minimo, stock_maximo, activo)
        SELECT @id_carga, f.fila, f.codigo, f.codigo, f.nombre, f.categoria, f.laboratorio,
               f.unidad, LEFT(f.clave_proveedor, 100), f.presentacion, f.stock_minimo, f.stock_maximo, N''1''
        FROM (SELECT *, ROW_NUMBER() OVER (PARTITION BY codigo ORDER BY fila) AS n FROM #filas) f
        WHERE f.n = 1;

        INSERT etl.stg_lote (id_carga, fila, clave_origen, clave_producto, numero_lote, fecha_vencimiento,
                             clave_proveedor, costo_unitario, fuente_costo, estado)
        SELECT @id_carga, f.fila, LEFT(CONCAT(f.codigo, N''|'', f.lote), 100), f.codigo, f.lote, f.fecha_vencimiento,
               LEFT(f.clave_proveedor, 100), f.costo_unitario, N''ARCHIVO'', N''Activo''
        FROM (SELECT *, ROW_NUMBER() OVER (PARTITION BY codigo, lote ORDER BY fila) AS n FROM #filas) f
        WHERE f.n = 1;

        INSERT etl.stg_stock (id_carga, fila, clave_origen, clave_lote, clave_almacen, cantidad)
        SELECT @id_carga, fila, LEFT(CONCAT(codigo, N''|'', lote, N''|'', almacen), 100),
               LEFT(CONCAT(codigo, N''|'', lote), 100), almacen, stock_actual
        FROM #filas;

        DROP TABLE #filas;
    END');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'-- =====================================================================================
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
            THROW 50001, N''La carga indicada no existe.'', 1;
        IF @estado <> ''En proceso''
            THROW 50003, N''La carga ya fue procesada.'', 1;

        DECLARE @origen varchar(10) = CASE WHEN @tipo = ''ARCHIVO'' THEN ''ARCHIVO'' ELSE ''LATGROUP'' END;
        DECLARE @max_rechazo decimal(5, 2) = ISNULL((SELECT TRY_CAST(valor AS decimal(5, 2)) FROM seg.parametro WHERE clave = N''MaxPorcentajeRechazo''), 20);
        DECLARE @min_extraccion decimal(5, 2) = ISNULL((SELECT TRY_CAST(valor AS decimal(5, 2)) FROM seg.parametro WHERE clave = N''MinPorcentajeExtraccion''), 80);
        DECLARE @ahora datetime2(0) = SYSDATETIME();
        DECLARE @mensaje nvarchar(1000);

        -- ------------------------------------------------------------------- umbrales
        DECLARE @validas int = CASE WHEN @origen = ''ARCHIVO''
            THEN (SELECT COUNT(*) FROM etl.stg_inventario WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
            ELSE (SELECT COUNT(*) FROM etl.stg_producto WHERE id_carga = @id_carga AND motivo_rechazo IS NULL) END;

        IF @validas = 0
            SET @mensaje = N''Ninguna fila superó las validaciones. Revisa los rechazos; los datos anteriores quedan intactos.'';
        ELSE IF @porcentaje > @max_rechazo
            SET @mensaje = CONCAT(N''Se rechazó el '', FORMAT(@porcentaje, ''N2'', ''es-PE''), N'' % de las filas, por encima del '',
                                  FORMAT(@max_rechazo, ''N0'', ''es-PE''), N'' % permitido. Para no reemplazar el inventario con datos '',
                                  N''incompletos, la carga se anuló y los datos anteriores quedan intactos. Corrige los rechazos y vuelve a cargar.'');
        ELSE IF @origen = ''LATGROUP''
        BEGIN
            DECLARE @productos int = (SELECT productos_fuente FROM etl.carga WHERE id = @id_carga);
            DECLARE @productos_previos int = (
                SELECT TOP (1) productos_fuente FROM etl.carga
                WHERE id <> @id_carga AND estado = ''Completada'' AND simulada = 0 AND productos_fuente IS NOT NULL
                  AND tipo IN (''MIGRACION_COMPLETA'', ''SINCRONIZACION'')
                ORDER BY fecha_fin DESC, id DESC);
            IF @productos_previos > 0 AND ISNULL(@productos, 0) * 100.0 / @productos_previos < @min_extraccion
                SET @mensaje = CONCAT(N''La fuente devolvió '', ISNULL(@productos, 0), N'' productos, menos del '', FORMAT(@min_extraccion, ''N0'', ''es-PE''),
                                      N'' % de los '', @productos_previos, N'' de la última carga completada. La carga se anuló para no '',
                                      N''vaciar el inventario (extracción incompleta).'');
        END

        IF @mensaje IS NOT NULL
        BEGIN
            UPDATE etl.carga SET estado = ''Fallida'', simulada = @simular, fecha_fin = SYSDATETIME(), mensaje = @mensaje WHERE id = @id_carga;
            SELECT ''Fallida'' AS estado, @mensaje AS mensaje, 0 AS filas_insertadas, 0 AS filas_actualizadas, 0 AS diferencias;
            SELECT CAST(NULL AS varchar(30)) AS entidad, 0 AS insertadas, 0 AS actualizadas WHERE 1 = 0;
            RETURN;
        END

        DECLARE @resumen TABLE (entidad varchar(30), accion nvarchar(10));
        DECLARE @dif TABLE (entidad varchar(30), id_registro nvarchar(50), campo nvarchar(60), valor_sbi nvarchar(200), valor_fuente nvarchar(200));
        DECLARE @cambios TABLE (accion nvarchar(10), id_lote int, id_almacen int, anterior decimal(18, 2), nuevo decimal(18, 2), motivo nvarchar(300));
        DECLARE @motivo_carga nvarchar(300) = CASE WHEN @origen = ''ARCHIVO''
            THEN LEFT(CONCAT(N''Importación del archivo «'', @nombre_origen, N''».''), 300) ELSE N''Sincronización con latgroup.'' END;

        BEGIN TRY
            BEGIN TRANSACTION;

            DECLARE @bloqueo int;
            EXEC @bloqueo = sp_getapplock @Resource = N''SBI_CARGA'', @LockMode = ''Exclusive'', @LockOwner = ''Transaction'', @LockTimeout = 60000;
            IF @bloqueo < 0
                THROW 50004, N''Hay otra carga en proceso. Inténtalo nuevamente en unos minutos.'', 1;

            -- =============================================================== categoría
            UPDATE s SET id_destino = t.id FROM etl.stg_categoria s
            JOIN inv.categoria t ON t.origen = @origen AND t.id_origen = s.clave_origen
            WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL;
            UPDATE s SET id_destino = t.id FROM etl.stg_categoria s
            JOIN inv.categoria t ON t.nombre = s.nombre
            WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL AND s.id_destino IS NULL;

            MERGE inv.categoria AS t
            USING (SELECT id_destino, clave_origen, nombre, descripcion, CAST(CASE WHEN activo = N''0'' THEN 0 ELSE 1 END AS bit) AS activo
                   FROM etl.stg_categoria WHERE id_carga = @id_carga AND motivo_rechazo IS NULL) AS s
            ON t.id = s.id_destino
            WHEN MATCHED AND t.origen = @origen AND t.id_origen = s.clave_origen
                 AND EXISTS (SELECT t.nombre, t.descripcion, t.activo EXCEPT SELECT s.nombre, COALESCE(s.descripcion, t.descripcion), s.activo) THEN
                UPDATE SET nombre = s.nombre, descripcion = COALESCE(s.descripcion, t.descripcion), activo = s.activo, fecha_modificacion = @ahora
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (nombre, descripcion, activo, origen, id_origen, fecha_creacion)
                VALUES (s.nombre, s.descripcion, s.activo, @origen, s.clave_origen, @ahora)
            OUTPUT ''categoria'', $action INTO @resumen;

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
            USING (SELECT id_destino, clave_origen, nombre, CAST(CASE WHEN activo = N''0'' THEN 0 ELSE 1 END AS bit) AS activo
                   FROM etl.stg_laboratorio WHERE id_carga = @id_carga AND motivo_rechazo IS NULL) AS s
            ON t.id = s.id_destino
            WHEN MATCHED AND t.origen = @origen AND t.id_origen = s.clave_origen
                 AND EXISTS (SELECT t.nombre, t.activo EXCEPT SELECT s.nombre, s.activo) THEN
                UPDATE SET nombre = s.nombre, activo = s.activo, fecha_modificacion = @ahora
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (nombre, activo, origen, id_origen, fecha_creacion)
                VALUES (s.nombre, s.activo, @origen, s.clave_origen, @ahora)
            OUTPUT ''laboratorio'', $action INTO @resumen;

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
            USING (SELECT id_destino, clave_origen, codigo, nombre, CAST(CASE WHEN activo = N''0'' THEN 0 ELSE 1 END AS bit) AS activo
                   FROM etl.stg_unidad_medida WHERE id_carga = @id_carga AND motivo_rechazo IS NULL) AS s
            ON t.id = s.id_destino
            WHEN MATCHED AND t.origen = @origen AND t.id_origen = s.clave_origen
                 AND EXISTS (SELECT t.codigo, t.nombre, t.activo EXCEPT SELECT s.codigo, s.nombre, s.activo) THEN
                UPDATE SET codigo = s.codigo, nombre = s.nombre, activo = s.activo, fecha_modificacion = @ahora
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (codigo, nombre, activo, origen, id_origen, fecha_creacion)
                VALUES (s.codigo, s.nombre, s.activo, @origen, s.clave_origen, @ahora)
            OUTPUT ''unidad_medida'', $action INTO @resumen;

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
            USING (SELECT id_destino, clave_origen, ruc, razon_social, CAST(CASE WHEN activo = N''0'' THEN 0 ELSE 1 END AS bit) AS activo
                   FROM etl.stg_proveedor WHERE id_carga = @id_carga AND motivo_rechazo IS NULL) AS s
            ON t.id = s.id_destino
            WHEN MATCHED AND t.origen = @origen AND t.id_origen = s.clave_origen
                 AND EXISTS (SELECT t.ruc, t.razon_social, t.activo EXCEPT SELECT COALESCE(s.ruc, t.ruc), s.razon_social, s.activo) THEN
                UPDATE SET ruc = COALESCE(s.ruc, t.ruc), razon_social = s.razon_social, activo = s.activo, fecha_modificacion = @ahora
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (ruc, razon_social, activo, origen, id_origen, fecha_creacion)
                VALUES (s.ruc, s.razon_social, s.activo, @origen, s.clave_origen, @ahora)
            OUTPUT ''proveedor'', $action INTO @resumen;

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
            USING (SELECT id_destino, clave_origen, codigo, nombre, tipo, CAST(CASE WHEN activo = N''0'' THEN 0 ELSE 1 END AS bit) AS activo
                   FROM etl.stg_almacen WHERE id_carga = @id_carga AND motivo_rechazo IS NULL) AS s
            ON t.id = s.id_destino
            WHEN MATCHED AND t.origen = @origen AND t.id_origen = s.clave_origen
                 AND EXISTS (SELECT t.nombre, t.tipo, t.activo EXCEPT SELECT s.nombre, s.tipo, s.activo) THEN
                UPDATE SET nombre = s.nombre, tipo = s.tipo, activo = s.activo, fecha_modificacion = @ahora
            WHEN NOT MATCHED BY TARGET THEN
                INSERT (codigo, nombre, tipo, cuenta_disponible, activo, origen, id_origen, fecha_creacion)
                VALUES (s.codigo, s.nombre, s.tipo, CASE WHEN s.tipo IN (''APROBADOS'', ''OTRO'') THEN 1 ELSE 0 END, s.activo,
                        @origen, s.clave_origen, @ahora)
            OUTPUT ''almacen'', $action INTO @resumen;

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
                   CAST(CASE WHEN s.activo = N''0'' THEN 0 ELSE 1 END AS bit) AS activo
            INTO #producto
            FROM etl.stg_producto s
            JOIN etl.stg_categoria c ON c.id_carga = s.id_carga AND c.clave_origen = s.clave_categoria AND c.motivo_rechazo IS NULL
            JOIN etl.stg_unidad_medida u ON u.id_carga = s.id_carga AND u.clave_origen = s.clave_unidad_medida AND u.motivo_rechazo IS NULL
            LEFT JOIN etl.stg_laboratorio l ON l.id_carga = s.id_carga AND l.clave_origen = s.clave_laboratorio AND l.motivo_rechazo IS NULL
            LEFT JOIN etl.stg_proveedor pv ON pv.id_carga = s.id_carga AND pv.clave_origen = s.clave_proveedor AND pv.motivo_rechazo IS NULL
            WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL;

            -- Diferencias de productos modificados en el SBI: no se sobrescriben (DD17, HU21 CA3).
            INSERT @dif (entidad, id_registro, campo, valor_sbi, valor_fuente)
            SELECT ''producto'', CAST(t.id AS nvarchar(50)), v.campo, LEFT(v.sbi, 200), LEFT(v.fuente, 200)
            FROM inv.producto t
            JOIN #producto s ON s.id_destino = t.id
            JOIN inv.categoria tc ON tc.id = t.id_categoria
            JOIN inv.categoria sc ON sc.id = s.id_categoria
            JOIN inv.unidad_medida tu ON tu.id = t.id_unidad_medida
            JOIN inv.unidad_medida su ON su.id = s.id_unidad_medida
            LEFT JOIN inv.laboratorio tl ON tl.id = t.id_laboratorio
            LEFT JOIN inv.laboratorio sl ON sl.id = s.id_laboratorio
            CROSS APPLY (VALUES (N''codigo'', CAST(t.codigo AS nvarchar(200)), CAST(s.codigo AS nvarchar(200))),
                                (N''nombre'', t.nombre, s.nombre),
                                (N''categoria'', tc.nombre, sc.nombre),
                                (N''unidad_medida'', tu.codigo, su.codigo),
                                (N''laboratorio'', tl.nombre, sl.nombre),
                                (N''presentacion'', t.presentacion, s.presentacion),
                                (N''concentracion'', t.concentracion, s.concentracion),
                                (N''registro_sanitario'', t.registro_sanitario, s.registro_sanitario),
                                (N''principio_activo'', t.principio_activo, s.principio_activo),
                                (N''activo'', CASE WHEN t.activo = 1 THEN N''Sí'' ELSE N''No'' END, CASE WHEN s.activo = 1 THEN N''Sí'' ELSE N''No'' END)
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
            OUTPUT ''producto'', $action INTO @resumen;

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
                   CAST(CASE WHEN s.estado = N''Anulado'' THEN ''Anulado'' ELSE ''Activo'' END AS varchar(10)) AS estado
            INTO #lote
            FROM etl.stg_lote s
            JOIN etl.stg_producto p ON p.id_carga = s.id_carga AND p.clave_origen = s.clave_producto AND p.motivo_rechazo IS NULL
            LEFT JOIN etl.stg_proveedor pv ON pv.id_carga = s.id_carga AND pv.clave_origen = s.clave_proveedor AND pv.motivo_rechazo IS NULL
            WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL;

            INSERT @dif (entidad, id_registro, campo, valor_sbi, valor_fuente)
            SELECT ''lote'', CAST(t.id AS nvarchar(50)), v.campo, LEFT(v.sbi, 200), LEFT(v.fuente, 200)
            FROM inv.lote t
            JOIN #lote s ON s.id_destino = t.id
            CROSS APPLY (VALUES (N''numero_lote'', CAST(t.numero_lote AS nvarchar(200)), CAST(s.numero_lote AS nvarchar(200))),
                                (N''fecha_vencimiento'', CONVERT(nvarchar(200), t.fecha_vencimiento, 103), CONVERT(nvarchar(200), s.fecha_vencimiento, 103)),
                                (N''costo_unitario'', CAST(t.costo_unitario AS nvarchar(200)), CAST(s.costo_unitario AS nvarchar(200))),
                                (N''estado'', CAST(t.estado AS nvarchar(200)), CAST(s.estado AS nvarchar(200)))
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
            OUTPUT ''lote'', $action INTO @resumen;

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
            IF @origen = ''LATGROUP''
                UPDATE t SET cantidad = 0, fecha_actualizacion = @ahora
                OUTPUT N''UPDATE'', inserted.id_lote, inserted.id_almacen, deleted.cantidad, inserted.cantidad,
                       N''El lote ya no aparece en latgroup: el stock queda en 0.''
                INTO @cambios (accion, id_lote, id_almacen, anterior, nuevo, motivo)
                FROM inv.stock t
                JOIN inv.lote l ON l.id = t.id_lote
                JOIN inv.almacen a ON a.id = t.id_almacen
                WHERE t.origen = ''LATGROUP'' AND l.origen = ''LATGROUP'' AND t.cantidad <> 0
                  AND NOT EXISTS (SELECT 1 FROM etl.stg_stock s
                                  WHERE s.id_carga = @id_carga AND s.clave_lote = l.id_origen AND s.clave_almacen = a.id_origen);

            INSERT @resumen (entidad, accion) SELECT ''stock'', accion FROM @cambios;

            INSERT inv.movimiento (fecha_hora, id_lote, id_almacen, tipo, cantidad, stock_anterior, stock_nuevo, motivo, id_carga, origen)
            SELECT @ahora, id_lote, id_almacen, ''SINCRONIZACION'', ABS(nuevo - anterior), anterior, nuevo, motivo, @id_carga, @origen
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
            OUTPUT ''movimiento'', $action INTO @resumen;

            DROP TABLE #producto, #lote, #stock, #movimiento;

            IF @simular = 1
                ROLLBACK TRANSACTION;
            ELSE
                COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;

            SET @mensaje = LEFT(CONCAT(N''Error al aplicar la carga; los datos anteriores quedan intactos. '', ERROR_MESSAGE()), 1000);
            UPDATE etl.carga SET estado = ''Fallida'', simulada = @simular, fecha_fin = SYSDATETIME(), mensaje = @mensaje WHERE id = @id_carga;
            SELECT ''Fallida'' AS estado, @mensaje AS mensaje, 0 AS filas_insertadas, 0 AS filas_actualizadas, 0 AS diferencias;
            SELECT CAST(NULL AS varchar(30)) AS entidad, 0 AS insertadas, 0 AS actualizadas WHERE 1 = 0;
            RETURN;
        END CATCH

        -- Las variables de tabla conservan su contenido aunque la transacción se revierta (simulación).
        INSERT etl.diferencia (id_carga, entidad, id_registro, campo, valor_sbi, valor_fuente)
        SELECT @id_carga, entidad, id_registro, campo, valor_sbi, valor_fuente FROM @dif;

        DECLARE @insertadas int = (SELECT COUNT(*) FROM @resumen WHERE accion = N''INSERT'');
        DECLARE @actualizadas int = (SELECT COUNT(*) FROM @resumen WHERE accion = N''UPDATE'');
        DECLARE @diferencias int = (SELECT COUNT(*) FROM @dif);

        SET @mensaje = CONCAT(
            CASE WHEN @simular = 1 THEN N''Simulación sin cambios: se insertarían '' ELSE N''Carga completada: se insertaron '' END,
            FORMAT(@insertadas, ''N0'', ''es-PE''),
            CASE WHEN @simular = 1 THEN N'' filas y se actualizarían '' ELSE N'' filas y se actualizaron '' END,
            FORMAT(@actualizadas, ''N0'', ''es-PE''), N''.'',
            CASE WHEN @diferencias > 0 THEN CONCAT(N'' '', @diferencias, N'' diferencias con datos modificados en el SBI no se sobrescribieron.'') ELSE N'''' END);

        UPDATE etl.carga
        SET estado = CASE WHEN @simular = 1 THEN ''Simulada'' ELSE ''Completada'' END, simulada = @simular,
            filas_insertadas = @insertadas, filas_actualizadas = @actualizadas, fecha_fin = SYSDATETIME(), mensaje = @mensaje
        WHERE id = @id_carga;

        SELECT CASE WHEN @simular = 1 THEN ''Simulada'' ELSE ''Completada'' END AS estado, @mensaje AS mensaje,
               @insertadas AS filas_insertadas, @actualizadas AS filas_actualizadas, @diferencias AS diferencias;

        SELECT entidad,
               SUM(CASE WHEN accion = N''INSERT'' THEN 1 ELSE 0 END) AS insertadas,
               SUM(CASE WHEN accion = N''UPDATE'' THEN 1 ELSE 0 END) AS actualizadas
        FROM @resumen GROUP BY entidad;
    END');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'-- =====================================================================================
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
           CAST(CHOOSE(MONTH(f.fecha), N''Enero'', N''Febrero'', N''Marzo'', N''Abril'', N''Mayo'', N''Junio'', N''Julio'',
                       N''Agosto'', N''Septiembre'', N''Octubre'', N''Noviembre'', N''Diciembre'') AS nvarchar(15)) AS nombre_mes,
           CAST((MONTH(f.fecha) + 2) / 3 AS tinyint)                       AS trimestre,
           CAST(YEAR(f.fecha) AS smallint)                                 AS anio,
           CAST(DATEDIFF(DAY, ''19000101'', f.fecha) % 7 + 1 AS tinyint)     AS dia_semana,
           CAST(CHOOSE(DATEDIFF(DAY, ''19000101'', f.fecha) % 7 + 1, N''Lunes'', N''Martes'', N''Miércoles'', N''Jueves'',
                       N''Viernes'', N''Sábado'', N''Domingo'') AS nvarchar(15)) AS nombre_dia,
           CAST(CASE WHEN DATEDIFF(DAY, ''19000101'', f.fecha) % 7 >= 5 THEN 1 ELSE 0 END AS bit) AS es_fin_de_semana
    FROM f;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'-- Dimensiones tipo 1 desde los datos vigentes de inv.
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
    END');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'-- Corte: copia el estado vigente de inv al esquema estrella con un nuevo id_corte (DD22).
    -- @origen: Carga (tras una carga correcta), Manual o Programado. Devuelve el id_corte.
    CREATE OR ALTER PROCEDURE dw.usp_generar_corte
        @id_carga int = NULL,
        @origen varchar(10) = ''Carga'',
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
    END');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'-- Al cerrar un conteo, copia su detalle contado a dw.hecho_conteo. Idempotente.
    CREATE OR ALTER PROCEDURE dw.usp_registrar_conteo
        @id_conteo int
    AS
    BEGIN
        SET NOCOUNT ON;
        SET XACT_ABORT ON;

        IF NOT EXISTS (SELECT 1 FROM inv.conteo WHERE id = @id_conteo AND estado = ''Cerrado'')
            THROW 50010, N''El conteo no existe o todavía no está cerrado.'', 1;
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
    END');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'-- =====================================================================================
    -- SBI-PE · 040 · Vistas del esquema dw (Power BI y reportes históricos)
    -- =====================================================================================

    -- Último corte agregado por producto. Las primeras columnas son las de la vista del Sprint 1
    -- (codigo, nombre, categoria, laboratorio, unidad_medida, stock, stock_minimo, stock_maximo,
    -- valor, vence_primero, lotes): el informe de Power BI solo cambia de base de datos.
    CREATE OR ALTER VIEW dw.vw_stock_vigente
    AS
    WITH ultimo AS (SELECT MAX(id_corte) AS id_corte FROM dw.corte)
    SELECT p.codigo,
           p.nombre,
           p.categoria,
           p.laboratorio,
           p.unidad_medida,
           CAST(ISNULL(SUM(h.cantidad), 0) AS decimal(18, 2))                  AS stock,
           MAX(h.stock_minimo)                                                AS stock_minimo,
           MAX(h.stock_maximo)                                                AS stock_maximo,
           CAST(ISNULL(SUM(h.valor), 0) AS decimal(18, 2))                     AS valor,
           MIN(CASE WHEN h.cantidad > 0 THEN h.fecha_vencimiento END)         AS vence_primero,
           COUNT(CASE WHEN h.cantidad > 0 THEN 1 END)                          AS lotes,
           CAST(ISNULL(SUM(h.cantidad_disponible), 0) AS decimal(18, 2))       AS stock_disponible,
           CAST(CASE WHEN ISNULL(SUM(h.cantidad_disponible), 0) <= 0 THEN N''Sin stock''
                     WHEN SUM(h.cantidad_disponible) < ISNULL(MAX(h.stock_minimo), 0) THEN N''Bajo mínimo''
                     WHEN MAX(h.stock_maximo) IS NOT NULL AND SUM(h.cantidad_disponible) > MAX(h.stock_maximo) THEN N''Sobreinventario''
                     ELSE N''Normal'' END AS nvarchar(20))                       AS estado,
           p.id_producto,
           u.id_corte
    FROM dw.dim_producto p
    CROSS JOIN ultimo u
    LEFT JOIN dw.hecho_inventario h ON h.id_producto = p.id_producto AND h.id_corte = u.id_corte
    WHERE p.activo = 1
    GROUP BY p.id_producto, p.codigo, p.nombre, p.categoria, p.laboratorio, p.unidad_medida, u.id_corte;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'-- Stock y valor por corte, fecha y producto.
    CREATE OR ALTER VIEW dw.vw_historico_stock
    AS
    SELECT c.id_corte,
           c.fecha_hora,
           t.fecha,
           t.anio,
           t.mes,
           t.nombre_mes,
           p.id_producto,
           p.codigo,
           p.nombre,
           p.categoria,
           CAST(SUM(h.cantidad) AS decimal(18, 2))            AS stock,
           CAST(SUM(h.cantidad_disponible) AS decimal(18, 2)) AS stock_disponible,
           CAST(SUM(h.valor) AS decimal(18, 2))               AS valor
    FROM dw.hecho_inventario h
    JOIN dw.corte c        ON c.id_corte = h.id_corte
    JOIN dw.dim_tiempo t   ON t.id_fecha = c.id_fecha
    JOIN dw.dim_producto p ON p.id_producto = h.id_producto
    GROUP BY c.id_corte, c.fecha_hora, t.fecha, t.anio, t.mes, t.nombre_mes, p.id_producto, p.codigo, p.nombre, p.categoria;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'-- Exactitud por conteo cerrado: [1 − Σ|contado − sistema| / Σ contado] × 100 (REQUISITOS §7.7).
    CREATE OR ALTER VIEW dw.vw_exactitud_conteo
    AS
    SELECT h.id_conteo,
           t.fecha,
           a.id_almacen,
           a.nombre                                                         AS almacen,
           COUNT(*)                                                         AS lotes_contados,
           SUM(CASE WHEN h.cantidad_contada <> h.stock_sistema THEN 1 ELSE 0 END) AS lotes_con_diferencia,
           CAST(SUM(h.stock_sistema) AS decimal(18, 2))                     AS total_sistema,
           CAST(SUM(h.cantidad_contada) AS decimal(18, 2))                  AS total_contado,
           CAST(SUM(h.diferencia_absoluta) AS decimal(18, 2))               AS diferencia_absoluta,
           CAST(CASE WHEN SUM(h.cantidad_contada) = 0 THEN NULL
                     ELSE ROUND((1 - SUM(h.diferencia_absoluta) / SUM(h.cantidad_contada)) * 100, 2) END AS decimal(9, 2)) AS exactitud
    FROM dw.hecho_conteo h
    JOIN dw.dim_tiempo t  ON t.id_fecha = h.id_fecha
    JOIN dw.dim_almacen a ON a.id_almacen = h.id_almacen
    GROUP BY h.id_conteo, t.fecha, a.id_almacen, a.nombre;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'-- =====================================================================================
    -- SBI-PE · 050 · Carga de dw.dim_tiempo del 01/01/2024 al 31/12/2028 (DD08)
    -- =====================================================================================
    -- Un único INSERT … SELECT; las fechas que ya existen no se repiten.
    INSERT dw.dim_tiempo (id_fecha, fecha, dia, mes, nombre_mes, trimestre, anio, dia_semana, nombre_dia, es_fin_de_semana)
    SELECT c.id_fecha, c.fecha, c.dia, c.mes, c.nombre_mes, c.trimestre, c.anio, c.dia_semana, c.nombre_dia, c.es_fin_de_semana
    FROM dw.fn_calendario(''2024-01-01'', ''2028-12-31'') c
    WHERE NOT EXISTS (SELECT 1 FROM dw.dim_tiempo t WHERE t.id_fecha = c.id_fecha);');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'-- =====================================================================================
    -- SBI-PE · 060 · Un conteo cerrado es inmutable (REQUISITOS §7.7, DD27)
    -- =====================================================================================
    -- La aplicación ya lo impide; los disparadores lo garantizan también desde SSMS.

    CREATE OR ALTER TRIGGER inv.tr_conteo_inmutable
    ON inv.conteo
    AFTER UPDATE, DELETE
    AS
    BEGIN
        SET NOCOUNT ON;
        IF EXISTS (SELECT 1 FROM deleted WHERE estado = ''Cerrado'')
            THROW 50020, N''Un conteo cerrado no se puede modificar ni eliminar.'', 1;
    END');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    EXEC(N'CREATE OR ALTER TRIGGER inv.tr_conteo_detalle_inmutable
    ON inv.conteo_detalle
    AFTER INSERT, UPDATE, DELETE
    AS
    BEGIN
        SET NOCOUNT ON;
        IF EXISTS (SELECT 1
                   FROM (SELECT id_conteo FROM inserted UNION SELECT id_conteo FROM deleted) x
                   JOIN inv.conteo c ON c.id = x.id_conteo
                   WHERE c.estado = ''Cerrado'')
            THROW 50021, N''El detalle de un conteo cerrado no se puede modificar.'', 1;
    END');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011001011_Inicial'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261011001011_Inicial', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011014532_VistasConsulta'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261011014532_VistasConsulta', N'10.0.12');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011020802_ValidacionDuplicados'
)
BEGIN
    EXEC(N'-- =====================================================================================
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
            THROW 50001, N''La carga indicada no existe.'', 1;

        DELETE FROM etl.rechazo WHERE id_carga = @id_carga;

        DECLARE @leidas int = 0, @rechazadas int = 0, @advertencias int = 0;
        -- Advertencias capturadas con OUTPUT (etl.rechazo tiene FK y CHECK, no admite OUTPUT INTO).
        DECLARE @adv TABLE (entidad varchar(30), fila int, clave_origen nvarchar(100), motivo nvarchar(300), valor nvarchar(200));

        IF @tipo = ''ARCHIVO''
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
                WHEN s.codigo_producto IS NULL THEN N''Campo obligatorio vacío: codigo_producto.''
                WHEN s.nombre_producto IS NULL THEN N''Campo obligatorio vacío: nombre_producto.''
                WHEN s.categoria IS NULL THEN N''Campo obligatorio vacío: categoria.''
                WHEN s.almacen IS NULL THEN N''Campo obligatorio vacío: almacen.''
                WHEN s.lote IS NULL THEN N''Campo obligatorio vacío: lote.''
                WHEN s.stock_actual IS NULL THEN N''Campo obligatorio vacío: stock_actual.''
                WHEN s.stock_minimo IS NULL THEN N''Campo obligatorio vacío: stock_minimo.''
                WHEN s.stock_maximo IS NULL THEN N''Campo obligatorio vacío: stock_maximo.''
                WHEN s.costo_unitario IS NULL THEN N''Campo obligatorio vacío: costo_unitario.''
                WHEN LEN(s.codigo_producto) > 50 THEN N''El código de producto supera los 50 caracteres.''
                WHEN LEN(s.lote) > 50 THEN N''El número de lote supera los 50 caracteres.''
                WHEN etl.fn_a_decimal(s.stock_actual) IS NULL THEN LEFT(CONCAT(N''Valor no numérico en stock_actual: «'', s.stock_actual, N''».''), 300)
                WHEN etl.fn_a_decimal(s.stock_actual) < 0 THEN N''Valor negativo en stock_actual.''
                WHEN etl.fn_a_decimal(s.stock_minimo) IS NULL THEN LEFT(CONCAT(N''Valor no numérico en stock_minimo: «'', s.stock_minimo, N''».''), 300)
                WHEN etl.fn_a_decimal(s.stock_minimo) < 0 THEN N''Valor negativo en stock_minimo.''
                WHEN etl.fn_a_decimal(s.stock_maximo) IS NULL THEN LEFT(CONCAT(N''Valor no numérico en stock_maximo: «'', s.stock_maximo, N''».''), 300)
                WHEN etl.fn_a_decimal(s.stock_maximo) < 0 THEN N''Valor negativo en stock_maximo.''
                WHEN etl.fn_a_decimal(s.costo_unitario) IS NULL THEN LEFT(CONCAT(N''Valor no numérico en costo_unitario: «'', s.costo_unitario, N''».''), 300)
                WHEN etl.fn_a_decimal(s.costo_unitario) < 0 THEN N''Valor negativo en costo_unitario.''
                WHEN etl.fn_a_decimal(s.stock_minimo) > etl.fn_a_decimal(s.stock_maximo) THEN N''El stock mínimo es mayor que el stock máximo.''
                WHEN s.fecha_vencimiento IS NOT NULL AND etl.fn_a_fecha(s.fecha_vencimiento) IS NULL
                    THEN LEFT(CONCAT(N''Fecha de vencimiento inválida: «'', s.fecha_vencimiento, N''».''), 300)
                WHEN s.ruc_proveedor IS NOT NULL AND (LEN(s.ruc_proveedor) <> 11 OR s.ruc_proveedor LIKE N''%[^0-9]%'')
                    THEN N''El RUC del proveedor debe tener 11 dígitos.''
                WHEN EXISTS (SELECT 1 FROM inv.producto p WHERE p.codigo = s.codigo_producto AND p.origen = ''LATGROUP'')
                    THEN N''El producto se administra desde latgroup; actualízalo mediante la sincronización.''
                WHEN EXISTS (SELECT 1 FROM inv.producto p WHERE p.codigo = s.codigo_producto AND p.origen = ''SBI'')
                    THEN N''El producto fue registrado en el SBI; modifícalo desde el mantenimiento de productos.''
                WHEN EXISTS (SELECT 1 FROM inv.producto p JOIN inv.lote l ON l.id_producto = p.id
                             WHERE p.codigo = s.codigo_producto AND l.numero_lote = s.lote AND l.origen <> ''ARCHIVO'')
                    THEN LEFT(CONCAT(N''El lote «'', s.lote, N''» fue registrado en el SBI; no se modifica.''), 300)
                END
            FROM etl.stg_inventario s
            WHERE s.id_carga = @id_carga;

            WITH d AS (
                SELECT motivo_rechazo,
                       ROW_NUMBER() OVER (PARTITION BY codigo_producto, lote, almacen ORDER BY fila) AS n
                FROM etl.stg_inventario
                WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
            UPDATE d SET motivo_rechazo = N''Fila duplicada: mismo producto, lote y almacén.'' WHERE n > 1;

            INSERT etl.rechazo (id_carga, entidad, fila, clave_origen, severidad, motivo)
            SELECT @id_carga, ''inventario'', fila, LEFT(codigo_producto, 100), ''Rechazo'', motivo_rechazo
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
                WHEN nombre IS NULL THEN N''Campo obligatorio vacío: nombre.''
                WHEN LEN(nombre) > 100 THEN N''El nombre de la categoría supera los 100 caracteres.'' END
            WHERE id_carga = @id_carga;

            WITH d AS (SELECT motivo_rechazo, ROW_NUMBER() OVER (PARTITION BY nombre ORDER BY fila) AS n
                       FROM etl.stg_categoria WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
            UPDATE d SET motivo_rechazo = N''Fila duplicada: mismo nombre de categoría.'' WHERE n > 1;

            -- ---------------------------------------------------------------- laboratorio
            UPDATE etl.stg_laboratorio
            SET motivo_rechazo = NULL, nombre = etl.fn_limpiar(nombre), clave_origen = etl.fn_limpiar(clave_origen)
            WHERE id_carga = @id_carga;

            UPDATE etl.stg_laboratorio
            SET motivo_rechazo = CASE
                WHEN nombre IS NULL THEN N''Campo obligatorio vacío: nombre.''
                WHEN LEN(nombre) > 150 THEN N''El nombre del laboratorio supera los 150 caracteres.'' END
            WHERE id_carga = @id_carga;

            WITH d AS (SELECT motivo_rechazo, ROW_NUMBER() OVER (PARTITION BY nombre ORDER BY fila) AS n
                       FROM etl.stg_laboratorio WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
            UPDATE d SET motivo_rechazo = N''Fila duplicada: mismo nombre de laboratorio.'' WHERE n > 1;

            -- ---------------------------------------------------------------- unidad de medida
            UPDATE etl.stg_unidad_medida
            SET motivo_rechazo = NULL, codigo = UPPER(etl.fn_limpiar(codigo)), nombre = etl.fn_limpiar(nombre),
                clave_origen = etl.fn_limpiar(clave_origen)
            WHERE id_carga = @id_carga;

            UPDATE etl.stg_unidad_medida
            SET motivo_rechazo = CASE
                WHEN codigo IS NULL THEN N''Campo obligatorio vacío: codigo.''
                WHEN nombre IS NULL THEN N''Campo obligatorio vacío: nombre.''
                WHEN LEN(codigo) > 10 THEN N''El código de la unidad supera los 10 caracteres.''
                WHEN LEN(nombre) > 50 THEN N''El nombre de la unidad supera los 50 caracteres.'' END
            WHERE id_carga = @id_carga;

            WITH d AS (SELECT motivo_rechazo, ROW_NUMBER() OVER (PARTITION BY codigo ORDER BY fila) AS n
                       FROM etl.stg_unidad_medida WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
            UPDATE d SET motivo_rechazo = N''Fila duplicada: mismo código de unidad.'' WHERE n > 1;

            -- ---------------------------------------------------------------- proveedor
            UPDATE etl.stg_proveedor
            SET motivo_rechazo = NULL, ruc = etl.fn_limpiar(ruc), razon_social = LEFT(etl.fn_limpiar(razon_social), 200),
                clave_origen = etl.fn_limpiar(clave_origen)
            WHERE id_carga = @id_carga;

            UPDATE etl.stg_proveedor
            SET motivo_rechazo = CASE WHEN razon_social IS NULL THEN N''Campo obligatorio vacío: razon_social.'' END
            WHERE id_carga = @id_carga;

            -- RUC inválido en latgroup: se migra sin RUC con advertencia (no cuenta para el umbral).
            INSERT etl.rechazo (id_carga, entidad, fila, clave_origen, severidad, motivo, valor)
            SELECT @id_carga, ''proveedor'', fila, clave_origen, ''Advertencia'',
                   N''RUC con longitud o dígito verificador inválido: el proveedor se migra sin RUC.'', LEFT(ruc, 200)
            FROM etl.stg_proveedor
            WHERE id_carga = @id_carga AND motivo_rechazo IS NULL AND ruc IS NOT NULL AND etl.fn_ruc_valido(ruc) = 0;

            UPDATE etl.stg_proveedor SET ruc = NULL
            WHERE id_carga = @id_carga AND ruc IS NOT NULL AND etl.fn_ruc_valido(ruc) = 0;

            WITH d AS (SELECT ruc, fila, clave_origen, ROW_NUMBER() OVER (PARTITION BY ruc ORDER BY fila) AS n
                       FROM etl.stg_proveedor WHERE id_carga = @id_carga AND motivo_rechazo IS NULL AND ruc IS NOT NULL)
            UPDATE d SET ruc = NULL
            OUTPUT ''proveedor'', inserted.fila, inserted.clave_origen,
                   N''RUC repetido en la carga: el proveedor se migra sin RUC.'', LEFT(deleted.ruc, 200)
            INTO @adv (entidad, fila, clave_origen, motivo, valor)
            WHERE n > 1;

            -- ---------------------------------------------------------------- almacén
            UPDATE etl.stg_almacen
            SET motivo_rechazo = NULL, codigo = UPPER(etl.fn_limpiar(codigo)), nombre = etl.fn_limpiar(nombre),
                tipo = UPPER(etl.fn_limpiar(tipo)), clave_origen = etl.fn_limpiar(clave_origen)
            WHERE id_carga = @id_carga;

            UPDATE etl.stg_almacen
            SET motivo_rechazo = CASE
                WHEN codigo IS NULL THEN N''Campo obligatorio vacío: codigo.''
                WHEN nombre IS NULL THEN N''Campo obligatorio vacío: nombre.''
                WHEN LEN(codigo) > 20 THEN N''El código del almacén supera los 20 caracteres.''
                WHEN LEN(nombre) > 100 THEN N''El nombre del almacén supera los 100 caracteres.'' END
            WHERE id_carga = @id_carga;

            INSERT etl.rechazo (id_carga, entidad, fila, clave_origen, severidad, motivo, valor)
            SELECT @id_carga, ''almacen'', fila, clave_origen, ''Advertencia'', N''Tipo de almacén no reconocido: se registra como OTRO.'', LEFT(tipo, 200)
            FROM etl.stg_almacen
            WHERE id_carga = @id_carga AND motivo_rechazo IS NULL
              AND (tipo IS NULL OR tipo NOT IN (''APROBADOS'', ''CUARENTENA'', ''CONTRAMUESTRA'', ''DEVOLUCIONES'', ''BAJAS'', ''OTRO''));

            UPDATE etl.stg_almacen SET tipo = ''OTRO''
            WHERE id_carga = @id_carga AND (tipo IS NULL OR tipo NOT IN (''APROBADOS'', ''CUARENTENA'', ''CONTRAMUESTRA'', ''DEVOLUCIONES'', ''BAJAS'', ''OTRO''));

            WITH d AS (SELECT motivo_rechazo, ROW_NUMBER() OVER (PARTITION BY codigo ORDER BY fila) AS n
                       FROM etl.stg_almacen WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
            UPDATE d SET motivo_rechazo = N''Fila duplicada: mismo código de almacén.'' WHERE n > 1;

            WITH d AS (SELECT motivo_rechazo, ROW_NUMBER() OVER (PARTITION BY nombre ORDER BY fila) AS n
                       FROM etl.stg_almacen WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
            UPDATE d SET motivo_rechazo = N''Fila duplicada: mismo nombre de almacén.'' WHERE n > 1;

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
                WHEN s.codigo IS NULL THEN N''Campo obligatorio vacío: codigo.''
                WHEN s.nombre IS NULL THEN N''Campo obligatorio vacío: nombre.''
                WHEN s.clave_categoria IS NULL THEN N''Campo obligatorio vacío: categoria.''
                WHEN s.clave_unidad_medida IS NULL THEN N''Campo obligatorio vacío: unidad_medida.''
                WHEN s.stock_minimo IS NULL THEN N''Campo obligatorio vacío: stock_minimo.''
                WHEN LEN(s.codigo) > 50 THEN N''El código de producto supera los 50 caracteres.''
                WHEN LEN(s.nombre) > 200 THEN N''El nombre del producto supera los 200 caracteres.''
                WHEN NOT EXISTS (SELECT 1 FROM etl.stg_categoria c WHERE c.id_carga = s.id_carga AND c.clave_origen = s.clave_categoria AND c.motivo_rechazo IS NULL)
                    THEN LEFT(CONCAT(N''Categoría no válida o rechazada: «'', s.clave_categoria, N''».''), 300)
                WHEN NOT EXISTS (SELECT 1 FROM etl.stg_unidad_medida u WHERE u.id_carga = s.id_carga AND u.clave_origen = s.clave_unidad_medida AND u.motivo_rechazo IS NULL)
                    THEN LEFT(CONCAT(N''Unidad de medida no válida o rechazada: «'', s.clave_unidad_medida, N''».''), 300)
                WHEN etl.fn_a_decimal(s.stock_minimo) IS NULL THEN LEFT(CONCAT(N''Valor no numérico en stock_minimo: «'', s.stock_minimo, N''».''), 300)
                WHEN etl.fn_a_decimal(s.stock_minimo) < 0 THEN N''Valor negativo en stock_minimo.''
                WHEN s.stock_maximo IS NOT NULL AND etl.fn_a_decimal(s.stock_maximo) IS NULL
                    THEN LEFT(CONCAT(N''Valor no numérico en stock_maximo: «'', s.stock_maximo, N''».''), 300)
                WHEN etl.fn_a_decimal(s.stock_maximo) < 0 THEN N''Valor negativo en stock_maximo.''
                WHEN etl.fn_a_decimal(s.stock_minimo) > etl.fn_a_decimal(s.stock_maximo) THEN N''El stock mínimo es mayor que el stock máximo.''
                WHEN EXISTS (SELECT 1 FROM inv.producto p WHERE p.codigo = s.codigo AND p.origen = ''LATGROUP'' AND p.id_origen <> s.clave_origen)
                    THEN N''Fila duplicada: mismo código de producto.''
                WHEN EXISTS (SELECT 1 FROM inv.producto p WHERE p.codigo = s.codigo AND p.origen <> ''LATGROUP'')
                    THEN LEFT(CONCAT(N''Ya existe un producto con el código «'', s.codigo, N''» registrado con otro origen; no se modifica.''), 300)
                END
            FROM etl.stg_producto s
            WHERE s.id_carga = @id_carga;

            WITH d AS (SELECT motivo_rechazo, ROW_NUMBER() OVER (PARTITION BY codigo ORDER BY fila) AS n
                       FROM etl.stg_producto WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
            UPDATE d SET motivo_rechazo = N''Fila duplicada: mismo código de producto.'' WHERE n > 1;

            -- Laboratorio y proveedor son opcionales: si la clave no existe se quita con advertencia.
            UPDATE s SET clave_laboratorio = NULL
            OUTPUT ''producto'', inserted.fila, inserted.clave_origen,
                   N''Laboratorio no encontrado: el producto se registra sin laboratorio.'', LEFT(deleted.clave_laboratorio, 200)
            INTO @adv (entidad, fila, clave_origen, motivo, valor)
            FROM etl.stg_producto s
            WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL AND s.clave_laboratorio IS NOT NULL
              AND NOT EXISTS (SELECT 1 FROM etl.stg_laboratorio l WHERE l.id_carga = s.id_carga AND l.clave_origen = s.clave_laboratorio AND l.motivo_rechazo IS NULL);

            UPDATE s SET clave_proveedor = NULL
            OUTPUT ''producto'', inserted.fila, inserted.clave_origen,
                   N''Proveedor no encontrado: el producto se registra sin proveedor.'', LEFT(deleted.clave_proveedor, 200)
            INTO @adv (entidad, fila, clave_origen, motivo, valor)
            FROM etl.stg_producto s
            WHERE s.id_carga = @id_carga AND s.motivo_rechazo IS NULL AND s.clave_proveedor IS NOT NULL
              AND NOT EXISTS (SELECT 1 FROM etl.stg_proveedor p WHERE p.id_carga = s.id_carga AND p.clave_origen = s.clave_proveedor AND p.motivo_rechazo IS NULL);

            -- ---------------------------------------------------------------- lote
            UPDATE etl.stg_lote
            SET motivo_rechazo = NULL, clave_origen = etl.fn_limpiar(clave_origen), clave_producto = etl.fn_limpiar(clave_producto),
                numero_lote = etl.fn_limpiar(numero_lote), fecha_fabricacion = etl.fn_limpiar(fecha_fabricacion),
                fecha_vencimiento = etl.fn_limpiar(fecha_vencimiento), clave_proveedor = etl.fn_limpiar(clave_proveedor),
                costo_unitario = etl.fn_limpiar(costo_unitario), estado = ISNULL(etl.fn_limpiar(estado), N''Activo'')
            WHERE id_carga = @id_carga;

            UPDATE s
            SET motivo_rechazo = CASE
                WHEN NOT EXISTS (SELECT 1 FROM etl.stg_producto p WHERE p.id_carga = s.id_carga AND p.clave_origen = s.clave_producto AND p.motivo_rechazo IS NULL)
                    THEN LEFT(CONCAT(N''El producto del lote fue rechazado o no existe en la carga: «'', s.clave_producto, N''».''), 300)
                WHEN s.numero_lote IS NULL THEN N''Campo obligatorio vacío: lote.''
                WHEN LEN(s.numero_lote) > 50 THEN N''El número de lote supera los 50 caracteres.''
                WHEN s.fecha_vencimiento IS NOT NULL AND etl.fn_a_fecha(s.fecha_vencimiento) IS NULL
                    THEN LEFT(CONCAT(N''Fecha de vencimiento inválida: «'', s.fecha_vencimiento, N''».''), 300)
                WHEN s.fecha_fabricacion IS NOT NULL AND etl.fn_a_fecha(s.fecha_fabricacion) IS NULL
                    THEN LEFT(CONCAT(N''Fecha de fabricación inválida: «'', s.fecha_fabricacion, N''».''), 300)
                WHEN etl.fn_a_fecha(s.fecha_vencimiento) < etl.fn_a_fecha(s.fecha_fabricacion)
                    THEN N''La fecha de vencimiento es anterior a la de fabricación.''
                WHEN s.costo_unitario IS NOT NULL AND etl.fn_a_decimal(s.costo_unitario) IS NULL
                    THEN LEFT(CONCAT(N''Valor no numérico en costo_unitario: «'', s.costo_unitario, N''».''), 300)
                WHEN etl.fn_a_decimal(s.costo_unitario) < 0 THEN N''Valor negativo en costo_unitario.''
                WHEN s.estado NOT IN (N''Activo'', N''Anulado'') THEN LEFT(CONCAT(N''Estado de lote no válido: «'', s.estado, N''».''), 300)
                WHEN EXISTS (SELECT 1 FROM inv.lote l JOIN inv.producto p ON p.id = l.id_producto
                             WHERE p.origen = ''LATGROUP'' AND p.id_origen = s.clave_producto AND l.numero_lote = s.numero_lote
                               AND l.origen = ''LATGROUP'' AND l.id_origen <> s.clave_origen)
                    THEN N''Lote duplicado: mismo producto y número de lote.''
                WHEN EXISTS (SELECT 1 FROM inv.lote l JOIN inv.producto p ON p.id = l.id_producto
                             WHERE p.origen = ''LATGROUP'' AND p.id_origen = s.clave_producto AND l.numero_lote = s.numero_lote
                               AND l.origen <> ''LATGROUP'')
                    THEN LEFT(CONCAT(N''Ya existe el lote «'', s.numero_lote, N''» del producto con otro origen; no se modifica.''), 300)
                END
            FROM etl.stg_lote s
            WHERE s.id_carga = @id_carga;

            -- Dos lotes del mismo producto que coinciden al recortar espacios: se conserva el de menor id (DD35).
            WITH d AS (SELECT motivo_rechazo,
                              ROW_NUMBER() OVER (PARTITION BY clave_producto, numero_lote
                                                 ORDER BY TRY_CAST(clave_origen AS bigint), clave_origen, fila) AS n
                       FROM etl.stg_lote WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
            UPDATE d SET motivo_rechazo = N''Lote duplicado: mismo producto y número de lote.'' WHERE n > 1;

            -- Vencimiento de relleno (01/01/2050 o posterior): sin vencimiento, con advertencia (DD35).
            UPDATE etl.stg_lote SET fecha_vencimiento = NULL
            OUTPUT ''lote'', inserted.fila, inserted.clave_origen,
                   N''Vencimiento de relleno (01/01/2050 o posterior): se registra sin vencimiento.'', LEFT(deleted.fecha_vencimiento, 200)
            INTO @adv (entidad, fila, clave_origen, motivo, valor)
            WHERE id_carga = @id_carga AND motivo_rechazo IS NULL AND etl.fn_a_fecha(fecha_vencimiento) >= ''2050-01-01'';

            INSERT etl.rechazo (id_carga, entidad, fila, clave_origen, severidad, motivo)
            SELECT @id_carga, ''lote'', fila, clave_origen, ''Advertencia'', N''Lote sin fecha de vencimiento: se considera vigente.''
            FROM etl.stg_lote
            WHERE id_carga = @id_carga AND motivo_rechazo IS NULL AND fecha_vencimiento IS NULL;

            INSERT etl.rechazo (id_carga, entidad, fila, clave_origen, severidad, motivo)
            SELECT @id_carga, ''lote'', fila, clave_origen, ''Advertencia'', N''Lote sin costo unitario: se registra 0.''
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
                    THEN LEFT(CONCAT(N''El lote fue rechazado o no existe en la carga: «'', s.clave_lote, N''».''), 300)
                WHEN NOT EXISTS (SELECT 1 FROM etl.stg_almacen a WHERE a.id_carga = s.id_carga AND a.clave_origen = s.clave_almacen AND a.motivo_rechazo IS NULL)
                    THEN LEFT(CONCAT(N''El almacén fue rechazado o no existe en la carga: «'', s.clave_almacen, N''».''), 300)
                WHEN s.cantidad IS NULL THEN N''Campo obligatorio vacío: cantidad.''
                WHEN etl.fn_a_decimal(s.cantidad) IS NULL THEN LEFT(CONCAT(N''Valor no numérico en cantidad: «'', s.cantidad, N''».''), 300)
                WHEN etl.fn_a_decimal(s.cantidad) < 0 THEN N''Valor negativo en cantidad.''
                END
            FROM etl.stg_stock s
            WHERE s.id_carga = @id_carga;

            WITH d AS (SELECT motivo_rechazo, ROW_NUMBER() OVER (PARTITION BY clave_lote, clave_almacen ORDER BY fila) AS n
                       FROM etl.stg_stock WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
            UPDATE d SET motivo_rechazo = N''Fila duplicada: mismo lote y almacén.'' WHERE n > 1;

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
                    THEN LEFT(CONCAT(N''El lote fue rechazado o no existe en la carga: «'', s.clave_lote, N''».''), 300)
                WHEN NOT EXISTS (SELECT 1 FROM etl.stg_almacen a WHERE a.id_carga = s.id_carga AND a.clave_origen = s.clave_almacen AND a.motivo_rechazo IS NULL)
                    THEN LEFT(CONCAT(N''El almacén fue rechazado o no existe en la carga: «'', s.clave_almacen, N''».''), 300)
                WHEN etl.fn_a_fecha(s.fecha) IS NULL THEN LEFT(CONCAT(N''Fecha de movimiento inválida: «'', s.fecha, N''».''), 300)
                WHEN s.tipo IS NULL OR s.tipo NOT IN (''INGRESO'', ''SALIDA'') THEN LEFT(CONCAT(N''Tipo de movimiento no válido: «'', s.tipo, N''».''), 300)
                WHEN ISNULL(etl.fn_a_decimal(s.cantidad), 0) <= 0 THEN N''La cantidad del movimiento debe ser mayor que cero.''
                END
            FROM etl.stg_movimiento s
            WHERE s.id_carga = @id_carga;

            WITH d AS (SELECT motivo_rechazo, ROW_NUMBER() OVER (PARTITION BY clave_origen ORDER BY fila) AS n
                       FROM etl.stg_movimiento WHERE id_carga = @id_carga AND motivo_rechazo IS NULL)
            UPDATE d SET motivo_rechazo = N''Fila duplicada: mismo movimiento.'' WHERE n > 1;

            -- ---------------------------------------------------------------- registro de rechazos
            INSERT etl.rechazo (id_carga, entidad, fila, clave_origen, severidad, motivo)
            SELECT @id_carga, ''categoria'', fila, clave_origen, ''Rechazo'', motivo_rechazo FROM etl.stg_categoria WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL
            UNION ALL SELECT @id_carga, ''laboratorio'', fila, clave_origen, ''Rechazo'', motivo_rechazo FROM etl.stg_laboratorio WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL
            UNION ALL SELECT @id_carga, ''unidad_medida'', fila, clave_origen, ''Rechazo'', motivo_rechazo FROM etl.stg_unidad_medida WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL
            UNION ALL SELECT @id_carga, ''proveedor'', fila, clave_origen, ''Rechazo'', motivo_rechazo FROM etl.stg_proveedor WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL
            UNION ALL SELECT @id_carga, ''almacen'', fila, clave_origen, ''Rechazo'', motivo_rechazo FROM etl.stg_almacen WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL
            UNION ALL SELECT @id_carga, ''producto'', fila, clave_origen, ''Rechazo'', motivo_rechazo FROM etl.stg_producto WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL
            UNION ALL SELECT @id_carga, ''lote'', fila, clave_origen, ''Rechazo'', motivo_rechazo FROM etl.stg_lote WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL
            UNION ALL SELECT @id_carga, ''stock'', fila, clave_origen, ''Rechazo'', motivo_rechazo FROM etl.stg_stock WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL
            UNION ALL SELECT @id_carga, ''movimiento'', fila, clave_origen, ''Rechazo'', motivo_rechazo FROM etl.stg_movimiento WHERE id_carga = @id_carga AND motivo_rechazo IS NOT NULL;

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
        SELECT @id_carga, entidad, fila, clave_origen, ''Advertencia'', motivo, valor FROM @adv;

        SET @advertencias = (SELECT COUNT(*) FROM etl.rechazo WHERE id_carga = @id_carga AND severidad = ''Advertencia'');

        DECLARE @porcentaje decimal(5, 2) =
            CASE WHEN ISNULL(@leidas, 0) = 0 THEN 0 ELSE CAST(ROUND(@rechazadas * 100.0 / @leidas, 2) AS decimal(5, 2)) END;

        UPDATE etl.carga
        SET filas_leidas = ISNULL(@leidas, 0), filas_rechazadas = ISNULL(@rechazadas, 0),
            advertencias = @advertencias, porcentaje_rechazo = @porcentaje
        WHERE id = @id_carga;

        SELECT ISNULL(@leidas, 0) AS filas_leidas, ISNULL(@rechazadas, 0) AS filas_rechazadas,
               @advertencias AS advertencias, @porcentaje AS porcentaje_rechazo;
    END');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261011020802_ValidacionDuplicados'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261011020802_ValidacionDuplicados', N'10.0.12');
END;

COMMIT;
GO

