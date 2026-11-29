# SBI-PE · Business Intelligence para inventarios de Pharma Elite S.A.C.

Aplicación web en C# (ASP.NET Core MVC sobre .NET 10) para el análisis y control de los inventarios
de Pharma Elite S.A.C. Proyecto de tesis y del curso Capstone Project Sistemas (UPN, 2026-2):
«Implementación de una solución de Business Intelligence para el análisis y control de inventarios
de la empresa Pharma Elite S.A.C., Lima, 2026». Autor: Miguel Angel Figueroa Valero.

Alcance: los cuatro sprints del backlog (97 puntos): integración de datos, control de existencias y
administración, análisis del inventario e indicadores de gestión. Versión `v1.0.0`.

## Qué hace

- **Migra y sincroniza** desde la base MySQL `latgroup` (solo lectura) los productos, lotes, stock,
  movimientos y catálogos hacia SQL Server, con validaciones, rechazos con motivo y simulación.
  También importa archivos `.xlsx` o `.csv` con la plantilla del Sprint 1.
- **Usuarios y perfiles:** solicitud pública de cuenta con aprobación del administrador, alta
  directa, seis perfiles y una matriz de permisos editable.
- **Mantenimiento:** productos, lotes con su stock por almacén y catálogos, según el perfil, con
  auditoría de cada cambio.
- **Reportes por perfil** (operativos, de control y de administración), cada uno con sus
  indicadores en la parte superior: stock consolidado, bajo mínimo, vencimientos, disponibilidad,
  conteo físico y exactitud, historial de cargas, auditoría y usuarios.
- **Análisis del inventario:** rotación por días de inventario, sobreinventario y sugerencia de
  reposición, calculados con las ventas menos las devoluciones del periodo (sin modelos predictivos).
- **Tablero de indicadores de gestión** (R12): quiebres de stock del periodo, disponibilidad, exactitud
  del último conteo cerrado, sobreinventario, rotación, alertas, vencimientos y tiempo de los reportes.
- **Exportación:** cada reporte se exporta a Excel con sus filtros, columnas e indicadores, y se imprime
  o guarda en PDF desde el navegador; sin el permiso de costos, el archivo no lleva valores en soles.
- **Cortes históricos** en un esquema estrella (`dw`) para los reportes por fecha y para Power BI.

## Requisitos

| Componente | Versión |
|---|---|
| SDK de .NET | 10 (probado con 10.0.401) |
| SQL Server | 2025 Express, instancia `DESKTOP-F1JOSS0\SQLEXPRESS`, autenticación de Windows |
| MySQL | 8.0 con una **copia local** de `latgroup` y el usuario de solo lectura `sbi_lectura` |
| IDE (opcional) | Visual Studio 2026 Community (Visual Studio 2022 no compila `net10.0`) |
| Power BI Desktop (opcional) | Para el informe sobre el esquema `dw` |

## Instalación

```powershell
git clone <repositorio> sbi-pharma-elite
cd sbi-pharma-elite
dotnet tool restore
dotnet build
```

### Base de datos

En desarrollo la aplicación crea y actualiza la base `PharmaElite_SBI` al iniciar
(`BaseDatos:AplicarMigracionesAlIniciar` en `appsettings.Development.json`). Para crearla desde
SQL Server Management Studio sigue `database/LEEME.md` (`00_crear_base.sql` y `PharmaElite_SBI.sql`).

### Configuración con `user-secrets`

Las cadenas de conexión y las claves iniciales **no** están en ningún archivo versionado. Configúralas
en una terminal propia (los valores entre `<>` son tuyos):

```powershell
dotnet user-secrets set "ConnectionStrings:Sbi" "Server=DESKTOP-F1JOSS0\SQLEXPRESS;Database=PharmaElite_SBI;Trusted_Connection=True;TrustServerCertificate=True" --project src/SBI.Web
dotnet user-secrets set "ConnectionStrings:Latgroup" "Server=localhost;Database=latgroup;User ID=sbi_lectura;Password=<clave>" --project src/SBI.Web
dotnet user-secrets set "Semilla:ClaveAdministrador" "<clave inicial de admin>" --project src/SBI.Web
dotnet user-secrets set "Semilla:ClaveDemo" "<clave de los usuarios de demostración>" --project src/SBI.Web
```

La consola `SBI.Migracion` necesita las dos cadenas de conexión: repite los dos primeros comandos con
`--project src/SBI.Migracion`. La aplicación no usa la cuenta `sa`: en desarrollo se conecta con
autenticación de Windows y, en un equipo de la empresa, con el usuario `sbi_app`
(`database/seguridad/usuarios_bd.sql`).

## Ejecución

```powershell
dotnet run --project src/SBI.Web
```

Abre la dirección que muestra la consola. Si el navegador no confía en el certificado HTTPS de
desarrollo, ejecuta una vez `dotnet dev-certs https --trust` (Windows pedirá confirmación).

- **Primer ingreso:** usuario `admin` con la clave de `Semilla:ClaveAdministrador`; el sistema pide
  cambiarla.
- **Usuarios de demostración** (solo en desarrollo), uno por perfil: `jalmacen`, `compras`, `ventas`,
  `gerencia` y `consulta`, con la clave de `Semilla:ClaveDemo`:

  ```powershell
  dotnet run --project src/SBI.Web -- --sembrar-demo
  ```

- **Si se perdió la clave de `admin`** (solo en desarrollo): guarda una clave temporal nueva en
  `Semilla:ClaveAdministrador` y ejecuta el comando siguiente. Reactiva y desbloquea la cuenta, y pedirá
  cambiar la clave al ingresar:

  ```powershell
  dotnet user-secrets set "Semilla:ClaveAdministrador" "<clave temporal>" --project src/SBI.Web
  dotnet run --project src/SBI.Web -- --restablecer-admin
  ```

### Migración y sincronización con `latgroup`

```powershell
dotnet run --project src/SBI.Migracion -- analizar
dotnet run --project src/SBI.Migracion -- migrar --modo completo --simular
dotnet run --project src/SBI.Migracion -- migrar --modo completo
dotnet run --project src/SBI.Migracion -- migrar --modo incremental
dotnet run --project src/SBI.Migracion -- conciliar
```

La consola verifica antes de leer que la cuenta de MySQL solo tenga `SELECT` y `SHOW VIEW`. Para
programar la sincronización diaria con el Programador de tareas de Windows, revisa y ejecuta
`scripts/programar-sincronizacion.ps1`. Desde la web, «Cargas de datos» permite sincronizar (con
opción de simular) e importar archivos.

## Estructura

```
SBI.PharmaElite.slnx
├── src/SBI.Dominio           Entidades, enumeraciones, reglas puras, permisos, perfiles y catálogo de reportes
├── src/SBI.Infraestructura   DbContext, migraciones, cargas (latgroup y archivos), consultas, mantenimiento,
│                             conteos, seguridad y auditoría
├── src/SBI.Web               Controladores, vistas, áreas Admin y Catalogos, indicadores, seguridad
├── src/SBI.Migracion         Consola: analizar, migrar (completo, incremental, simulado) y conciliar
├── tests/SBI.Pruebas         Pruebas unitarias y de integración (xUnit, Mvc.Testing, AngleSharp)
├── database/                 Script completo para SSMS, fuentes SQL (vistas, procedimientos) y usuarios de base
├── docs/                     Requisitos, decisiones, modelo de datos, análisis de latgroup, pruebas y guías
├── scripts/                  Programación de la sincronización diaria
└── referencia/sbi-python/datos/muestras/  Archivos de muestra del Sprint 1 que usan las pruebas
```

Una sola base, `PharmaElite_SBI`, con cinco esquemas: `seg` (seguridad, parámetros y auditoría),
`inv` (datos vigentes), `etl` (cargas y staging), `dw` (esquema estrella) y `rpt` (catálogo y
registro de reportes). Diseño en `docs/MODELO_DATOS.md` y decisiones en `docs/DECISIONES.md`.

## Pruebas

```powershell
dotnet test
```

Las pruebas de integración crean la base temporal `PharmaElite_SBI_Test` y la eliminan al terminar;
no tocan `PharmaElite_SBI`. Resultado actual: **486 pruebas correctas** en siete tipos, que se ejecutan por separado:

```powershell
dotnet test --filter "Tipo=Unitaria"      # 219: reglas y componentes aislados
dotnet test --filter "Tipo=Integracion"   # 67: con SQL Server real
dotnet test --filter "Tipo=Funcional"     # 168: la web de punta a punta (91 de aceptación: HUxx_CAy)
dotnet test --filter "Tipo=Selenium"      # 5: Microsoft Edge real controlado con Selenium WebDriver
dotnet test --filter "Tipo=Seguridad"     # 25: permisos, bloqueo, cabeceras e indicadores arriba
dotnet test --filter "Tipo=Carga"         # 1: 10 usuarios concurrentes, 200 solicitudes
dotnet test --filter "Tipo=Estres"        # 1: 10, 25 y 50 usuarios concurrentes, 850 solicitudes
```

Las de Selenium necesitan Microsoft Edge (la primera vez, Selenium Manager descarga su controlador). Para ver el
navegador trabajar: `$env:SBI_SELENIUM_VISIBLE = "1"` y, opcional, `$env:SBI_SELENIUM_PAUSA_MS = "800"`.

Evidencias y resultados en `docs/EVIDENCIAS_PRUEBAS.md` y `docs/evidencias/pruebas/`; relación historia → criterio →
prueba en `docs/TRAZABILIDAD_PRUEBAS.md`. Guía para demostrarlas en `docs/MANUAL_DEMOSTRACION_PRUEBAS.md`.

## Documentación

| Documento | Contenido |
|---|---|
| `docs/MANUAL_USUARIO.md` | Guía breve de uso por perfil |
| `docs/GUIA_DEMOSTRACION.md` | Guion de 15 minutos para la sustentación final, con los cuatro sprints |
| `docs/GUIA_POWERBI.md` | Cómo pasar el informe del Sprint 1 a `PharmaElite_SBI` |
| `docs/TRAZABILIDAD_PRUEBAS.md` | Historia → criterio → prueba → resultado; requisito → componente |
| `docs/EVIDENCIAS_PRUEBAS.md` | Resultados por tipo de prueba, prueba de carga y rendimiento con datos reales |
| `docs/DIAGRAMA_ER.md` | Diagramas entidad-relación de los cinco esquemas, generados de la base real |
| `docs/MANUAL_DEMOSTRACION_PRUEBAS.md` | Cómo ejecutar y mostrar las pruebas: preparación, guion de 10 minutos y prueba que falla a propósito |
| `docs/REQUISITOS.md`, `docs/DECISIONES.md`, `docs/MODELO_DATOS.md` | Requisitos, decisiones de diseño y modelo de datos |

## Licencias

Solo bibliotecas con licencia MIT, Apache 2.0, BSD u OFL (DD10, DD25): ASP.NET Core, Entity Framework
Core, MySqlConnector, ClosedXML, Bootstrap, Bootstrap Icons, Chart.js, IBM Plex Sans, xUnit y AngleSharp.
