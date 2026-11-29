# Registro de decisiones de diseño

Cada decisión indica qué se decidió, por qué, qué alternativa se descartó y qué consecuencia tiene.
DD01 a DD13 provienen de los documentos ya entregados (Diseño de Ingeniería y Evidencia de la
revisión del Sprint 1). Desde DD14 corresponden a la versión en C#. Las decisiones nuevas se
agregan al final con el siguiente número libre y la fecha.

## Resumen

| Código | Decisión | Estado |
|---|---|---|
| DD01 | Arquitectura en capas (origen, integración, modelo, presentación) | Vigente |
| DD02 | Modelo dimensional en esquema estrella | Vigente, precisada por DD22 |
| DD03 | Solución de solo lectura sobre las fuentes | Vigente, precisada por DD15 |
| DD04 | Actualización programada, no en tiempo real | Vigente |
| DD05 | Parámetros de negocio configurables | Vigente |
| DD06 | Pantallas distintas según el perfil | Vigente, precisada por DD20 |
| DD07 | Usuarios finales de solo consulta; solo el responsable designado modifica | Vigente, precisada por DD20 |
| DD08 | Dimensión tiempo independiente | Vigente |
| DD09 | Registro histórico de los conteos físicos | Vigente |
| DD10 | Herramientas sin costo de licencia | Vigente, precisada por DD25 |
| DD11 | Aplicación web como capa de acceso | Vigente |
| DD12 | Aplicación en Python con Flask y SQLAlchemy | Reemplazada por DD14 |
| DD13 | Anular la carga si se rechaza más del 20 % de las filas | Vigente |
| DD14 | Reimplementación en C# con ASP.NET Core MVC sobre .NET 10 LTS | Vigente |
| DD15 | `latgroup` (MySQL) como fuente de solo lectura y SQL Server como base de la solución | Vigente |
| DD16 | ETL como proyecto de consola C# y procedimientos almacenados | Vigente |
| DD17 | Propiedad de los datos entre `latgroup` y el SBI | Vigente |
| DD18 | Eliminación física solo sin dependencias | Vigente |
| DD19 | Registro de usuarios con aprobación del administrador | Vigente |
| DD20 | Permisos por perfil y acceso por tipo de reporte | Vigente |
| DD21 | Indicadores en la parte superior como componente reutilizable | Vigente |
| DD22 | Datos vigentes en `inv` y cortes históricos en `dw` | Vigente |
| DD23 | Auditoría automática de cambios | Vigente |
| DD24 | Protección contra extracciones incompletas | Vigente |
| DD25 | Solo bibliotecas de licencia libre | Vigente |
| DD26 | El stock disponible excluye lotes vencidos y anulados | Vigente |
| DD27 | Conteo físico ciego y sin ajuste automático del stock | Vigente |
| DD28 | Refinamiento del backlog con HU16 a HU21 | Vigente |
| DD29 | Universo de la migración: compañía 004 y tipos de ítem 1, 3 y 6 | Vigente |
| DD30 | `karprxla` como fuente de verdad del stock | Vigente |
| DD31 | Tipo de almacén y almacenes que cuentan como disponibles | Vigente, amplía DD26 |
| DD32 | Categorías derivadas del tipo de ítem | Vigente |
| DD33 | Costo unitario del lote | Vigente |
| DD34 | Principio activo en el producto | Vigente |
| DD35 | Tratamiento de datos de `latgroup` en la migración | Vigente |
| DD36 | Ajustes del modelo físico en la Fase 2 | Vigente |
| DD37 | Migraciones al iniciar solo en desarrollo | Vigente |
| DD38 | Reglas operativas del proceso de carga | Vigente |
| DD39 | Decisiones de implementación de la web del Sprint 1 | Vigente |
| DD40 | Decisiones de implementación de la web del Sprint 2 | Vigente |
| DD41 | Medición del tiempo de generación de reportes | Vigente |
| DD42 | Pruebas funcionales en navegador real con Selenium WebDriver | Vigente |
| DD43 | Prueba de estrés con xUnit en lugar de JMeter, K6 o NBomber | Vigente |

## Decisiones heredadas (DD01 a DD13)

- **DD01 · Arquitectura en capas.** Origen de datos, integración, modelo y presentación separados,
  para que un cambio en una fuente solo afecte a la capa de integración. Descartada: solución
  monolítica.
- **DD02 · Esquema estrella.** Tabla de hechos de inventario con dimensiones de producto, almacén,
  proveedor y tiempo. Mejor rendimiento en Power BI y filtros aplicables a todas las medidas.
  Descartados: copo de nieve y tabla plana.
- **DD03 · Solo lectura sobre las fuentes.** El sistema nunca escribe en los datos de origen.
  Cumple la restricción RES04 y mitiga el riesgo RG06.
- **DD04 · Actualización programada.** Al menos una vez al día, mediante un procedimiento que ejecuta
  el usuario o una tarea programada. Descartado: tiempo real.
- **DD05 · Parámetros configurables.** Mínimo, máximo y horizonte de vencimiento no se fijan en el
  código. Cumple RNF02 y da soporte a HU02 y HU03.
- **DD06 · Pantallas según el perfil.** Operativas para almacén, compras y ventas; de gestión para
  la gerencia. Cumple RNF01.
- **DD07 · Usuarios finales de solo consulta.** Solo el responsable designado modifica. Cumple RNF04
  y RNF08.
- **DD08 · Dimensión tiempo independiente.** Calendario propio para analizar periodos completos y
  compararlos. Soporta HU01 CA3 y HU08.
- **DD09 · Conteos históricos.** Cada conteo se guarda con su fecha sin sobrescribir los anteriores.
  Soporta HU14 CA3 y la medición pretest y postest.
- **DD10 · Sin costo de licencia.** Se usan herramientas gratuitas o disponibles en la empresa.
  Cumple RES01 y RNF03.
- **DD11 · Aplicación web como capa de acceso.** Cubre inicio de sesión, perfiles y carga de datos,
  que Power BI Desktop no ofrece. Descartado: solo Power BI Desktop.
- **DD12 · Python con Flask y SQLAlchemy.** Elegida para el Sprint 1 porque permitía ejecutar y
  probar el incremento de inmediato. **Reemplazada por DD14.** El código del Sprint 1 se
  conservó como referencia de comportamiento.
- **DD13 · Umbral de rechazo del 20 %.** Si se rechaza más del 20 % de las filas, la carga se anula
  para que un archivo incompleto no reemplace el inventario vigente. Descartado: aceptar siempre
  las filas válidas.

## Decisiones de la versión en C#

### DD14 · Reimplementación en C# con ASP.NET Core MVC sobre .NET 10 LTS
- **Decisión:** construir la aplicación en C# con ASP.NET Core MVC, Entity Framework Core e
  Identity, sobre .NET 10.
- **Criterios:** coherencia con el ecosistema ya elegido (SQL Server, Visual Studio, Power BI);
  .NET 10 es versión de soporte extendido hasta noviembre de 2028, mientras que .NET 8 y .NET 9
  terminan su soporte el 10 de noviembre de 2026, antes del cierre del proyecto (17/12/2026).
- **Descartadas:** mantener Python con Flask; usar .NET 8 con Visual Studio 2022.
- **Consecuencia:** el IDE debe ser Visual Studio 2026 Community, porque Visual Studio 2022 no
  compila proyectos `net10.0`. También se puede trabajar solo con el SDK y la línea de comandos.

### DD15 · `latgroup` como fuente de solo lectura
- **Decisión:** la base MySQL `latgroup` es la fuente de productos, lotes, stock y catálogos. Se lee
  con un usuario que solo tiene `SELECT`, sobre una copia local; la consola verifica los privilegios
  antes de conectarse y se detiene si la cuenta puede escribir. SQL Server es la base de la solución.
- **Criterios:** proteger el sistema operativo de la empresa (DD03, SD02); evitar digitar de nuevo
  los datos; trabajar con datos reales.
- **Descartada:** que la aplicación lea y escriba directamente en `latgroup`.
- **Consecuencia:** se necesita un proceso de migración y sincronización (HU21) y reglas de
  propiedad de los datos (DD17).

### DD16 · ETL como proyecto de consola C# y procedimientos almacenados
- **Decisión:** la extracción la hace la consola `SBI.Migracion` (proyecto de la misma solución de
  Visual Studio) y la validación y aplicación, procedimientos almacenados del esquema `etl`. La
  sincronización diaria se programa con el Programador de tareas de Windows.
- **Criterios:** se desarrolla y ejecuta en Visual Studio Community, como indicó el docente; SQL
  Server Express no incluye el servicio de Integration Services ni el Agente SQL Server para
  desplegar y programar paquetes SSIS; los procedimientos son visibles y verificables en SSMS.
- **Descartada:** paquetes SSIS.
- **Consecuencia:** la amenaza SD06 del Plan de Seguridad Integral, que menciona paquetes SSIS, se
  cubre con las validaciones de `etl.usp_validar_carga`; conviene actualizar esa redacción.

### DD17 · Propiedad de los datos entre `latgroup` y el SBI
- **Decisión:** cada registro guarda su origen (`LATGROUP`, `ARCHIVO`, `SBI`) y su clave en la fuente.
  - Los datos descriptivos de producto y lote de origen `LATGROUP` se actualizan en cada
    sincronización, salvo que el usuario los haya modificado en el SBI (`modificado_en_sbi`): en ese
    caso no se sobrescriben y la diferencia se informa en el resumen de la carga.
  - El stock de los lotes de origen `LATGROUP` solo cambia por sincronización. Las diferencias
    físicas se registran con el conteo físico (HU14), que mide la exactitud del inventario.
  - Mínimo y máximo pertenecen al SBI: se copian de la fuente solo al insertar el producto.
  - Los registros creados en el SBI nunca los modifica la sincronización.
  - La importación de archivos rechaza filas de productos administrados desde `latgroup`.
- **Criterios:** evitar que una sincronización borre el trabajo de los usuarios y que dos sistemas
  compitan por el mismo dato.
- **Descartadas:** que la fuente siempre gane; que el SBI siempre gane.
- **Consecuencia:** HU18 CA4 y HU21 CA3.

### DD18 · Eliminación física solo sin dependencias
- **Decisión:** «Eliminar» borra el registro solo si nada depende de él. Si tiene dependencias,
  el producto, el catálogo o el usuario se desactivan y el lote se anula, y se explica el motivo.
- **Criterios:** conservar el historial, los cortes y la auditoría que sustentan la medición de la tesis.
- **Descartadas:** borrar siempre; no permitir eliminar.
- **Consecuencia:** HU17 CA3, HU18 CA5, HU19 CA3.

### DD19 · Registro de usuarios con aprobación del administrador
- **Decisión:** el colaborador solicita su cuenta en la pantalla de registro y queda «Pendiente»
  hasta que el administrador la aprueba y le asigna un perfil. El administrador también puede dar de
  alta directamente con contraseña temporal. No se envían correos.
- **Criterios:** solo personal autorizado accede (RNF04); no hay servidor de correo en el proyecto.
- **Descartadas:** registro abierto con acceso inmediato; solo alta por el administrador.
- **Consecuencia:** HU16.

### DD20 · Permisos por perfil y acceso por tipo de reporte
- **Decisión:** los permisos son códigos (`Productos.Editar`, `Reportes.R03.Ver`, …) guardados como
  claims de rol y editables en una matriz. Cada acción del servidor exige su permiso. Los reportes
  se agrupan por tipo: operativos, de control y de administración.
- **Criterios:** precisa DD06 y DD07 con un control más fino y configurable sin programar.
- **Descartada:** permisos fijos por rol escritos en el código.
- **Consecuencia:** HU15 y HU20; el Jefe de Almacén es el responsable designado que modifica datos.

### DD21 · Indicadores en la parte superior
- **Decisión:** un único componente (`IndicadoresViewComponent`) muestra los indicadores de cada
  pantalla, siempre después del encabezado y antes de filtros y contenido. Una prueba automatizada
  verifica ese orden en cada reporte.
- **Criterios:** requisito obligatorio del docente; el usuario ve primero la situación general.
- **Descartada:** indicadores dentro del contenido o al final de la página.
- **Consecuencia:** RNF11.

### DD22 · Datos vigentes en `inv` y cortes históricos en `dw`
- **Decisión:** la aplicación consulta y modifica los datos vigentes en el esquema `inv`. Tras cada
  carga correcta, o a pedido, se guarda un corte en el esquema estrella `dw`.
- **Criterios:** el mantenimiento de datos necesita información en vivo; el análisis por periodos y
  Power BI necesitan historia (DD02).
- **Descartada:** que la aplicación trabaje solo con los cortes, como en el Sprint 1.
- **Consecuencia:** filtro por fecha de corte en R01; base para rotación y quiebres de los sprints 3 y 4.

### DD23 · Auditoría automática de cambios
- **Decisión:** un interceptor de Entity Framework registra en `seg.auditoria` cada inserción,
  modificación y eliminación con usuario, fecha, valores anteriores y nuevos.
- **Criterios:** trazabilidad (RNF10) e integridad de la información (RG06).
- **Descartada:** registrar la auditoría a mano en cada pantalla.
- **Consecuencia:** HU17 CA4 y reporte R07.

### DD24 · Protección contra extracciones incompletas
- **Decisión:** si la fuente devuelve menos del 80 % de los productos de la última carga completada,
  la sincronización se anula.
- **Criterios:** una caída de conexión o una copia incompleta de `latgroup` no debe vaciar el inventario.
- **Descartada:** aceptar siempre lo que devuelve la fuente.
- **Consecuencia:** HU21 CA4; parámetro `MinPorcentajeExtraccion`.

### DD25 · Solo bibliotecas de licencia libre
- **Decisión:** solo paquetes con licencia MIT, Apache 2.0, BSD u OFL. Se excluyen QuestPDF (licencia
  comunitaria condicionada a los ingresos de la empresa) y FluentAssertions 8 o superior (licencia comercial).
- **Criterios:** DD10 y RNF03.
- **Consecuencia:** la exportación a PDF del Sprint 4 (HU12) elegirá una biblioteca que cumpla esta regla.

### DD26 · El stock disponible excluye lotes vencidos y anulados
- **Decisión:** el estado del stock y la disponibilidad se calculan con los lotes activos no vencidos;
  el stock total, que incluye vencidos, se muestra aparte.
- **Criterios:** un medicamento vencido no puede venderse ni contarse como disponible.
- **Descartada:** sumar todos los lotes, como en el Sprint 1.
- **Consecuencia:** HU02 y HU07 reflejan lo que realmente puede despacharse.

### DD27 · Conteo físico ciego y sin ajuste automático
- **Decisión:** al abrir un conteo se fija el stock del sistema; quien cuenta no lo ve; al cerrarlo se
  calculan diferencias y exactitud. El conteo no modifica el stock.
- **Criterios:** evitar el sesgo de quien cuenta y medir la exactitud sin alterarla (variable de la tesis).
- **Descartada:** mostrar el stock mientras se cuenta y ajustar automáticamente.
- **Consecuencia:** HU14 y el indicador de exactitud.

### DD28 · Refinamiento del backlog con HU16 a HU21
- **Decisión:** se agregan seis historias para cumplir los requisitos obligatorios del docente:
  HU16 registro de usuarios (3), HU17 productos (5), HU18 lotes y stock (5), HU19 catálogos (3),
  HU20 acceso a reportes por perfil (3) y HU21 migración desde `latgroup` (8). HU21 va al Sprint 1 y
  las demás al Sprint 2. Se agregan RF14 a RF17, RNF10 y RNF11.
- **Consecuencia:** el backlog pasa de 70 a 97 puntos (Sprint 1: 24; Sprint 2: 37). Deben
  actualizarse el Backlog Inicial, la estimación por puntos de función y el informe.

## Decisiones de la Fase 1 · Análisis de `latgroup` (confirmadas por el autor el 10/10/2026)

### DD29 · Universo de la migración
- **Decisión:** se migra solo la compañía `004` PHARMA ELITE S.A.C. y, de sus ítems, los tipos 1
  Producto, 3 Suministro y 6 Empaque (152 ítems). Se configuran en `appsettings.json` de
  `SBI.Migracion` (`Latgroup:Compania`, `Latgroup:TiposProducto`).
- **Criterios:** `latgroup` comparte la base con `005` INTEGRAL MEDICAL SUPPORT S.A.C.; los
  servicios, anticipos y otros no tienen stock físico.
- **Descartadas:** migrar ambas compañías; migrar solo el tipo Producto.
- **Consecuencia:** todas las consultas filtran por `@compania` y `@tipos`.

### DD30 · `karprxla` como fuente de verdad del stock
- **Decisión:** el stock por lote y almacén se toma de `karprxla`.
- **Criterios:** coincide con el kardex recalculado desde `movidxl` en 1 510 de 1 511 combinaciones;
  `karprod` difiere en 4 pares producto-almacén y `karprxl` en 22 lotes.
- **Descartadas:** `karprod`, `karprxl` y el cálculo desde el kardex.
- **Consecuencia:** la conciliación (Fase 3) compara contra `karprxla`.

### DD31 · Tipo de almacén y almacenes que cuentan como disponibles
- **Decisión:** `inv.almacen` agrega `tipo` (APROBADOS, CUARENTENA, CONTRAMUESTRA, DEVOLUCIONES,
  BAJAS, OTRO), deducido del nombre en `latgroup`, y `cuenta_disponible` (bit). Por defecto cuentan
  como disponibles APROBADOS y OTRO. El stock disponible (DD26) excluye además los almacenes con
  `cuenta_disponible = 0`.
- **Criterios:** un producto en cuarentena, contramuestra, devolución o baja no puede despacharse;
  el 15,6 % de las unidades está en esos almacenes.
- **Descartadas:** contar todo el stock; migrar solo los almacenes aprobados.
- **Consecuencia:** cambia el modelo de `docs/MODELO_DATOS.md` (columnas nuevas) y las vistas
  `inv.vw_stock_lote` y `inv.vw_stock_producto`; el Jefe de Almacén puede cambiar el atributo (HU19).

### DD32 · Categorías derivadas del tipo de ítem
- **Decisión:** los productos con `idcategoria = 0` en `latgroup` (127 de 152) reciben una categoría
  derivada de su tipo de ítem: «Sin clasificar» (Producto), «Suministros» y «Material de empaque».
- **Criterios:** la categoría es obligatoria en el SBI; el Jefe de Almacén reclasifica después (HU17).
- **Descartada:** una única categoría genérica.

### DD33 · Costo unitario del lote
- **Decisión:** el costo se toma, en este orden, del costo de compra del lote (`movicomp`, promedio
  ponderado de sus ingresos), del costo promedio del último mes cerrado (`kardexvsaldo`), del precio
  de compra del producto (`productos.pcompra`); si no hay ninguno, 0 con advertencia.
- **Criterios:** el costo de compra del lote es el más preciso; 66 de 208 lotes no tienen costo
  (en su mayoría suministros no valorizados).
- **Consecuencia:** la columna `fuente_costo` de la extracción queda en staging como evidencia.

### DD34 · Principio activo en el producto
- **Decisión:** `inv.producto` agrega `principio_activo nvarchar(200)` nulo.
- **Criterios:** 49 productos lo tienen en `latgroup`; es útil para buscar alternativas (HU07).

### DD35 · Tratamiento de datos de `latgroup` en la migración
- **Decisión:**
  - El vencimiento 01/01/2050 o posterior es un valor de relleno: se registra sin vencimiento y con
    una advertencia.
  - Dos lotes del mismo producto cuyo número coincide al recortar espacios: se conserva el de menor
    `idlote` y el otro se rechaza con motivo.
  - El stock negativo se rechaza con motivo (2 registros, −3 unidades).
  - Proveedores: solo personas jurídicas (RUC 20) que figuran en órdenes o movimientos de compra de
    la compañía; se excluyen las compañías del grupo.
  - Movimientos: desde el 01/04/2026 (no hay datos anteriores), agregados por día, lote, almacén y
    transacción; `documento_referencia` guarda solo el código de la transacción (MSV, MDC, NIN, NS,
    MCO, GRA), sin persona ni número de documento.
- **Criterios:** respetar las reglas del SBI sin perder información ni copiar datos personales.

## Decisiones de la Fase 2 · Base de datos `PharmaElite_SBI` (10/10/2026)

### DD36 · Ajustes del modelo físico en la Fase 2
- **Decisión:** se amplía `docs/MODELO_DATOS.md` sin cambiar esquemas, claves naturales, reglas de
  unicidad ni columnas de control:
  - `inv.almacen.tipo` y `cuenta_disponible` (DD31) e `inv.producto.principio_activo` (DD34).
  - `inv.movimiento.id_origen` con índice único filtrado `(origen, id_origen)`, para que la
    sincronización de movimientos sea idempotente; `stock_anterior` y `stock_nuevo` admiten nulos,
    porque los movimientos históricos agregados de `latgroup` no traen el saldo.
  - `etl.carga.productos_fuente`: base del control de extracción incompleta (DD24).
  - `etl.stg_*.id_destino`: registro de `inv` que corresponde a cada fila, resuelto al aplicar.
  - `dw.hecho_inventario.cantidad_disponible` y `dw.dim_almacen.tipo`: el stock disponible histórico
    respeta DD26 y DD31.
  - `rpt.reporte.historias`: historias de usuario que atiende cada reporte (para el centro de reportes).
  - `inv.fn_stock_producto(@id_almacen)`: el cálculo por producto se limita al almacén filtrado
    (REQUISITOS §7.2); `inv.vw_stock_producto` es la misma función sin filtro.
  - Disparadores `inv.tr_conteo_inmutable` y `inv.tr_conteo_detalle_inmutable`: un conteo cerrado no
    se modifica ni desde SSMS.
- **Criterios:** cumplir las reglas del negocio en la propia base y mantener una sola regla de
  estado del stock (vista y dominio, verificadas por una prueba de coherencia).
- **Consecuencia:** el script `database/PharmaElite_SBI.sql` incluye estos objetos; cada lote de
  `database/sql` se ejecuta con `EXEC(N'…')` porque el script idempotente los coloca dentro de un
  bloque `IF`.

### DD37 · Migraciones al iniciar solo en desarrollo
- **Decisión:** la aplicación aplica las migraciones pendientes al iniciar solo si
  `BaseDatos:AplicarMigracionesAlIniciar` es verdadero (lo es en `appsettings.Development.json`).
  Fuera de desarrollo se detiene con un mensaje que indica ejecutar `dotnet ef database update`.
- **Criterios:** que `dotnet run` funcione sin pasos extra en la máquina del autor, sin que un
  despliegue modifique la base sin control.
- **Descartada:** migrar siempre al iniciar.

## Decisiones de la Fase 3 · Migración desde `latgroup` (10/10/2026)

### DD38 · Reglas operativas del proceso de carga
- **Decisión:**
  - Un solo proceso (`CargaServicio`) para la consola y la web: `etl.carga` → staging con
    `SqlBulkCopy` (lotes de 5 000 filas) → `etl.usp_validar_carga` → (`etl.usp_distribuir_archivo`)
    → `etl.usp_aplicar_carga` → `dw.usp_generar_corte` solo si la carga quedó «Completada».
  - El modo completo y el incremental leen la misma fotografía de catálogos, productos, lotes y
    stock; solo cambia la fecha inicial de los movimientos. En incremental es el día anterior a la
    última carga completada, para incluir movimientos registrados tarde (el `MERGE` es idempotente).
  - Cada cambio de stock, incluido el stock inicial de la primera migración, se registra como
    movimiento `SINCRONIZACION` con el saldo anterior y el nuevo.
  - Se conserva el staging de la última carga; rechazos y diferencias se guardan siempre.
  - Las cargas se ejecutan una a la vez (`sp_getapplock`).
  - La conciliación compara contra la última carga completada y descuenta sus rechazos.
- **Criterios:** trazabilidad de cada unidad, cargas repetibles sin duplicar y evidencia para HU21 CA1.

## Decisiones de la Fase 4 · Sprint 1 en la aplicación web (10/10/2026)

### DD39 · Decisiones de implementación de la web del Sprint 1
- **Decisión:**
  - Bootstrap 5 se usa solo en sus hojas de rejilla y utilidades (`bootstrap-grid` y
    `bootstrap-utilities`), junto con Bootstrap Icons; los componentes visuales son los del Sprint 1
    portados a `wwwroot/css/app.css`, para conservar el mismo diseño sin choques de clases como `.btn`.
  - Sin estilos ni scripts en línea (CSP `style-src 'self'` y `script-src 'self'`): los anchos de las
    barras se aplican desde `app.js` con atributos `data-ancho` y los gráficos leen sus datos de
    atributos `data-*` en `graficos.js`.
  - El inicio de sesión verifica primero el estado de la cuenta: una cuenta pendiente, rechazada o
    inactiva con la contraseña correcta va a «Tu cuenta no está habilitada» (HU16 CA2); en los demás
    casos el mensaje es genérico. La confirmación `IUserConfirmation` (solo «Activo») protege además
    cualquier otro inicio de sesión.
  - `Seguridad:CookieSegura` (verdadero por defecto) permite, solo en pruebas locales por HTTP, que
    las cookies no exijan HTTPS; en cualquier otro caso son `Secure`, `HttpOnly` y `SameSite=Lax`.
  - Los usuarios de demostración (`--sembrar-demo`, Fase 6, paso 9) se adelantaron para revisar las
    pantallas con cada perfil.
  - Las historias HU13, HU01 y HU11 se trabajaron en una sola rama (`feature/HU00-base-web`) porque
    comparten las mismas pantallas y servicios.
- **Criterios:** requisitos de seguridad del proyecto y mismo diseño que el Sprint 1.

### DD40 · Decisiones de implementación de la web del Sprint 2
- **Decisión:**
  - **Ajuste de stock (HU18 CA3):** el usuario escribe la cantidad que debe quedar en el almacén y el
    sistema registra la diferencia como `AJUSTE_POSITIVO` o `AJUSTE_NEGATIVO`, con el motivo y el
    stock anterior y nuevo. La concurrencia se controla con la `rowversion` del registro de stock.
    En un lote de origen `LATGROUP` la opción no se ofrece y el servidor la rechaza con el mensaje de CA4.
  - **Alta de lote:** el stock inicial de cada almacén se registra como movimiento `INGRESO`
    («Stock inicial del lote»), para que el historial explique de dónde salió el stock.
  - **`modificado_en_sbi` (DD17):** solo lo activan los campos que vienen de la fuente; cambiar el
    mínimo o el máximo no lo activa. Desactivar un producto o anular un lote de `latgroup` también lo
    activa, para que la siguiente sincronización no lo vuelva a activar.
  - **Eliminación de lotes (DD18):** física solo si no tiene movimientos, registros de conteo ni stock;
    en otro caso se anula con un motivo automático que lo explica.
  - **Catálogos (HU19):** un controlador base con uno derivado por catálogo en el área `Catalogos`
    y vistas compartidas. Un elemento inactivo solo aparece, como «(inactivo)», en el registro que ya lo usa.
  - **R02:** el valor estimado de reposición es el faltante para llegar al mínimo por el costo unitario
    del último lote activo registrado del producto; se presenta como estimación.
  - **Último conteo cerrado (I08 y R05):** el de fecha de conteo más reciente. Un conteo de un periodo
    anterior registrado después se conserva en el historial, pero no reemplaza la exactitud vigente (HU14 CA3).
  - **Conteo físico (DD27):** para cerrar, todos los lotes deben tener cantidad (0 si el lote no está).
    El cierre y el registro en `dw.hecho_conteo` van en una sola transacción. Un conteo abierto se puede
    descartar porque todavía no mide nada; uno cerrado nunca se modifica ni se elimina.
  - **Enlaces del panel:** cada tarjeta enlaza al reporte especializado solo si el perfil puede
    abrirlo; si no, I04 e I05 llevan a R01 filtrado e I07 e I08 no tienen enlace.
  - **R04:** muestra hasta 100 coincidencias, ordenadas por nombre; el buscador de la barra superior
    aparece para los perfiles con R04.
  - **Menú:** grupos «Mantenimiento», «Control» y «Administración», armados con los permisos del perfil.
  - **Pruebas guiadas por datos:** la prueba de 403 recorre las acciones protegidas reales de la
    aplicación (las lee de las rutas registradas) con el perfil de menos permisos al que le falta el
    permiso, y la de RNF11 abre cada reporte activo con cada perfil que tiene acceso.
- **Criterios:** criterios de aceptación del Sprint 2, propiedad de los datos (DD17) y trazabilidad de
  cada cambio de stock para la medición de la tesis.
- **Consecuencia:** el stock de un lote del SBI se explica completo con sus movimientos; la exactitud
  vigente no cambia al registrar conteos atrasados.

### DD41 · Medición del tiempo de generación de reportes
- **Decisión:** `rpt.consulta.duracion_ms` mide desde que empieza la acción del reporte hasta que la
  vista termina de generarse (filtro de acción y de resultado), no solo la consulta a la base. El panel
  de inicio también se registra, con el código `PAN`, para medir su tiempo de carga (RNF05).
- **Criterios:** el indicador «tiempo de generación de reportes» de la tesis debe reflejar lo que espera
  el usuario hasta tener la página lista en el servidor.
- **Descartadas:** medir solo la acción (deja fuera el armado de tablas e indicadores); medir en el
  navegador (depende de la red y del equipo de cada usuario).
- **Consecuencia:** las mediciones de tiempos de `docs/EVIDENCIAS_PRUEBAS.md` salen de `rpt.consulta`.

## Decisiones posteriores al cierre

### DD42 · Pruebas funcionales en navegador real con Selenium WebDriver
- **Decisión:** además de las funcionales con `Mvc.Testing` y AngleSharp, cinco pruebas usan Selenium WebDriver
  4.51 (Apache 2.0) para controlar Microsoft Edge sobre la aplicación servida por Kestrel en un puerto local
  (`WebApplicationFactory.UseKestrel(0)` y `StartServer()`, disponibles desde .NET 10). El servidor de prueba escucha
  por HTTP local con `Seguridad:CookieSegura=false`; el navegador corre sin ventana salvo con `SBI_SELENIUM_VISIBLE=1`.
- **Criterios:** la entrega del curso pide pruebas funcionales automatizadas con Selenium; un navegador real
  verifica también lo que el servidor de pruebas en memoria no ve (estilos, ubicación en pantalla, formularios reales).
  Edge viene con Windows y Selenium Manager descarga su controlador sin instalación manual.
- **Descartadas:** reemplazar las 142 funcionales por Selenium (son más lentas: unos 15 s por prueba); Playwright
  (requiere instalar navegadores aparte); Chrome (no está garantizado en los equipos de la empresa).

### DD43 · Prueba de estrés con xUnit en lugar de JMeter, K6 o NBomber
- **Decisión:** la prueba de estrés sube la concurrencia por etapas (10, 25 y 50 usuarios) con xUnit y `HttpClient`
  sobre el mismo inventario de la prueba de carga, y publica una tabla de tiempos y errores por etapa. Exige que todas
  las solicitudes respondan sin errores; los tiempos se informan pero no se exigen, porque dependen del equipo (en un
  equipo ocupado llegaron a multiplicarse por diez). El límite de 10 s de RNF05 lo verifica la prueba de carga.
- **Criterios:** se ejecuta con `dotnet test` como las demás pruebas, sin instalar nada adicional, y queda en el mismo
  reporte TRX y HTML.
- **Descartadas:** JMeter (requiere instalar Java), K6 (licencia AGPL-3.0, fuera de DD10 y DD25) y NBomber (licencia
  comercial para organizaciones).


## Decisiones del Sprint 3 · Análisis del inventario (22/11/2026)

### DD44 · Criterios de aceptación de HU04, HU05 y HU06
- **Decisión:** el repositorio solo traía el enunciado de las historias del Sprint 3 (el informe remite el detalle de
  sus criterios a un backlog adjunto que no está en el proyecto). Se redactaron tres criterios por historia con el
  formato Dado / Cuando / Entonces, a partir de RF07, RF08 y RF13 y de los procesos TO-BE (REQUISITOS §3 bis).
- **Criterios:** cada historia debe poder verificarse con pruebas automatizadas, como las de los sprints 1 y 2.
- **Pendiente:** confirmación del autor; si el backlog adjunto tiene otros criterios, se ajustan las pruebas.

### DD45 · Consumo y rotación por días de inventario
- **Decisión:** el consumo es lo vendido (`MSV`) menos lo devuelto por clientes (`MDC`) en el periodo; la rotación se
  clasifica por los días de inventario (stock disponible / consumo promedio diario): alta hasta 30 días, media hasta
  90, baja por encima y «sin movimiento» sin ventas. Los umbrales y el periodo por defecto (90 días que terminan en la
  última carga completada) son parámetros del sistema.
- **Criterios:** RF07 pide alta, media y baja rotación. Los días de inventario no dependen de la unidad de medida
  (en `latgroup` conviven unidades, cajas y gramos), se explican en una frase y sirven también para el
  sobreinventario y la reposición. Los traslados entre almacenes (`NS`, `NIN`) son el 74 % de las salidas y no son
  demanda; contarlos inflaría la rotación.
- **Descartadas:** clasificación ABC por unidades vendidas (mezcla unidades distintas); ABC por valor (66 de 208 lotes
  no tienen costo); rotación sobre el inventario promedio de los cortes de `dw` (solo hay dos cortes, del mismo día).

### DD46 · Sobreinventario por máximo, por falta de ventas o por cobertura
- **Decisión:** un producto está en sobreinventario si su stock disponible supera el máximo definido, si tiene stock y
  no tuvo ventas en el periodo, o si cubre más de 180 días de su consumo promedio (parámetro). El indicador I06 y el
  estado de R01 siguen usando solo el máximo (§7.2).
- **Criterios:** RF08 habla del máximo «o la demanda promedio del periodo». En `latgroup` ningún producto tiene máximo
  (ANALISIS_LATGROUP §4): solo con el máximo, R10 estaría vacío hasta que el Jefe de Almacén los defina.
- **Descartada:** cambiar la regla de estado del stock (DD26), que usan el panel, R01, la vista SQL y Power BI.

### DD47 · Sugerencia de reposición con una regla fija
- **Decisión:** stock objetivo = mínimo + consumo diario × 30 días (parámetro), sin pasar del máximo; cantidad
  sugerida = objetivo − stock disponible, redondeada hacia arriba. Orden de urgencia: sin stock primero y luego por
  días de inventario.
- **Criterios:** RF13 pide considerar el stock actual, el mínimo y el consumo promedio; el proyecto excluye modelos
  predictivos y automatización avanzada de la reposición (informe, alcance). La orden de compra se sigue emitiendo en
  `latgroup`.
- **Descartadas:** pronóstico de la demanda, lote económico de compra y tiempos de entrega por proveedor (no hay datos
  confiables de proveedores en `latgroup`: solo 3 migrados).
- **Precisión:** el consumo diario es una división periódica; el stock objetivo, la cobertura y los días de inventario
  se redondean a 6 decimales antes de compararlos o de redondear hacia arriba, para no sumar una unidad de más.

### DD48 · Activación de reportes de un sprint nuevo en una base existente
- **Decisión:** cuando el catálogo marca como activo un reporte que en la base estaba inactivo, el inicializador
  agrega su permiso, una sola vez, a los perfiles que lo tienen en la matriz por defecto. Si después el administrador se
  lo quita, no se repone, porque el reporte ya está activo.
- **Criterios:** el inicializador no pisa la matriz del administrador (solo la llena si un perfil no tiene permisos);
  sin este paso, en `PharmaElite_SBI` nadie salvo quien edite la matriz vería R09, R10 y R11.
- **Descartada:** una migración de datos con los permisos (mezcla la matriz con el esquema y no respeta los cambios
  hechos por el administrador).

## Decisiones del Sprint 4 · Indicadores de gestión (28/11/2026)

### DD49 · Criterios de aceptación de HU08, HU10 y HU12
- **Decisión:** los criterios de HU09 se toman del informe (tabla de criterios de aceptación). Para HU08, HU10 y HU12,
  que en el repositorio solo tenían el enunciado, se redactaron tres criterios por historia con el formato Dado /
  Cuando / Entonces, a partir de RF02, RF03 y RF11 (REQUISITOS §3 ter).
- **Criterios:** cada criterio debe poder verificarse con una prueba automatizada, como en los sprints anteriores.
- **Pendiente:** confirmación del autor; si el backlog adjunto tiene otros criterios, se ajustan las pruebas.

### DD50 · Quiebres de stock reconstruidos desde los movimientos
- **Decisión:** el stock disponible de cada producto en cada día del periodo se reconstruye hacia atrás desde el stock
  vigente, restando el efecto de los movimientos posteriores (ingresos y ajustes positivos suman; salidas y ajustes
  negativos restan). Solo cuentan los lotes activos y no vencidos ese día en los almacenes disponibles (DD26, DD31).
  Un quiebre es el día en que ese stock llega a cero después de haber tenido unidades el día anterior.
- **Criterios:** `inv.movimiento` tiene las salidas y entradas diarias de `latgroup` desde el 01/04/2026 (28 362
  movimientos), mientras que `dw` solo tiene cortes del día de cada carga: con los cortes no se ve un producto que se
  agota y se repone entre dos cargas. Las sincronizaciones no se cuentan porque solo registran el saldo que ya explican
  los movimientos de `latgroup`.
- **Limitación:** antes del primer movimiento registrado no se puede saber si hubo quiebres; el tablero lo avisa. Un
  lote eliminado del SBI deja de contar en los días anteriores (se reconstruye con los lotes vigentes).
- **Descartadas:** contar los productos «Sin stock» de cada corte de `dw` (solo hay dos cortes, del mismo día) y guardar
  un corte diario solo para los quiebres (duplica datos que ya están en los movimientos).

### DD51 · Exportación a Excel con ClosedXML e impresión a PDF desde el navegador
- **Decisión:** «Exportar a Excel» genera un .xlsx con ClosedXML (MIT) con los mismos filtros, columnas e indicadores de
  la pantalla y todas las filas; «Imprimir o guardar en PDF» usa la hoja de estilos de impresión y el diálogo del
  navegador, que permite guardar como PDF. Las columnas en soles solo se agregan con `Stock.VerCostos`.
- **Criterios:** DD10 y DD25 excluyen QuestPDF (licencia comercial) y no hay otra biblioteca de PDF con licencia
  permitida que justifique la dependencia para una historia de 2 puntos. ClosedXML ya se usa para importar archivos.
  La exportación pasa por la misma acción del reporte (`formato=xlsx`), de modo que respeta los permisos y los
  filtros, y queda en `rpt.consulta`.
- **Descartadas:** generar el PDF en el servidor (QuestPDF, iText: licencias comerciales o AGPL) y exportar a CSV
  (pierde el formato, los indicadores y el encabezado).

### DD52 · Tablero de gestión R12 compuesto por los servicios existentes
- **Decisión:** R12 reúne en una pantalla los indicadores del proyecto calculados por los servicios que ya usan los
  demás reportes: quiebres y disponibilidad (`QuiebresServicio`), exactitud del último conteo cerrado (`ConteoServicio`),
  sobreinventario y rotación (`AnalisisInventarioServicio`), alertas y vencimientos (`ReportesOperativosServicio`) y el
  tiempo promedio de generación de los reportes (`rpt.consulta`). Cada tarjeta enlaza a su reporte de detalle con los
  mismos filtros, solo si el perfil tiene ese reporte. Permisos por defecto: Administrador, Jefe de Almacén y Gerente
  de Operaciones.
- **Criterios:** un mismo indicador no puede dar un valor en el tablero y otro en su reporte; la rotación del inventario
  es el consumo del periodo entre el stock disponible (misma regla que R09) y la exactitud usa la fórmula de §7.7.
- **Descartada:** un tablero en Power BI embebido (necesita licencia y servicio en línea, y no respeta los permisos de
  la aplicación); el informe de Power BI sigue disponible sobre las vistas de `dw`.
