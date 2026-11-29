# Base de datos `PharmaElite_SBI`

Base de la aplicación SBI-PE en SQL Server Express (`DESKTOP-F1JOSS0\SQLEXPRESS`), con cinco
esquemas: `seg` (seguridad, parámetros y auditoría), `inv` (datos vigentes), `etl` (cargas y
staging), `dw` (esquema estrella por cortes) y `rpt` (catálogo y registro de reportes).
La base del Sprint 1 (`PharmaElite_DW`) no se modifica.

## Contenido de la carpeta

| Archivo | Para qué sirve |
|---|---|
| `00_crear_base.sql` | Crea `PharmaElite_SBI` con collation `Modern_Spanish_CI_AI`, si no existe |
| `PharmaElite_SBI.sql` | Script completo e idempotente (generado por EF Core): tablas, índices, restricciones, vistas, funciones, procedimientos, disparadores y calendario |
| `sql/*.sql` | Fuentes de vistas, funciones, procedimientos y disparadores; las migraciones los ejecutan |
| `seguridad/usuarios_bd.sql` | Opcional: usuarios `sbi_app` y `sbi_powerbi` con contraseñas como variables SQLCMD |
| `latgroup/01_crear_usuario_lectura.sql` | Usuario de solo lectura para la copia local de `latgroup` (MySQL) |

## Crear la base desde SSMS

1. Abre SQL Server Management Studio y conéctate a `DESKTOP-F1JOSS0\SQLEXPRESS` con autenticación
   de Windows.
2. Abre `database/00_crear_base.sql` y ejecútalo (F5). Debe mostrar la collation `Modern_Spanish_CI_AI`.
3. En el selector de base de datos de la barra de herramientas elige `PharmaElite_SBI`.
4. Abre `database/PharmaElite_SBI.sql` y ejecútalo. Puede ejecutarse más de una vez: solo aplica lo
   que falta. Las dos advertencias sobre la longitud de `pk_usuario_login` y `pk_usuario_token` son
   normales en ASP.NET Core Identity.
5. Los perfiles, permisos, parámetros, catálogo de reportes y el usuario `admin` los crea la
   aplicación la primera vez que se inicia (`dotnet run --project src/SBI.Web`).

Desde la consola, el paso 4 equivale a (la opción `-I` activa `QUOTED_IDENTIFIER`, como SSMS):

```powershell
sqlcmd -S "DESKTOP-F1JOSS0\SQLEXPRESS" -E -C -I -b -d PharmaElite_SBI -i database/PharmaElite_SBI.sql -f 65001
```

## Crear o actualizar la base con Entity Framework Core

```powershell
dotnet ef database update -p src/SBI.Infraestructura -s src/SBI.Web
```

En el entorno de desarrollo la aplicación también aplica las migraciones pendientes al iniciar
(`BaseDatos:AplicarMigracionesAlIniciar` en `appsettings.Development.json`).

## Regenerar el script para SSMS

Después de cambiar el modelo o los archivos de `sql/` (con una migración nueva):

```powershell
dotnet ef migrations script --idempotent -p src/SBI.Infraestructura -s src/SBI.Web -o database/PharmaElite_SBI.sql
```

## Objetos principales

| Objeto | Descripción |
|---|---|
| `inv.vw_stock_lote` | Stock por lote activo y almacén, con vencimiento, días restantes, cantidad disponible y valor |
| `inv.fn_stock_producto(@id_almacen)` · `inv.vw_stock_producto` | Stock total y disponible por producto, estado del stock, valor y vencimiento más próximo |
| `etl.usp_validar_carga` | Validaciones de las cargas (REQUISITOS §7.5) y registro de rechazos |
| `etl.usp_distribuir_archivo` | Reparte el archivo del Sprint 1 en las tablas de staging por entidad |
| `etl.usp_aplicar_carga` | Aplica la carga con umbrales, propiedad de los datos y modo simulado |
| `dw.usp_generar_corte` · `dw.usp_registrar_conteo` | Cortes del inventario y conteos cerrados en el esquema estrella |
| `dw.vw_stock_vigente` | Último corte por producto, con las columnas de la vista del Sprint 1 (Power BI) |
| `dw.vw_historico_stock` · `dw.vw_exactitud_conteo` | Historia por corte y exactitud por conteo |
| `inv.tr_conteo_inmutable` · `inv.tr_conteo_detalle_inmutable` | Impiden modificar un conteo cerrado |
