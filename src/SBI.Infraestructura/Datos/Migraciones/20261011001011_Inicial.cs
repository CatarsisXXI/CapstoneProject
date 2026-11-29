using System;
using Microsoft.EntityFrameworkCore.Migrations;
using SBI.Infraestructura.Datos;

#nullable disable

namespace SBI.Infraestructura.Datos.Migraciones
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "inv");

            migrationBuilder.EnsureSchema(
                name: "seg");

            migrationBuilder.EnsureSchema(
                name: "etl");

            migrationBuilder.EnsureSchema(
                name: "rpt");

            migrationBuilder.EnsureSchema(
                name: "dw");

            migrationBuilder.CreateTable(
                name: "almacen",
                schema: "inv",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    tipo = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    cuenta_disponible = table.Column<bool>(type: "bit", nullable: false),
                    activo = table.Column<bool>(type: "bit", nullable: false),
                    origen = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    id_origen = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    fecha_creacion = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    fecha_modificacion = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_almacen", x => x.id);
                    table.CheckConstraint("ck_almacen_origen", "[origen] IN ('LATGROUP', 'ARCHIVO', 'SBI')");
                    table.CheckConstraint("ck_almacen_tipo", "[tipo] IN ('APROBADOS', 'CUARENTENA', 'CONTRAMUESTRA', 'DEVOLUCIONES', 'BAJAS', 'OTRO')");
                });

            migrationBuilder.CreateTable(
                name: "auditoria",
                schema: "seg",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    fecha_hora = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    id_usuario = table.Column<int>(type: "int", nullable: true),
                    nombre_usuario = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    accion = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    entidad = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    id_registro = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    valores_anteriores = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    valores_nuevos = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    direccion_ip = table.Column<string>(type: "varchar(45)", unicode: false, maxLength: 45, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_auditoria", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "categoria",
                schema: "inv",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    descripcion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    activo = table.Column<bool>(type: "bit", nullable: false),
                    origen = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    id_origen = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    fecha_creacion = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    fecha_modificacion = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_categoria", x => x.id);
                    table.CheckConstraint("ck_categoria_origen", "[origen] IN ('LATGROUP', 'ARCHIVO', 'SBI')");
                });

            migrationBuilder.CreateTable(
                name: "consulta",
                schema: "rpt",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    fecha_hora = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    id_usuario = table.Column<int>(type: "int", nullable: true),
                    codigo_reporte = table.Column<string>(type: "char(3)", nullable: false),
                    filtros = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    duracion_ms = table.Column<int>(type: "int", nullable: false),
                    filas = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_consulta", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "dim_almacen",
                schema: "dw",
                columns: table => new
                {
                    id_almacen = table.Column<int>(type: "int", nullable: false),
                    codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    tipo = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_dim_almacen", x => x.id_almacen);
                });

            migrationBuilder.CreateTable(
                name: "dim_producto",
                schema: "dw",
                columns: table => new
                {
                    id_producto = table.Column<int>(type: "int", nullable: false),
                    codigo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    categoria = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    laboratorio = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    unidad_medida = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    presentacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_dim_producto", x => x.id_producto);
                });

            migrationBuilder.CreateTable(
                name: "dim_proveedor",
                schema: "dw",
                columns: table => new
                {
                    id_proveedor = table.Column<int>(type: "int", nullable: false),
                    ruc = table.Column<string>(type: "char(11)", nullable: true),
                    razon_social = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_dim_proveedor", x => x.id_proveedor);
                });

            migrationBuilder.CreateTable(
                name: "dim_tiempo",
                schema: "dw",
                columns: table => new
                {
                    id_fecha = table.Column<int>(type: "int", nullable: false),
                    fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    dia = table.Column<byte>(type: "tinyint", nullable: false),
                    mes = table.Column<byte>(type: "tinyint", nullable: false),
                    nombre_mes = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    trimestre = table.Column<byte>(type: "tinyint", nullable: false),
                    anio = table.Column<short>(type: "smallint", nullable: false),
                    dia_semana = table.Column<byte>(type: "tinyint", nullable: false),
                    nombre_dia = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    es_fin_de_semana = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_dim_tiempo", x => x.id_fecha);
                });

            migrationBuilder.CreateTable(
                name: "laboratorio",
                schema: "inv",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    activo = table.Column<bool>(type: "bit", nullable: false),
                    origen = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    id_origen = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    fecha_creacion = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    fecha_modificacion = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_laboratorio", x => x.id);
                    table.CheckConstraint("ck_laboratorio_origen", "[origen] IN ('LATGROUP', 'ARCHIVO', 'SBI')");
                });

            migrationBuilder.CreateTable(
                name: "parametro",
                schema: "seg",
                columns: table => new
                {
                    clave = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    valor = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    tipo = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    descripcion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    fecha_modificacion = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    modificado_por = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_parametro", x => x.clave);
                    table.CheckConstraint("ck_parametro_tipo", "[tipo] IN ('entero', 'decimal', 'texto')");
                });

            migrationBuilder.CreateTable(
                name: "proveedor",
                schema: "inv",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ruc = table.Column<string>(type: "char(11)", nullable: true),
                    razon_social = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    activo = table.Column<bool>(type: "bit", nullable: false),
                    origen = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    id_origen = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    fecha_creacion = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    fecha_modificacion = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_proveedor", x => x.id);
                    table.CheckConstraint("ck_proveedor_origen", "[origen] IN ('LATGROUP', 'ARCHIVO', 'SBI')");
                    table.CheckConstraint("ck_proveedor_ruc", "[ruc] IS NULL OR (LEN([ruc]) = 11 AND [ruc] NOT LIKE '%[^0-9]%')");
                });

            migrationBuilder.CreateTable(
                name: "reporte",
                schema: "rpt",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    codigo = table.Column<string>(type: "char(3)", nullable: false),
                    nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    descripcion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    tipo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ruta = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    permiso = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    sprint = table.Column<byte>(type: "tinyint", nullable: false),
                    orden = table.Column<int>(type: "int", nullable: false),
                    activo = table.Column<bool>(type: "bit", nullable: false),
                    historias = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_reporte", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "rol",
                schema: "seg",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    descripcion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    es_sistema = table.Column<bool>(type: "bit", nullable: false),
                    orden = table.Column<int>(type: "int", nullable: false),
                    name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    normalized_name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    concurrency_stamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rol", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "stg_almacen",
                schema: "etl",
                columns: table => new
                {
                    id_stg = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    codigo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    nombre = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    tipo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    activo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    id_carga = table.Column<int>(type: "int", nullable: false),
                    fila = table.Column<int>(type: "int", nullable: false),
                    clave_origen = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    motivo_rechazo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    id_destino = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_stg_almacen", x => x.id_stg);
                });

            migrationBuilder.CreateTable(
                name: "stg_categoria",
                schema: "etl",
                columns: table => new
                {
                    id_stg = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nombre = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    activo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    id_carga = table.Column<int>(type: "int", nullable: false),
                    fila = table.Column<int>(type: "int", nullable: false),
                    clave_origen = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    motivo_rechazo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    id_destino = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_stg_categoria", x => x.id_stg);
                });

            migrationBuilder.CreateTable(
                name: "stg_inventario",
                schema: "etl",
                columns: table => new
                {
                    id_stg = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    codigo_producto = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    nombre_producto = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    categoria = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    presentacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    unidad_medida = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    laboratorio = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    codigo_proveedor = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    proveedor = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ruc_proveedor = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    almacen = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    lote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    fecha_vencimiento = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    stock_actual = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    stock_minimo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    stock_maximo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    costo_unitario = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    id_carga = table.Column<int>(type: "int", nullable: false),
                    fila = table.Column<int>(type: "int", nullable: false),
                    clave_origen = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    motivo_rechazo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    id_destino = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_stg_inventario", x => x.id_stg);
                });

            migrationBuilder.CreateTable(
                name: "stg_laboratorio",
                schema: "etl",
                columns: table => new
                {
                    id_stg = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nombre = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    activo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    id_carga = table.Column<int>(type: "int", nullable: false),
                    fila = table.Column<int>(type: "int", nullable: false),
                    clave_origen = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    motivo_rechazo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    id_destino = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_stg_laboratorio", x => x.id_stg);
                });

            migrationBuilder.CreateTable(
                name: "stg_lote",
                schema: "etl",
                columns: table => new
                {
                    id_stg = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    clave_producto = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    numero_lote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    fecha_fabricacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    fecha_vencimiento = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    clave_proveedor = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    costo_unitario = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    fuente_costo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    estado = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    id_carga = table.Column<int>(type: "int", nullable: false),
                    fila = table.Column<int>(type: "int", nullable: false),
                    clave_origen = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    motivo_rechazo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    id_destino = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_stg_lote", x => x.id_stg);
                });

            migrationBuilder.CreateTable(
                name: "stg_movimiento",
                schema: "etl",
                columns: table => new
                {
                    id_stg = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    fecha = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    clave_lote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    clave_almacen = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    tipo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    cantidad = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    documento_referencia = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    id_carga = table.Column<int>(type: "int", nullable: false),
                    fila = table.Column<int>(type: "int", nullable: false),
                    clave_origen = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    motivo_rechazo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    id_destino = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_stg_movimiento", x => x.id_stg);
                });

            migrationBuilder.CreateTable(
                name: "stg_producto",
                schema: "etl",
                columns: table => new
                {
                    id_stg = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    codigo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    nombre = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    clave_categoria = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    clave_laboratorio = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    clave_unidad_medida = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    clave_proveedor = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    presentacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    concentracion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    registro_sanitario = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    principio_activo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    stock_minimo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    stock_maximo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    activo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    id_carga = table.Column<int>(type: "int", nullable: false),
                    fila = table.Column<int>(type: "int", nullable: false),
                    clave_origen = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    motivo_rechazo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    id_destino = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_stg_producto", x => x.id_stg);
                });

            migrationBuilder.CreateTable(
                name: "stg_proveedor",
                schema: "etl",
                columns: table => new
                {
                    id_stg = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ruc = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    razon_social = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    activo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    id_carga = table.Column<int>(type: "int", nullable: false),
                    fila = table.Column<int>(type: "int", nullable: false),
                    clave_origen = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    motivo_rechazo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    id_destino = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_stg_proveedor", x => x.id_stg);
                });

            migrationBuilder.CreateTable(
                name: "stg_stock",
                schema: "etl",
                columns: table => new
                {
                    id_stg = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    clave_lote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    clave_almacen = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    cantidad = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    id_carga = table.Column<int>(type: "int", nullable: false),
                    fila = table.Column<int>(type: "int", nullable: false),
                    clave_origen = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    motivo_rechazo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    id_destino = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_stg_stock", x => x.id_stg);
                });

            migrationBuilder.CreateTable(
                name: "stg_unidad_medida",
                schema: "etl",
                columns: table => new
                {
                    id_stg = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    codigo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    nombre = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    activo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    id_carga = table.Column<int>(type: "int", nullable: false),
                    fila = table.Column<int>(type: "int", nullable: false),
                    clave_origen = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    motivo_rechazo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    id_destino = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_stg_unidad_medida", x => x.id_stg);
                });

            migrationBuilder.CreateTable(
                name: "unidad_medida",
                schema: "inv",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    codigo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    nombre = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    activo = table.Column<bool>(type: "bit", nullable: false),
                    origen = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    id_origen = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    fecha_creacion = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    fecha_modificacion = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_unidad_medida", x => x.id);
                    table.CheckConstraint("ck_unidad_medida_origen", "[origen] IN ('LATGROUP', 'ARCHIVO', 'SBI')");
                });

            migrationBuilder.CreateTable(
                name: "usuario",
                schema: "seg",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nombre_completo = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    area = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    cargo = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    estado = table.Column<byte>(type: "tinyint", nullable: false),
                    motivo_solicitud = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    motivo_rechazo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    debe_cambiar_clave = table.Column<bool>(type: "bit", nullable: false),
                    fecha_registro = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    fecha_aprobacion = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    id_aprobado_por = table.Column<int>(type: "int", nullable: true),
                    ultimo_acceso = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    user_name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    normalized_user_name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    normalized_email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    email_confirmed = table.Column<bool>(type: "bit", nullable: false),
                    password_hash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    security_stamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    concurrency_stamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    phone_number = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    phone_number_confirmed = table.Column<bool>(type: "bit", nullable: false),
                    two_factor_enabled = table.Column<bool>(type: "bit", nullable: false),
                    lockout_end = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    lockout_enabled = table.Column<bool>(type: "bit", nullable: false),
                    access_failed_count = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_usuario", x => x.id);
                    table.CheckConstraint("ck_usuario_estado", "[estado] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "fk_usuario_usuario_id_aprobado_por",
                        column: x => x.id_aprobado_por,
                        principalSchema: "seg",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "hecho_conteo",
                schema: "dw",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    id_conteo = table.Column<int>(type: "int", nullable: false),
                    id_fecha = table.Column<int>(type: "int", nullable: false),
                    id_producto = table.Column<int>(type: "int", nullable: false),
                    id_almacen = table.Column<int>(type: "int", nullable: false),
                    numero_lote = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    stock_sistema = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    cantidad_contada = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    diferencia_absoluta = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_hecho_conteo", x => x.id);
                    table.ForeignKey(
                        name: "fk_hecho_conteo_dim_almacen_id_almacen",
                        column: x => x.id_almacen,
                        principalSchema: "dw",
                        principalTable: "dim_almacen",
                        principalColumn: "id_almacen",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_hecho_conteo_dim_producto_id_producto",
                        column: x => x.id_producto,
                        principalSchema: "dw",
                        principalTable: "dim_producto",
                        principalColumn: "id_producto",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_hecho_conteo_dim_tiempo_id_fecha",
                        column: x => x.id_fecha,
                        principalSchema: "dw",
                        principalTable: "dim_tiempo",
                        principalColumn: "id_fecha",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "rol_claim",
                schema: "seg",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    role_id = table.Column<int>(type: "int", nullable: false),
                    claim_type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    claim_value = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rol_claim", x => x.id);
                    table.ForeignKey(
                        name: "fk_rol_claim_rol_role_id",
                        column: x => x.role_id,
                        principalSchema: "seg",
                        principalTable: "rol",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "producto",
                schema: "inv",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    codigo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    id_categoria = table.Column<int>(type: "int", nullable: false),
                    id_laboratorio = table.Column<int>(type: "int", nullable: true),
                    id_unidad_medida = table.Column<int>(type: "int", nullable: false),
                    id_proveedor = table.Column<int>(type: "int", nullable: true),
                    presentacion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    concentracion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    registro_sanitario = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    principio_activo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    stock_minimo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    stock_maximo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    activo = table.Column<bool>(type: "bit", nullable: false),
                    modificado_en_sbi = table.Column<bool>(type: "bit", nullable: false),
                    version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    origen = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    id_origen = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    fecha_creacion = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    fecha_modificacion = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_producto", x => x.id);
                    table.CheckConstraint("ck_producto_origen", "[origen] IN ('LATGROUP', 'ARCHIVO', 'SBI')");
                    table.CheckConstraint("ck_producto_stock_maximo", "[stock_maximo] IS NULL OR [stock_maximo] >= [stock_minimo]");
                    table.CheckConstraint("ck_producto_stock_minimo", "[stock_minimo] >= 0");
                    table.ForeignKey(
                        name: "fk_producto_categoria_id_categoria",
                        column: x => x.id_categoria,
                        principalSchema: "inv",
                        principalTable: "categoria",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_producto_laboratorio_id_laboratorio",
                        column: x => x.id_laboratorio,
                        principalSchema: "inv",
                        principalTable: "laboratorio",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_producto_proveedor_id_proveedor",
                        column: x => x.id_proveedor,
                        principalSchema: "inv",
                        principalTable: "proveedor",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_producto_unidad_medida_id_unidad_medida",
                        column: x => x.id_unidad_medida,
                        principalSchema: "inv",
                        principalTable: "unidad_medida",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "carga",
                schema: "etl",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    tipo = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    origen = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    simulada = table.Column<bool>(type: "bit", nullable: false),
                    fecha_inicio = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    fecha_fin = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    id_usuario = table.Column<int>(type: "int", nullable: true),
                    usuario_sistema = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    filas_leidas = table.Column<int>(type: "int", nullable: false),
                    filas_insertadas = table.Column<int>(type: "int", nullable: false),
                    filas_actualizadas = table.Column<int>(type: "int", nullable: false),
                    filas_rechazadas = table.Column<int>(type: "int", nullable: false),
                    advertencias = table.Column<int>(type: "int", nullable: false),
                    porcentaje_rechazo = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    productos_fuente = table.Column<int>(type: "int", nullable: true),
                    estado = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    mensaje = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_carga", x => x.id);
                    table.CheckConstraint("ck_carga_estado", "[estado] IN ('En proceso', 'Completada', 'Fallida', 'Simulada')");
                    table.CheckConstraint("ck_carga_tipo", "[tipo] IN ('MIGRACION_COMPLETA', 'SINCRONIZACION', 'ARCHIVO')");
                    table.ForeignKey(
                        name: "fk_carga_usuario_id_usuario",
                        column: x => x.id_usuario,
                        principalSchema: "seg",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "conteo",
                schema: "inv",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    fecha_conteo = table.Column<DateOnly>(type: "date", nullable: false),
                    id_almacen = table.Column<int>(type: "int", nullable: false),
                    estado = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    observacion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    id_usuario_responsable = table.Column<int>(type: "int", nullable: false),
                    fecha_apertura = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    fecha_cierre = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    id_usuario_cierre = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_conteo", x => x.id);
                    table.CheckConstraint("ck_conteo_estado", "[estado] IN ('Abierto', 'Cerrado')");
                    table.ForeignKey(
                        name: "fk_conteo_almacen_id_almacen",
                        column: x => x.id_almacen,
                        principalSchema: "inv",
                        principalTable: "almacen",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_conteo_usuario_id_usuario_cierre",
                        column: x => x.id_usuario_cierre,
                        principalSchema: "seg",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_conteo_usuario_id_usuario_responsable",
                        column: x => x.id_usuario_responsable,
                        principalSchema: "seg",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "usuario_claim",
                schema: "seg",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    claim_type = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    claim_value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_usuario_claim", x => x.id);
                    table.ForeignKey(
                        name: "fk_usuario_claim_usuario_user_id",
                        column: x => x.user_id,
                        principalSchema: "seg",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "usuario_login",
                schema: "seg",
                columns: table => new
                {
                    login_provider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    provider_key = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    provider_display_name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    user_id = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_usuario_login", x => new { x.login_provider, x.provider_key });
                    table.ForeignKey(
                        name: "fk_usuario_login_usuario_user_id",
                        column: x => x.user_id,
                        principalSchema: "seg",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "usuario_rol",
                schema: "seg",
                columns: table => new
                {
                    user_id = table.Column<int>(type: "int", nullable: false),
                    role_id = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_usuario_rol", x => new { x.user_id, x.role_id });
                    table.ForeignKey(
                        name: "fk_usuario_rol_rol_role_id",
                        column: x => x.role_id,
                        principalSchema: "seg",
                        principalTable: "rol",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_usuario_rol_usuario_user_id",
                        column: x => x.user_id,
                        principalSchema: "seg",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "usuario_token",
                schema: "seg",
                columns: table => new
                {
                    user_id = table.Column<int>(type: "int", nullable: false),
                    login_provider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_usuario_token", x => new { x.user_id, x.login_provider, x.name });
                    table.ForeignKey(
                        name: "fk_usuario_token_usuario_user_id",
                        column: x => x.user_id,
                        principalSchema: "seg",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "lote",
                schema: "inv",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    id_producto = table.Column<int>(type: "int", nullable: false),
                    numero_lote = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    fecha_fabricacion = table.Column<DateOnly>(type: "date", nullable: true),
                    fecha_vencimiento = table.Column<DateOnly>(type: "date", nullable: true),
                    id_proveedor = table.Column<int>(type: "int", nullable: true),
                    costo_unitario = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    estado = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    motivo_anulacion = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    modificado_en_sbi = table.Column<bool>(type: "bit", nullable: false),
                    version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    origen = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    id_origen = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    fecha_creacion = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    fecha_modificacion = table.Column<DateTime>(type: "datetime2(0)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_lote", x => x.id);
                    table.CheckConstraint("ck_lote_costo", "[costo_unitario] >= 0");
                    table.CheckConstraint("ck_lote_estado", "[estado] IN ('Activo', 'Anulado')");
                    table.CheckConstraint("ck_lote_origen", "[origen] IN ('LATGROUP', 'ARCHIVO', 'SBI')");
                    table.CheckConstraint("ck_lote_vencimiento", "[fecha_vencimiento] IS NULL OR [fecha_fabricacion] IS NULL OR [fecha_vencimiento] >= [fecha_fabricacion]");
                    table.ForeignKey(
                        name: "fk_lote_producto_id_producto",
                        column: x => x.id_producto,
                        principalSchema: "inv",
                        principalTable: "producto",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_lote_proveedor_id_proveedor",
                        column: x => x.id_proveedor,
                        principalSchema: "inv",
                        principalTable: "proveedor",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "corte",
                schema: "dw",
                columns: table => new
                {
                    id_corte = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    fecha_hora = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    id_fecha = table.Column<int>(type: "int", nullable: false),
                    id_carga = table.Column<int>(type: "int", nullable: true),
                    origen = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    usuario = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_corte", x => x.id_corte);
                    table.CheckConstraint("ck_corte_origen", "[origen] IN ('Carga', 'Manual', 'Programado')");
                    table.ForeignKey(
                        name: "fk_corte_carga_id_carga",
                        column: x => x.id_carga,
                        principalSchema: "etl",
                        principalTable: "carga",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_corte_dim_tiempo_id_fecha",
                        column: x => x.id_fecha,
                        principalSchema: "dw",
                        principalTable: "dim_tiempo",
                        principalColumn: "id_fecha",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "diferencia",
                schema: "etl",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    id_carga = table.Column<int>(type: "int", nullable: false),
                    entidad = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    id_registro = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    campo = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    valor_sbi = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    valor_fuente = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_diferencia", x => x.id);
                    table.ForeignKey(
                        name: "fk_diferencia_carga_id_carga",
                        column: x => x.id_carga,
                        principalSchema: "etl",
                        principalTable: "carga",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "rechazo",
                schema: "etl",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    id_carga = table.Column<int>(type: "int", nullable: false),
                    entidad = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    fila = table.Column<int>(type: "int", nullable: false),
                    clave_origen = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    severidad = table.Column<string>(type: "varchar(12)", unicode: false, maxLength: 12, nullable: false),
                    motivo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    valor = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rechazo", x => x.id);
                    table.CheckConstraint("ck_rechazo_severidad", "[severidad] IN ('Rechazo', 'Advertencia')");
                    table.ForeignKey(
                        name: "fk_rechazo_carga_id_carga",
                        column: x => x.id_carga,
                        principalSchema: "etl",
                        principalTable: "carga",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "conteo_detalle",
                schema: "inv",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    id_conteo = table.Column<int>(type: "int", nullable: false),
                    id_lote = table.Column<int>(type: "int", nullable: false),
                    stock_sistema = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    cantidad_contada = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    diferencia = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true, computedColumnSql: "[cantidad_contada] - [stock_sistema]", stored: true),
                    observacion = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_conteo_detalle", x => x.id);
                    table.CheckConstraint("ck_conteo_detalle_cantidad", "[cantidad_contada] IS NULL OR [cantidad_contada] >= 0");
                    table.ForeignKey(
                        name: "fk_conteo_detalle_conteo_id_conteo",
                        column: x => x.id_conteo,
                        principalSchema: "inv",
                        principalTable: "conteo",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_conteo_detalle_lote_id_lote",
                        column: x => x.id_lote,
                        principalSchema: "inv",
                        principalTable: "lote",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "movimiento",
                schema: "inv",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    fecha_hora = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    id_lote = table.Column<int>(type: "int", nullable: false),
                    id_almacen = table.Column<int>(type: "int", nullable: false),
                    tipo = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    cantidad = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    stock_anterior = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    stock_nuevo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    motivo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    documento_referencia = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    id_carga = table.Column<int>(type: "int", nullable: true),
                    id_usuario = table.Column<int>(type: "int", nullable: true),
                    origen = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    id_origen = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_movimiento", x => x.id);
                    table.CheckConstraint("ck_movimiento_cantidad", "[cantidad] > 0");
                    table.CheckConstraint("ck_movimiento_origen", "[origen] IN ('LATGROUP', 'ARCHIVO', 'SBI')");
                    table.CheckConstraint("ck_movimiento_tipo", "[tipo] IN ('INGRESO', 'SALIDA', 'AJUSTE_POSITIVO', 'AJUSTE_NEGATIVO', 'SINCRONIZACION')");
                    table.ForeignKey(
                        name: "fk_movimiento_almacen_id_almacen",
                        column: x => x.id_almacen,
                        principalSchema: "inv",
                        principalTable: "almacen",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_movimiento_carga_id_carga",
                        column: x => x.id_carga,
                        principalSchema: "etl",
                        principalTable: "carga",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_movimiento_lote_id_lote",
                        column: x => x.id_lote,
                        principalSchema: "inv",
                        principalTable: "lote",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_movimiento_usuario_id_usuario",
                        column: x => x.id_usuario,
                        principalSchema: "seg",
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "stock",
                schema: "inv",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    id_lote = table.Column<int>(type: "int", nullable: false),
                    id_almacen = table.Column<int>(type: "int", nullable: false),
                    cantidad = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    fecha_actualizacion = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    origen = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_stock", x => x.id);
                    table.CheckConstraint("ck_stock_cantidad", "[cantidad] >= 0");
                    table.CheckConstraint("ck_stock_origen", "[origen] IN ('LATGROUP', 'ARCHIVO', 'SBI')");
                    table.ForeignKey(
                        name: "fk_stock_almacen_id_almacen",
                        column: x => x.id_almacen,
                        principalSchema: "inv",
                        principalTable: "almacen",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_stock_lote_id_lote",
                        column: x => x.id_lote,
                        principalSchema: "inv",
                        principalTable: "lote",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "hecho_inventario",
                schema: "dw",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    id_corte = table.Column<int>(type: "int", nullable: false),
                    id_fecha = table.Column<int>(type: "int", nullable: false),
                    id_producto = table.Column<int>(type: "int", nullable: false),
                    id_almacen = table.Column<int>(type: "int", nullable: false),
                    id_proveedor = table.Column<int>(type: "int", nullable: true),
                    numero_lote = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    fecha_vencimiento = table.Column<DateOnly>(type: "date", nullable: true),
                    estado_vencimiento = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    cantidad = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    cantidad_disponible = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    stock_minimo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    stock_maximo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    costo_unitario = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    valor = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_hecho_inventario", x => x.id);
                    table.ForeignKey(
                        name: "fk_hecho_inventario_corte_id_corte",
                        column: x => x.id_corte,
                        principalSchema: "dw",
                        principalTable: "corte",
                        principalColumn: "id_corte",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_hecho_inventario_dim_almacen_id_almacen",
                        column: x => x.id_almacen,
                        principalSchema: "dw",
                        principalTable: "dim_almacen",
                        principalColumn: "id_almacen",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_hecho_inventario_dim_producto_id_producto",
                        column: x => x.id_producto,
                        principalSchema: "dw",
                        principalTable: "dim_producto",
                        principalColumn: "id_producto",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_hecho_inventario_dim_proveedor_id_proveedor",
                        column: x => x.id_proveedor,
                        principalSchema: "dw",
                        principalTable: "dim_proveedor",
                        principalColumn: "id_proveedor",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_hecho_inventario_dim_tiempo_id_fecha",
                        column: x => x.id_fecha,
                        principalSchema: "dw",
                        principalTable: "dim_tiempo",
                        principalColumn: "id_fecha",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ux_almacen_codigo",
                schema: "inv",
                table: "almacen",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_almacen_nombre",
                schema: "inv",
                table: "almacen",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_almacen_origen_id_origen",
                schema: "inv",
                table: "almacen",
                columns: new[] { "origen", "id_origen" },
                unique: true,
                filter: "[id_origen] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_auditoria_entidad_id_registro",
                schema: "seg",
                table: "auditoria",
                columns: new[] { "entidad", "id_registro" });

            migrationBuilder.CreateIndex(
                name: "ix_auditoria_fecha_hora",
                schema: "seg",
                table: "auditoria",
                column: "fecha_hora");

            migrationBuilder.CreateIndex(
                name: "ix_carga_fecha_inicio",
                schema: "etl",
                table: "carga",
                column: "fecha_inicio");

            migrationBuilder.CreateIndex(
                name: "ix_carga_id_usuario",
                schema: "etl",
                table: "carga",
                column: "id_usuario");

            migrationBuilder.CreateIndex(
                name: "ux_categoria_nombre",
                schema: "inv",
                table: "categoria",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_categoria_origen_id_origen",
                schema: "inv",
                table: "categoria",
                columns: new[] { "origen", "id_origen" },
                unique: true,
                filter: "[id_origen] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_consulta_codigo_reporte_fecha_hora",
                schema: "rpt",
                table: "consulta",
                columns: new[] { "codigo_reporte", "fecha_hora" });

            migrationBuilder.CreateIndex(
                name: "ix_conteo_id_almacen_fecha_conteo",
                schema: "inv",
                table: "conteo",
                columns: new[] { "id_almacen", "fecha_conteo" });

            migrationBuilder.CreateIndex(
                name: "ix_conteo_id_usuario_cierre",
                schema: "inv",
                table: "conteo",
                column: "id_usuario_cierre");

            migrationBuilder.CreateIndex(
                name: "ix_conteo_id_usuario_responsable",
                schema: "inv",
                table: "conteo",
                column: "id_usuario_responsable");

            migrationBuilder.CreateIndex(
                name: "ix_conteo_detalle_id_lote",
                schema: "inv",
                table: "conteo_detalle",
                column: "id_lote");

            migrationBuilder.CreateIndex(
                name: "ux_conteo_detalle_id_conteo_id_lote",
                schema: "inv",
                table: "conteo_detalle",
                columns: new[] { "id_conteo", "id_lote" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_corte_id_carga",
                schema: "dw",
                table: "corte",
                column: "id_carga");

            migrationBuilder.CreateIndex(
                name: "ix_corte_id_fecha",
                schema: "dw",
                table: "corte",
                column: "id_fecha");

            migrationBuilder.CreateIndex(
                name: "ix_diferencia_id_carga",
                schema: "etl",
                table: "diferencia",
                column: "id_carga");

            migrationBuilder.CreateIndex(
                name: "ux_dim_tiempo_fecha",
                schema: "dw",
                table: "dim_tiempo",
                column: "fecha",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_hecho_conteo_id_almacen",
                schema: "dw",
                table: "hecho_conteo",
                column: "id_almacen");

            migrationBuilder.CreateIndex(
                name: "ix_hecho_conteo_id_conteo",
                schema: "dw",
                table: "hecho_conteo",
                column: "id_conteo");

            migrationBuilder.CreateIndex(
                name: "ix_hecho_conteo_id_fecha",
                schema: "dw",
                table: "hecho_conteo",
                column: "id_fecha");

            migrationBuilder.CreateIndex(
                name: "ix_hecho_conteo_id_producto",
                schema: "dw",
                table: "hecho_conteo",
                column: "id_producto");

            migrationBuilder.CreateIndex(
                name: "ix_hecho_inventario_id_almacen",
                schema: "dw",
                table: "hecho_inventario",
                column: "id_almacen");

            migrationBuilder.CreateIndex(
                name: "ix_hecho_inventario_id_corte",
                schema: "dw",
                table: "hecho_inventario",
                column: "id_corte");

            migrationBuilder.CreateIndex(
                name: "ix_hecho_inventario_id_fecha",
                schema: "dw",
                table: "hecho_inventario",
                column: "id_fecha");

            migrationBuilder.CreateIndex(
                name: "ix_hecho_inventario_id_producto_id_corte",
                schema: "dw",
                table: "hecho_inventario",
                columns: new[] { "id_producto", "id_corte" });

            migrationBuilder.CreateIndex(
                name: "ix_hecho_inventario_id_proveedor",
                schema: "dw",
                table: "hecho_inventario",
                column: "id_proveedor");

            migrationBuilder.CreateIndex(
                name: "ux_laboratorio_nombre",
                schema: "inv",
                table: "laboratorio",
                column: "nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_laboratorio_origen_id_origen",
                schema: "inv",
                table: "laboratorio",
                columns: new[] { "origen", "id_origen" },
                unique: true,
                filter: "[id_origen] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_lote_fecha_vencimiento",
                schema: "inv",
                table: "lote",
                column: "fecha_vencimiento");

            migrationBuilder.CreateIndex(
                name: "ix_lote_id_proveedor",
                schema: "inv",
                table: "lote",
                column: "id_proveedor");

            migrationBuilder.CreateIndex(
                name: "ux_lote_id_producto_numero_lote",
                schema: "inv",
                table: "lote",
                columns: new[] { "id_producto", "numero_lote" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_lote_origen_id_origen",
                schema: "inv",
                table: "lote",
                columns: new[] { "origen", "id_origen" },
                unique: true,
                filter: "[id_origen] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_movimiento_fecha_hora",
                schema: "inv",
                table: "movimiento",
                column: "fecha_hora");

            migrationBuilder.CreateIndex(
                name: "ix_movimiento_id_almacen",
                schema: "inv",
                table: "movimiento",
                column: "id_almacen");

            migrationBuilder.CreateIndex(
                name: "ix_movimiento_id_carga",
                schema: "inv",
                table: "movimiento",
                column: "id_carga");

            migrationBuilder.CreateIndex(
                name: "ix_movimiento_id_lote_fecha_hora",
                schema: "inv",
                table: "movimiento",
                columns: new[] { "id_lote", "fecha_hora" });

            migrationBuilder.CreateIndex(
                name: "ix_movimiento_id_usuario",
                schema: "inv",
                table: "movimiento",
                column: "id_usuario");

            migrationBuilder.CreateIndex(
                name: "ux_movimiento_origen_id_origen",
                schema: "inv",
                table: "movimiento",
                columns: new[] { "origen", "id_origen" },
                unique: true,
                filter: "[id_origen] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_producto_id_categoria",
                schema: "inv",
                table: "producto",
                column: "id_categoria");

            migrationBuilder.CreateIndex(
                name: "ix_producto_id_laboratorio",
                schema: "inv",
                table: "producto",
                column: "id_laboratorio");

            migrationBuilder.CreateIndex(
                name: "ix_producto_id_proveedor",
                schema: "inv",
                table: "producto",
                column: "id_proveedor");

            migrationBuilder.CreateIndex(
                name: "ix_producto_id_unidad_medida",
                schema: "inv",
                table: "producto",
                column: "id_unidad_medida");

            migrationBuilder.CreateIndex(
                name: "ix_producto_nombre",
                schema: "inv",
                table: "producto",
                column: "nombre");

            migrationBuilder.CreateIndex(
                name: "ux_producto_codigo",
                schema: "inv",
                table: "producto",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_producto_origen_id_origen",
                schema: "inv",
                table: "producto",
                columns: new[] { "origen", "id_origen" },
                unique: true,
                filter: "[id_origen] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_proveedor_origen_id_origen",
                schema: "inv",
                table: "proveedor",
                columns: new[] { "origen", "id_origen" },
                unique: true,
                filter: "[id_origen] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_proveedor_ruc",
                schema: "inv",
                table: "proveedor",
                column: "ruc",
                unique: true,
                filter: "[ruc] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_rechazo_id_carga",
                schema: "etl",
                table: "rechazo",
                column: "id_carga");

            migrationBuilder.CreateIndex(
                name: "ux_reporte_codigo",
                schema: "rpt",
                table: "reporte",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_rol_normalized_name",
                schema: "seg",
                table: "rol",
                column: "normalized_name",
                unique: true,
                filter: "[normalized_name] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_rol_claim_role_id_claim_type_claim_value",
                schema: "seg",
                table: "rol_claim",
                columns: new[] { "role_id", "claim_type", "claim_value" });

            migrationBuilder.CreateIndex(
                name: "ix_stg_almacen_id_carga_clave_origen",
                schema: "etl",
                table: "stg_almacen",
                columns: new[] { "id_carga", "clave_origen" });

            migrationBuilder.CreateIndex(
                name: "ix_stg_categoria_id_carga_clave_origen",
                schema: "etl",
                table: "stg_categoria",
                columns: new[] { "id_carga", "clave_origen" });

            migrationBuilder.CreateIndex(
                name: "ix_stg_inventario_id_carga_clave_origen",
                schema: "etl",
                table: "stg_inventario",
                columns: new[] { "id_carga", "clave_origen" });

            migrationBuilder.CreateIndex(
                name: "ix_stg_laboratorio_id_carga_clave_origen",
                schema: "etl",
                table: "stg_laboratorio",
                columns: new[] { "id_carga", "clave_origen" });

            migrationBuilder.CreateIndex(
                name: "ix_stg_lote_id_carga_clave_origen",
                schema: "etl",
                table: "stg_lote",
                columns: new[] { "id_carga", "clave_origen" });

            migrationBuilder.CreateIndex(
                name: "ix_stg_movimiento_id_carga_clave_origen",
                schema: "etl",
                table: "stg_movimiento",
                columns: new[] { "id_carga", "clave_origen" });

            migrationBuilder.CreateIndex(
                name: "ix_stg_producto_id_carga_clave_origen",
                schema: "etl",
                table: "stg_producto",
                columns: new[] { "id_carga", "clave_origen" });

            migrationBuilder.CreateIndex(
                name: "ix_stg_proveedor_id_carga_clave_origen",
                schema: "etl",
                table: "stg_proveedor",
                columns: new[] { "id_carga", "clave_origen" });

            migrationBuilder.CreateIndex(
                name: "ix_stg_stock_id_carga_clave_origen",
                schema: "etl",
                table: "stg_stock",
                columns: new[] { "id_carga", "clave_origen" });

            migrationBuilder.CreateIndex(
                name: "ix_stg_unidad_medida_id_carga_clave_origen",
                schema: "etl",
                table: "stg_unidad_medida",
                columns: new[] { "id_carga", "clave_origen" });

            migrationBuilder.CreateIndex(
                name: "ix_stock_id_almacen",
                schema: "inv",
                table: "stock",
                column: "id_almacen");

            migrationBuilder.CreateIndex(
                name: "ux_stock_id_lote_id_almacen",
                schema: "inv",
                table: "stock",
                columns: new[] { "id_lote", "id_almacen" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_unidad_medida_codigo",
                schema: "inv",
                table: "unidad_medida",
                column: "codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_unidad_medida_origen_id_origen",
                schema: "inv",
                table: "unidad_medida",
                columns: new[] { "origen", "id_origen" },
                unique: true,
                filter: "[id_origen] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_usuario_estado",
                schema: "seg",
                table: "usuario",
                column: "estado");

            migrationBuilder.CreateIndex(
                name: "ix_usuario_id_aprobado_por",
                schema: "seg",
                table: "usuario",
                column: "id_aprobado_por");

            migrationBuilder.CreateIndex(
                name: "ux_usuario_normalized_email",
                schema: "seg",
                table: "usuario",
                column: "normalized_email",
                unique: true,
                filter: "[normalized_email] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_usuario_normalized_user_name",
                schema: "seg",
                table: "usuario",
                column: "normalized_user_name",
                unique: true,
                filter: "[normalized_user_name] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_usuario_claim_user_id",
                schema: "seg",
                table: "usuario_claim",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_usuario_login_user_id",
                schema: "seg",
                table: "usuario_login",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_usuario_rol_role_id",
                schema: "seg",
                table: "usuario_rol",
                column: "role_id");

            // Vistas, funciones, procedimientos, calendario y disparadores (database/sql, recursos incrustados).
            ScriptsSql.Aplicar(migrationBuilder,
                "010_inv_vistas.sql",
                "020_etl_funciones.sql",
                "021_etl_validar_carga.sql",
                "022_etl_distribuir_archivo.sql",
                "023_etl_aplicar_carga.sql",
                "030_dw_procedimientos.sql",
                "040_dw_vistas.sql",
                "050_dw_dim_tiempo.sql",
                "060_inv_disparadores.sql");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            ScriptsSql.Eliminar(migrationBuilder);

            migrationBuilder.DropTable(
                name: "auditoria",
                schema: "seg");

            migrationBuilder.DropTable(
                name: "consulta",
                schema: "rpt");

            migrationBuilder.DropTable(
                name: "conteo_detalle",
                schema: "inv");

            migrationBuilder.DropTable(
                name: "diferencia",
                schema: "etl");

            migrationBuilder.DropTable(
                name: "hecho_conteo",
                schema: "dw");

            migrationBuilder.DropTable(
                name: "hecho_inventario",
                schema: "dw");

            migrationBuilder.DropTable(
                name: "movimiento",
                schema: "inv");

            migrationBuilder.DropTable(
                name: "parametro",
                schema: "seg");

            migrationBuilder.DropTable(
                name: "rechazo",
                schema: "etl");

            migrationBuilder.DropTable(
                name: "reporte",
                schema: "rpt");

            migrationBuilder.DropTable(
                name: "rol_claim",
                schema: "seg");

            migrationBuilder.DropTable(
                name: "stg_almacen",
                schema: "etl");

            migrationBuilder.DropTable(
                name: "stg_categoria",
                schema: "etl");

            migrationBuilder.DropTable(
                name: "stg_inventario",
                schema: "etl");

            migrationBuilder.DropTable(
                name: "stg_laboratorio",
                schema: "etl");

            migrationBuilder.DropTable(
                name: "stg_lote",
                schema: "etl");

            migrationBuilder.DropTable(
                name: "stg_movimiento",
                schema: "etl");

            migrationBuilder.DropTable(
                name: "stg_producto",
                schema: "etl");

            migrationBuilder.DropTable(
                name: "stg_proveedor",
                schema: "etl");

            migrationBuilder.DropTable(
                name: "stg_stock",
                schema: "etl");

            migrationBuilder.DropTable(
                name: "stg_unidad_medida",
                schema: "etl");

            migrationBuilder.DropTable(
                name: "stock",
                schema: "inv");

            migrationBuilder.DropTable(
                name: "usuario_claim",
                schema: "seg");

            migrationBuilder.DropTable(
                name: "usuario_login",
                schema: "seg");

            migrationBuilder.DropTable(
                name: "usuario_rol",
                schema: "seg");

            migrationBuilder.DropTable(
                name: "usuario_token",
                schema: "seg");

            migrationBuilder.DropTable(
                name: "conteo",
                schema: "inv");

            migrationBuilder.DropTable(
                name: "corte",
                schema: "dw");

            migrationBuilder.DropTable(
                name: "dim_almacen",
                schema: "dw");

            migrationBuilder.DropTable(
                name: "dim_producto",
                schema: "dw");

            migrationBuilder.DropTable(
                name: "dim_proveedor",
                schema: "dw");

            migrationBuilder.DropTable(
                name: "lote",
                schema: "inv");

            migrationBuilder.DropTable(
                name: "rol",
                schema: "seg");

            migrationBuilder.DropTable(
                name: "almacen",
                schema: "inv");

            migrationBuilder.DropTable(
                name: "carga",
                schema: "etl");

            migrationBuilder.DropTable(
                name: "dim_tiempo",
                schema: "dw");

            migrationBuilder.DropTable(
                name: "producto",
                schema: "inv");

            migrationBuilder.DropTable(
                name: "usuario",
                schema: "seg");

            migrationBuilder.DropTable(
                name: "categoria",
                schema: "inv");

            migrationBuilder.DropTable(
                name: "laboratorio",
                schema: "inv");

            migrationBuilder.DropTable(
                name: "proveedor",
                schema: "inv");

            migrationBuilder.DropTable(
                name: "unidad_medida",
                schema: "inv");
        }
    }
}
