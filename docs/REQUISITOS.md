# Requisitos de los sprints 1 a 4 · Versión C#

Este documento reúne lo que debe cumplir la aplicación al cerrar el Sprint 4: historias de
usuario con sus criterios de aceptación, requisitos nuevos, perfiles y permisos, catálogo de
reportes, catálogo de indicadores y reglas de negocio. Las historias HU01 a HU15 se copian del
Backlog Inicial aprobado (versión 1.0, 31/08/2026); las historias HU16 a HU21 incorporan los
requisitos obligatorios del docente (decisión DD28).

Cada criterio de aceptación debe quedar cubierto por al menos una prueba automatizada cuyo
nombre empiece con el código del criterio, por ejemplo `HU02_CA1_ProductoBajoMinimoApareceEnAlertas`.

---

## 1. Planificación

| Sprint | Objetivo | Historias | Puntos |
|---|---|---|---|
| Sprint 1 · Integración de datos | Trasladar los datos reales de `latgroup`, mantenerlos actualizados y mostrar el stock consolidado | HU13 (8), HU01 (5), HU11 (3), HU21 (8) | 24 |
| Sprint 2 · Control de existencias y administración | Alertas, consulta rápida, conteo físico, registro de usuarios, mantenimiento de datos y acceso a reportes por perfil | HU02 (3), HU03 (5), HU07 (2), HU14 (5), HU15 (3), HU16 (3), HU17 (5), HU18 (5), HU19 (3), HU20 (3) | 37 |
| Sprint 3 · Análisis del inventario | Entregar el análisis de rotación, sobreinventario y reposición que apoya las decisiones de compra | HU04 (5), HU05 (5), HU06 (8) | 18 |
| Sprint 4 · Indicadores de gestión | Consolidar los indicadores del proyecto en un tablero y permitir exportar e imprimir los reportes | HU08 (3), HU09 (5), HU10 (8), HU12 (2) | 18 |

Con las historias nuevas, el backlog pasa de 70 a 97 puntos. El Sprint 3 se implementó después del
cierre de la versión `v0.2.0-sprint2` (sección 3 bis) y el Sprint 4 después de `v0.3.0-sprint3`
(sección 3 ter). Con el Sprint 4 se completan los 97 puntos del backlog.

---

## 2. Historias de usuario del Sprint 1

### HU13 · Actualizar la información del sistema mediante un procedimiento sencillo
Como Responsable designado de Pharma Elite, quiero actualizar la información del sistema mediante
un procedimiento sencillo, para mantener los tableros vigentes sin depender de personal técnico.
Prioridad: Debe tener · Puntos: 8 · Requisitos: RF01, RF12

- **CA1.** Dado que dispongo de los archivos actualizados, cuando ejecuto el procedimiento de
  actualización, entonces los tableros muestran la información más reciente.
- **CA2.** Dado que un archivo fuente tiene un formato incorrecto, cuando ejecuto la actualización,
  entonces el sistema informa el error sin alterar la información previamente cargada.
- **CA3.** Dado que finaliza la actualización, cuando reviso el tablero, entonces la fecha y hora
  de última carga se muestran actualizadas.

Implementación en C#: la pantalla «Cargas de datos» ofrece dos caminos que usan el mismo proceso
(staging → validación → aplicación → corte): el botón «Sincronizar con latgroup» (modo incremental
de HU21) y la importación de un archivo .xlsx o .csv con la plantilla del Sprint 1
(`src/SBI.Web/Plantillas/plantilla_carga_inventario.xlsx`). La importación de
archivos aplica las mismas validaciones del Sprint 1 (sección 7.5) y rechaza las filas de productos
administrados desde `latgroup`.

### HU01 · Visualizar en un solo tablero el stock actual de todos los productos
Como Jefe de Almacén, quiero visualizar en un solo tablero el stock actual de todos los productos,
para conocer de inmediato la situación del inventario sin abrir varios archivos.
Prioridad: Debe tener · Puntos: 5 · Requisitos: RF01, RF03

- **CA1.** Dado que ingreso al tablero de inventarios, cuando este termina de cargar, entonces veo
  el listado de productos con su stock actual, su categoría y su unidad de medida.
- **CA2.** Dado que el tablero está abierto, cuando reviso el encabezado, entonces observo la fecha
  y hora de la última actualización de los datos.
- **CA3.** Dado que un producto no registra movimientos, cuando consulto el tablero, entonces el
  producto igualmente aparece listado con su stock correspondiente.

Implementación: panel de inicio (indicadores globales y gráficos) y reporte R01 «Stock consolidado».

### HU11 · Filtrar la información por categoría, proveedor y periodo de tiempo
Como Usuario del sistema, quiero filtrar la información por categoría, proveedor y periodo de
tiempo, para analizar únicamente el subconjunto de productos que me interesa.
Prioridad: Debe tener · Puntos: 3 · Requisitos: RF04

- **CA1.** Dado que selecciono una categoría, cuando aplico el filtro, entonces todos los
  indicadores y listados del tablero se recalculan considerando solo esa categoría.
- **CA2.** Dado que aplico varios filtros a la vez, cuando los combino, entonces el sistema aplica
  todas las condiciones de forma simultánea.
- **CA3.** Dado que apliqué filtros, cuando selecciono la opción de limpiar, entonces el tablero
  regresa a mostrar la información completa.

Implementación: los filtros viajan en la cadena de consulta (se pueden compartir y recargar) y se
aplican tanto a la franja de indicadores como al contenido. El periodo se filtra por la fecha del
corte (`dw`): por defecto, el estado vigente; si se elige una fecha pasada, el último corte de esa fecha.

### HU21 · Migrar y sincronizar los datos desde la base latgroup (nueva)
Como Responsable designado de Pharma Elite, quiero trasladar a la solución los productos, lotes,
stock y catálogos de la base `latgroup`, y luego sincronizarlos, para trabajar con los datos reales
de la empresa sin digitarlos de nuevo.
Prioridad: Debe tener · Puntos: 8 · Requisitos: RF17

- **CA1.** Dado que ejecuto la migración completa, cuando termina, entonces el total de productos,
  de lotes y de unidades en stock por almacén coincide con `latgroup`, descontando las filas
  rechazadas, que quedan listadas con su motivo.
- **CA2.** Dado que ejecuto la migración en modo simulado, cuando termina, entonces veo el resumen
  de lo que se cargaría sin que se modifique ningún dato.
- **CA3.** Dado que ejecuto una sincronización, cuando un producto ya existe, entonces se actualiza
  sin duplicarse; y si el producto fue modificado en el sistema, se informa la diferencia en lugar
  de sobrescribirla.
- **CA4.** Dado que la fuente devuelve menos del 80 % de los productos de la carga anterior, o que se
  rechaza más del 20 % de las filas, cuando se evalúa la carga, entonces esta se anula y los datos
  anteriores quedan intactos.
- **CA5.** Dado que la migración se ejecuta, cuando consulta la base `latgroup`, entonces solo
  realiza operaciones de lectura y no traslada datos de clientes, usuarios ni precios de venta.

---

## 3. Historias de usuario del Sprint 2

### HU02 · Identificar los productos cuyo stock está por debajo del mínimo establecido
Como Jefe de Almacén, quiero identificar los productos cuyo stock está por debajo del mínimo
establecido, para reponerlos antes de que se produzca un quiebre de stock.
Prioridad: Debe tener · Puntos: 3 · Requisitos: RF05

- **CA1.** Dado que un producto tiene un stock menor a su mínimo definido, cuando abro el tablero,
  entonces el producto aparece resaltado en la sección de alertas.
- **CA2.** Dado que reviso la lista de alertas, cuando la observo, entonces los productos están
  ordenados desde el más crítico hasta el menos crítico.
- **CA3.** Dado que ningún producto está por debajo del mínimo, cuando abro el tablero, entonces se
  muestra un mensaje indicando que no hay alertas activas.

Implementación: reporte R02 y bloque de alertas en el panel. Orden de criticidad en la sección 7.3.

### HU03 · Conocer los productos vencidos y los próximos a vencer
Como Jefe de Almacén, quiero conocer los productos vencidos y los próximos a vencer, para
gestionarlos oportunamente y evitar la pérdida total del producto.
Prioridad: Debe tener · Puntos: 5 · Requisitos: RF06

- **CA1.** Dado que un lote vence dentro del horizonte configurado, cuando consulto el tablero,
  entonces el producto aparece en la lista de próximos a vencer con su fecha y los días restantes.
- **CA2.** Dado que un lote ya venció, cuando consulto el tablero, entonces el producto se muestra
  en una categoría distinta y claramente diferenciada.
- **CA3.** Dado que deseo anticipar la revisión, cuando modifico el horizonte de días, entonces la
  lista se recalcula según el nuevo valor.

Implementación: reporte R03. El horizonte por defecto viene del parámetro `DiasAlertaVencimiento`;
el usuario puede cambiarlo en el filtro sin alterar el parámetro global.

### HU07 · Consultar rápidamente la disponibilidad de un producto por su nombre o código
Como Responsable de Ventas, quiero consultar rápidamente la disponibilidad de un producto por su
nombre o código, para confirmar al cliente si el producto está disponible antes de comprometer la venta.
Prioridad: Debe tener · Puntos: 2 · Requisitos: RF09

- **CA1.** Dado que escribo el nombre o el código de un producto, cuando ejecuto la búsqueda,
  entonces el sistema muestra su stock disponible.
- **CA2.** Dado que escribo un texto parcial, cuando ejecuto la búsqueda, entonces el sistema
  muestra todas las coincidencias encontradas.
- **CA3.** Dado que el producto buscado no existe, cuando ejecuto la búsqueda, entonces el sistema
  muestra un mensaje indicando que no se encontraron resultados.

Implementación: reporte R04 y buscador en la barra superior. Muestra stock disponible (sin lotes
vencidos ni anulados, DD26) por almacén y el lote con vencimiento más próximo. Búsqueda sin
distinguir mayúsculas ni tildes.

### HU14 · Registrar el resultado del conteo físico de los productos
Como Jefe de Almacén, quiero registrar el resultado del conteo físico de los productos, para
comparar el stock real con el registrado y medir la exactitud del inventario.
Prioridad: Debería tener · Puntos: 5 · Requisitos: RF10

- **CA1.** Dado que realizo un conteo físico, cuando registro las cantidades contadas, entonces el
  sistema las almacena asociadas a la fecha del conteo.
- **CA2.** Dado que registré un conteo, cuando consulto el resultado, entonces veo la diferencia
  entre el stock registrado y el contado para cada producto.
- **CA3.** Dado que registro un conteo de un periodo anterior, cuando lo guardo, entonces el
  sistema conserva los conteos previos sin sobrescribirlos.

Implementación: conteo ciego (DD27). Al abrir un conteo se fija el stock del sistema de cada lote
del almacén; durante el registro no se muestra; al cerrarlo, el conteo queda inmutable y el reporte
R05 muestra diferencias y exactitud. El conteo no modifica el stock.

### HU15 · Asignar perfiles de acceso a los usuarios del sistema
Como Encargado de Tecnologías de la Información, quiero asignar perfiles de acceso a los usuarios
del sistema, para asegurar que cada persona vea únicamente la información que le corresponde.
Prioridad: Debería tener · Puntos: 3 · Requisitos: RNF08

- **CA1.** Dado que asigno a un usuario el perfil de consulta, cuando este ingresa, entonces puede
  visualizar los tableros pero no modificar el modelo de datos.
- **CA2.** Dado que un usuario no tiene acceso asignado, cuando intenta ingresar, entonces el
  sistema le deniega el acceso.
- **CA3.** Dado que reviso la configuración, cuando la consulto, entonces puedo ver la lista de
  usuarios con acceso y el perfil asignado a cada uno.

Implementación: cada usuario activo tiene exactamente un perfil (rol de Identity). Pantalla
Administración › Usuarios y reporte R08.

### HU16 · Registrar usuarios con aprobación del administrador (nueva)
Como Encargado de Tecnologías de la Información, quiero que el personal solicite su cuenta desde la
pantalla de registro y que yo apruebe o rechace cada solicitud, para que solo accedan los
colaboradores autorizados.
Prioridad: Debe tener · Puntos: 3 · Requisitos: RF14

- **CA1.** Dado que un colaborador completa el formulario de registro con datos válidos, cuando
  envía la solicitud, entonces su cuenta queda en estado «Pendiente» y se le informa que el
  administrador la revisará.
- **CA2.** Dado que una cuenta está pendiente, rechazada o inactiva, cuando su titular intenta
  iniciar sesión con la contraseña correcta, entonces el sistema no le permite ingresar y le indica
  que su cuenta no está habilitada.
- **CA3.** Dado que el administrador revisa las solicitudes pendientes, cuando aprueba una y le
  asigna un perfil, entonces la cuenta pasa a «Activa» y el colaborador ingresa con los permisos de
  ese perfil.
- **CA4.** Dado que el administrador registra directamente a un usuario, cuando lo guarda, entonces
  la cuenta queda activa y el usuario debe cambiar su contraseña temporal en el primer ingreso.
- **CA5.** Dado que se intenta registrar un nombre de usuario o un correo ya existente, cuando se
  envía el formulario, entonces el sistema lo rechaza con un mensaje claro.

### HU17 · Mantener el catálogo de productos (nueva)
Como Jefe de Almacén, quiero registrar, modificar y eliminar productos, para mantener actualizado
el catálogo con el que trabaja el sistema.
Prioridad: Debe tener · Puntos: 5 · Requisitos: RF15, RNF10

- **CA1.** Dado que registro un producto con código único y los datos obligatorios completos,
  cuando lo guardo, entonces aparece en el listado y en los reportes de stock.
- **CA2.** Dado que ingreso un código repetido o un stock mínimo mayor que el máximo, cuando intento
  guardar, entonces el sistema muestra el error junto al campo y no guarda.
- **CA3.** Dado que elimino un producto que tiene lotes o movimientos, cuando confirmo la
  eliminación, entonces el sistema lo desactiva en lugar de borrarlo y me explica el motivo.
- **CA4.** Dado que modifico un producto, cuando guardo los cambios, entonces queda registrado quién
  lo modificó, cuándo y qué valores cambiaron.
- **CA5.** Dado que mi perfil no tiene permiso para modificar productos, cuando intento acceder a la
  edición, incluso escribiendo la dirección en el navegador, entonces el sistema me deniega el acceso.

### HU18 · Mantener los lotes y su stock por almacén (nueva)
Como Jefe de Almacén, quiero registrar, modificar y anular lotes y su stock por almacén, para que el
inventario refleje los lotes que realmente existen.
Prioridad: Debe tener · Puntos: 5 · Requisitos: RF15, RNF10

- **CA1.** Dado que registro un lote con número único para el producto, fechas válidas y stock
  inicial por almacén, cuando lo guardo, entonces el stock del producto se recalcula.
- **CA2.** Dado que ingreso una fecha de vencimiento anterior a la de fabricación o un stock
  negativo, cuando intento guardar, entonces el sistema no lo permite.
- **CA3.** Dado que ajusto el stock de un lote registrado en el sistema, cuando confirmo el ajuste,
  entonces se exige un motivo y el ajuste queda registrado como movimiento.
- **CA4.** Dado que un lote proviene de `latgroup`, cuando intento modificar su stock, entonces el
  sistema me indica que ese dato se actualiza desde la fuente y que las diferencias se registran
  mediante el conteo físico.
- **CA5.** Dado que anulo un lote, cuando confirmo la anulación con su motivo, entonces su stock deja
  de sumarse en los reportes y el lote se conserva en el historial.

### HU19 · Mantener los catálogos de clasificación (nueva)
Como Jefe de Almacén, quiero administrar las categorías, laboratorios, unidades de medida,
proveedores y almacenes, para clasificar correctamente los productos.
Prioridad: Debería tener · Puntos: 3 · Requisitos: RF15, RNF10

- **CA1.** Dado que registro un elemento de catálogo con nombre único, cuando lo guardo, entonces
  queda disponible en los formularios y en los filtros.
- **CA2.** Dado que registro un proveedor, cuando ingreso un RUC que no tiene 11 dígitos o cuyo
  dígito verificador no es válido, entonces el sistema lo rechaza.
- **CA3.** Dado que elimino un elemento de catálogo en uso, cuando confirmo, entonces se desactiva,
  deja de ofrecerse en los formularios nuevos y se conserva en los registros existentes.

### HU20 · Definir el acceso a reportes y acciones por perfil (nueva)
Como Encargado de Tecnologías de la Información, quiero definir a qué tipos de reportes y acciones
puede acceder cada perfil, para que cada persona vea únicamente la información que le corresponde.
Prioridad: Debe tener · Puntos: 3 · Requisitos: RF16

- **CA1.** Dado que ingreso al centro de reportes, cuando la página carga, entonces veo solo los
  reportes permitidos para mi perfil, agrupados por tipo.
- **CA2.** Dado que el administrador quita a un perfil el acceso a un reporte, cuando un usuario de
  ese perfil intenta abrirlo, incluso escribiendo la dirección, entonces el sistema le deniega el acceso.
- **CA3.** Dado que el administrador modifica la matriz de permisos, cuando guarda los cambios,
  entonces se aplican desde la siguiente solicitud del usuario y quedan registrados en la auditoría.
- **CA4.** Dado que un perfil no tiene el permiso «Ver costos», cuando sus usuarios consultan
  reportes o indicadores, entonces no ven costos ni valores en soles.

---

## 3 bis. Historias de usuario del Sprint 3

El backlog inicial del repositorio solo traía el enunciado de estas historias. Sus criterios de
aceptación se redactaron al implementar el Sprint 3, con el mismo formato Dado / Cuando / Entonces y
a partir de RF07, RF08 y RF13, y quedan sujetos a la confirmación del autor (DD44). Ninguna usa
modelos predictivos: son cálculos directos sobre las ventas registradas en `latgroup`.

### HU04 · Consultar la rotación de cada producto durante un periodo determinado
Como Responsable de Compras, quiero consultar la rotación de cada producto durante un periodo
determinado, para decidir con criterio objetivo qué productos reponer y en qué cantidad.
Prioridad: Debería tener · Puntos: 5 · Requisitos: RF07

- **CA1.** Dado que existen ventas registradas en el periodo elegido, cuando consulto la rotación,
  entonces veo para cada producto el consumo del periodo, el consumo promedio diario y los días de
  inventario.
- **CA2.** Dado que consulto la rotación, cuando reviso la clasificación, entonces cada producto
  aparece como de alta, media o baja rotación según sus días de inventario, o «sin movimiento» si no
  tuvo ventas en el periodo.
- **CA3.** Dado que cambio el periodo de análisis, cuando aplico el filtro, entonces el consumo y la
  clasificación se recalculan solo con las ventas y devoluciones de ese periodo; los traslados entre
  almacenes, las compras y los ajustes no cuentan como consumo.

Implementación en C#: R09 `/Reportes/Rotacion`, con periodo (desde y hasta), categoría, proveedor,
almacén, texto y clase de rotación; reglas en `ReglasRotacion` (§7.9).

### HU05 · Identificar los productos que tienen exceso de stock
Como Responsable de Compras, quiero identificar los productos que tienen exceso de stock, para
evitar seguir comprando productos que ya están inmovilizados.
Prioridad: Debería tener · Puntos: 5 · Requisitos: RF08

- **CA1.** Dado que un producto tiene stock disponible por encima de su máximo definido, cuando
  consulto el sobreinventario, entonces el producto aparece con las unidades en exceso.
- **CA2.** Dado que un producto no tiene máximo definido, cuando su stock cubre más días de los
  configurados (180 por defecto) según su consumo promedio, o no tuvo ventas en el periodo, entonces
  aparece en el sobreinventario con el motivo correspondiente.
- **CA3.** Dado que tengo permiso para ver costos, cuando consulto el sobreinventario, entonces veo el
  valor inmovilizado del exceso; sin ese permiso no veo valores en soles.

Implementación en C#: R10 `/Reportes/Sobreinventario`, con los mismos filtros y el motivo; reglas en
`ReglasSobreinventario` (§7.10).

### HU06 · Recibir una sugerencia de qué productos reponer y en qué cantidad
Como Responsable de Compras, quiero recibir una sugerencia de qué productos reponer y en qué
cantidad, para preparar la orden de compra con mayor rapidez y menos margen de error.
Prioridad: Podría tener · Puntos: 8 · Requisitos: RF13

- **CA1.** Dado que un producto tiene consumo en el periodo, cuando consulto la sugerencia, entonces
  la cantidad sugerida cubre el stock mínimo más el consumo promedio diario por los días configurados
  (30 por defecto), descontando el stock disponible y redondeada al entero superior.
- **CA2.** Dado que un producto tiene máximo definido, cuando se calcula la sugerencia, entonces la
  cantidad sugerida no hace que el stock supere el máximo; y un producto cuyo stock ya cubre la
  necesidad no aparece en la lista.
- **CA3.** Dado que reviso la sugerencia, cuando la observo, entonces los productos están ordenados
  por urgencia (primero sin stock disponible, luego por menos días de inventario) y veo el costo
  estimado de la compra solo si tengo permiso para ver costos.

Implementación en C#: R11 `/Reportes/Reposicion`; reglas en `ReglasReposicion` (§7.11). La orden de
compra se sigue emitiendo en `latgroup`: el SBI no escribe en la fuente.

---

## 3 ter. Historias de usuario del Sprint 4

Los criterios de HU09 son los del informe (tabla de criterios de aceptación). Los de HU08, HU10 y
HU12 se redactaron al implementar el Sprint 4 con el mismo formato y a partir de RF02, RF03 y RF11, y
quedan sujetos a la confirmación del autor (DD49). Ningún indicador usa modelos predictivos: todos son
conteos y fórmulas directas sobre los datos registrados.

### HU08 · Conocer la cantidad de quiebres de stock ocurridos en el periodo
Como Gerente de Operaciones, quiero conocer la cantidad de quiebres de stock ocurridos en el periodo,
para medir si la disponibilidad de productos está mejorando.
Prioridad: Debe tener · Puntos: 3 · Requisitos: RF02

- **CA1.** Dado que un producto se quedó sin stock disponible en algún día del periodo, cuando
  consulto los quiebres, entonces el quiebre se cuenta y el producto aparece con su número de
  quiebres, sus días sin stock y la fecha del último quiebre.
- **CA2.** Dado que cambio el periodo de análisis, cuando aplico el filtro, entonces la cantidad de
  quiebres se recalcula solo con ese periodo y se muestra por mes.
- **CA3.** Dado que ningún producto se quedó sin stock en el periodo, cuando consulto los quiebres,
  entonces el indicador muestra 0 y un mensaje que lo explica.

Implementación en C#: sección «Quiebres de stock» del tablero R12 `/Reportes/Indicadores`; regla en
`ReglasQuiebres` (§7.12) y reconstrucción diaria del stock en `QuiebresServicio` (DD50).

### HU09 · Conocer el porcentaje de exactitud del inventario
Como Gerente de Operaciones, quiero conocer el porcentaje de exactitud del inventario, para saber qué
tan confiable es la información de stock con la que se decide.
Prioridad: Debe tener · Puntos: 5 · Requisitos: RF02, RF10

- **CA1.** Dado que existe un conteo físico registrado, cuando consulto el indicador, entonces veo el
  porcentaje de exactitud calculado con la fórmula definida en el proyecto.
- **CA2.** Dado que reviso el resultado, cuando observo el detalle, entonces puedo ver los productos que
  presentan mayor diferencia entre el stock registrado y el contado.
- **CA3.** Dado que aún no se ha registrado ningún conteo, cuando consulto el indicador, entonces el
  sistema informa que no hay datos suficientes para calcularlo.

Implementación en C#: tarjeta R12-3, serie de los últimos conteos cerrados y tabla «Mayores
diferencias del último conteo» del tablero R12; la fórmula es la de §7.7 (`Exactitud.Calcular`) y el
detalle completo sigue en R05.

### HU10 · Disponer de un tablero que reúna los indicadores principales del inventario
Como Gerente de Operaciones, quiero disponer de un tablero que reúna los indicadores principales del
inventario, para revisar el estado general del proceso en una sola pantalla.
Prioridad: Debe tener · Puntos: 8 · Requisitos: RF02, RF03

- **CA1.** Dado que ingreso al tablero, cuando se carga la pantalla, entonces veo arriba, en una sola
  pantalla, los quiebres de stock, la disponibilidad, la exactitud del inventario, el sobreinventario,
  la rotación, las alertas de stock, los lotes vencidos o por vencer y el tiempo promedio de los
  reportes, seguidos de sus gráficos.
- **CA2.** Dado que aplico filtros de periodo, categoría, proveedor o almacén, cuando actualizo el
  tablero, entonces todos los indicadores y gráficos se recalculan con esos filtros.
- **CA3.** Dado que un indicador me llama la atención, cuando hago clic en él, entonces se abre el
  reporte de detalle correspondiente con los mismos filtros.

Implementación en C#: R12 `/Reportes/Indicadores` (grupo «Análisis» del menú), con los permisos por
defecto del Administrador, del Jefe de Almacén y del Gerente de Operaciones (DD52).

### HU12 · Exportar a Excel o PDF el reporte que estoy visualizando
Como Jefe de Almacén, quiero exportar a Excel o PDF el reporte que estoy visualizando, para
compartirlo con otras áreas o archivarlo como respaldo.
Prioridad: Podría tener · Puntos: 2 · Requisitos: RF11

- **CA1.** Dado que estoy viendo un reporte con filtros, cuando elijo «Exportar a Excel», entonces
  descargo un archivo .xlsx con los mismos filtros, columnas e indicadores de la pantalla y con todas
  las filas, no solo las de la página visible.
- **CA2.** Dado que estoy viendo un reporte, cuando elijo «Imprimir o guardar en PDF», entonces obtengo
  una versión imprimible sin el menú, los filtros ni los botones, con el título, la fecha de impresión,
  el usuario y los indicadores.
- **CA3.** Dado que mi perfil no tiene permiso para ver costos, cuando exporto un reporte, entonces el
  archivo no contiene valores en soles.

Implementación en C#: botones de la barra de `_LayoutReporte`; Excel con ClosedXML en R01, R02, R03,
R09, R10, R11 y R12 (`formato=xlsx`); la versión PDF la genera el navegador con la hoja de estilos de
impresión (DD51). Las exportaciones también quedan en `rpt.consulta`.

---

## 4. Requisitos nuevos

| Código | Tipo | Descripción |
|---|---|---|
| RF14 | Funcional | El sistema debe permitir el registro de usuarios mediante solicitud pública con aprobación del administrador, y el alta directa por el administrador. |
| RF15 | Funcional | El sistema debe permitir insertar, modificar y eliminar productos, lotes, stock por almacén y catálogos, según los permisos del perfil. |
| RF16 | Funcional | El sistema debe dar acceso a los reportes según el perfil del usuario, agrupados por tipo, mediante una matriz de permisos configurable. |
| RF17 | Funcional | El sistema debe migrar y sincronizar desde la base `latgroup` los productos, lotes, stock y catálogos, en modo de solo lectura sobre la fuente. |
| RNF10 | No funcional | Toda inserción, modificación o eliminación debe quedar registrada con usuario, fecha y hora, valores anteriores y valores nuevos. |
| RNF11 | No funcional | Toda pantalla de consulta debe mostrar sus indicadores en la parte superior, antes de los filtros y del contenido. |

**RNF11 · Criterio verificable.** En el HTML de cada reporte activo y del panel, el elemento
`id="indicadores"` aparece antes que `id="filtros"` y que `id="contenido"`. Una prueba de
integración recorre el catálogo de reportes y lo comprueba con cada perfil.

---

## 5. Perfiles y permisos

### 5.1 Perfiles

| Perfil | Rol en la empresa | Uso principal |
|---|---|---|
| Administrador | Encargado de TI | Usuarios, perfiles, parámetros, auditoría y todo lo demás |
| Jefe de Almacén | Responsable designado | Mantenimiento de datos, cargas, conteos y reportes operativos |
| Responsable de Compras | Compras | Consulta de stock, alertas, vencimientos, rotación y reposición con costos |
| Responsable de Ventas | Ventas | Disponibilidad y vencimientos, sin costos |
| Gerente de Operaciones | Gerencia | Consulta de todo, incluida la auditoría, sin modificar |
| Consulta | Cualquier colaborador aprobado | Panel, stock y disponibilidad, sin costos (HU15 CA1) |

### 5.2 Catálogo de permisos y matriz por defecto

Los permisos son constantes de `SBI.Dominio.Seguridad.Permisos` y se guardan como claims de rol
(`tipo = "permiso"`). A = Administrador, JA = Jefe de Almacén, RC = Compras, RV = Ventas,
GO = Gerencia, CO = Consulta.

| Módulo | Permiso | A | JA | RC | RV | GO | CO |
|---|---|:-:|:-:|:-:|:-:|:-:|:-:|
| General | `Panel.Ver` | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| General | `Stock.Ver` | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| General | `Stock.VerCostos` | ✔ | ✔ | ✔ |  | ✔ |  |
| Productos | `Productos.Ver` | ✔ | ✔ | ✔ | ✔ | ✔ |  |
| Productos | `Productos.Crear` · `Productos.Editar` · `Productos.Eliminar` | ✔ | ✔ |  |  |  |  |
| Lotes | `Lotes.Ver` | ✔ | ✔ | ✔ |  | ✔ |  |
| Lotes | `Lotes.Crear` · `Lotes.Editar` · `Lotes.Anular` · `Lotes.AjustarStock` | ✔ | ✔ |  |  |  |  |
| Catálogos | `Catalogos.Ver` | ✔ | ✔ | ✔ |  | ✔ |  |
| Catálogos | `Catalogos.Crear` · `Catalogos.Editar` · `Catalogos.Eliminar` | ✔ | ✔ |  |  |  |  |
| Cargas | `Cargas.Ver` | ✔ | ✔ |  |  | ✔ |  |
| Cargas | `Cargas.Ejecutar` | ✔ | ✔ |  |  |  |  |
| Conteos | `Conteos.Ver` | ✔ | ✔ |  |  | ✔ |  |
| Conteos | `Conteos.Registrar` · `Conteos.Cerrar` | ✔ | ✔ |  |  |  |  |
| Administración | `Usuarios.Ver` · `Usuarios.Crear` · `Usuarios.Editar` · `Usuarios.Aprobar` · `Usuarios.Eliminar` | ✔ |  |  |  |  |  |
| Administración | `Perfiles.Gestionar` · `Parametros.Gestionar` | ✔ |  |  |  |  |  |
| Administración | `Auditoria.Ver` | ✔ |  |  |  | ✔ |  |
| Reportes | `Reportes.R01.Ver` Stock consolidado | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| Reportes | `Reportes.R02.Ver` Bajo mínimo y sin stock | ✔ | ✔ | ✔ |  | ✔ |  |
| Reportes | `Reportes.R03.Ver` Vencimientos | ✔ | ✔ | ✔ | ✔ | ✔ |  |
| Reportes | `Reportes.R04.Ver` Disponibilidad | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| Reportes | `Reportes.R05.Ver` Conteo físico y exactitud | ✔ | ✔ |  |  | ✔ |  |
| Reportes | `Reportes.R06.Ver` Historial de cargas | ✔ | ✔ |  |  | ✔ |  |
| Reportes | `Reportes.R07.Ver` Auditoría de cambios | ✔ |  |  |  | ✔ |  |
| Reportes | `Reportes.R08.Ver` Usuarios y perfiles | ✔ |  |  |  |  |  |
| Reportes | `Reportes.R09.Ver` Rotación de inventario | ✔ | ✔ | ✔ |  | ✔ |  |
| Reportes | `Reportes.R10.Ver` Sobreinventario | ✔ | ✔ | ✔ |  | ✔ |  |
| Reportes | `Reportes.R11.Ver` Sugerencia de reposición | ✔ | ✔ | ✔ |  | ✔ |  |
| Reportes | `Reportes.R12.Ver` Tablero de indicadores de gestión | ✔ | ✔ |  |  | ✔ |  |

Reglas de la matriz:
- El perfil Administrador conserva siempre `Usuarios.*` y `Perfiles.Gestionar`; la pantalla no
  permite quitárselos.
- No se puede desactivar al último administrador activo ni el administrador puede desactivarse a sí mismo.
- Los permisos se consultan en la base con caché corta que se invalida al guardar la matriz, de modo
  que los cambios rigen desde la siguiente solicitud (HU20 CA3). Al cambiar el perfil o el estado de
  un usuario se renueva su sello de seguridad para cerrar sus sesiones abiertas.
- Las opciones de menú y los botones se muestran según los permisos, pero la protección real es la
  política `[Authorize(Policy = ...)]` en cada acción del controlador.

---

## 6. Catálogo de reportes

El centro de reportes (`/Reportes`) agrupa por tipo los reportes activos permitidos al usuario. El
catálogo vive en `rpt.reporte` y se siembra con estos registros:

| Código | Reporte | Tipo | Historias | Sprint | Ruta | Filtros |
|---|---|---|---|---|---|---|
| R01 | Stock consolidado | Operativo | HU01, HU11 | 1 | `/Reportes/Stock` | Categoría, proveedor, laboratorio, almacén, estado, texto, fecha de corte |
| R02 | Productos bajo mínimo y sin stock | Operativo | HU02 | 2 | `/Reportes/BajoMinimo` | Categoría, proveedor, almacén |
| R03 | Vencimientos | Operativo | HU03 | 2 | `/Reportes/Vencimientos` | Horizonte de días, categoría, almacén, estado de vencimiento |
| R04 | Disponibilidad de productos | Operativo | HU07 | 2 | `/Reportes/Disponibilidad` | Texto (código o nombre) |
| R05 | Conteo físico y exactitud | De control | HU14 | 2 | `/Reportes/Conteos` | Conteo, almacén |
| R06 | Historial de cargas | De control | HU13, HU21 | 1 | `/Reportes/Cargas` | Rango de fechas, tipo, estado |
| R07 | Auditoría de cambios | De administración | RNF10 | 2 | `/Reportes/Auditoria` | Rango de fechas, usuario, entidad, acción |
| R08 | Usuarios y perfiles | De administración | HU15, HU16 | 2 | `/Reportes/Usuarios` | Perfil, estado |
| R09 | Rotación de inventario | De gestión | HU04 | 3 | `/Reportes/Rotacion` | Periodo, categoría, proveedor, almacén, texto, clase de rotación |
| R10 | Sobreinventario | De gestión | HU05 | 3 | `/Reportes/Sobreinventario` | Periodo, categoría, proveedor, almacén, texto, motivo |
| R11 | Sugerencia de reposición | De gestión | HU06 | 3 | `/Reportes/Reposicion` | Periodo, categoría, proveedor, almacén, texto |
| R12 | Tablero de indicadores de gestión | De gestión | HU08, HU09, HU10 | 4 | `/Reportes/Indicadores` | Periodo, categoría, proveedor, almacén, texto |

R09, R10 y R11 se sembraron inactivos y se activaron con el Sprint 3, y R12 con el Sprint 4: al
arrancar, la aplicación agrega su permiso una sola vez a los perfiles que lo tienen en la matriz por
defecto, sin tocar los demás cambios del administrador (DD48). Con el Sprint 4 los doce reportes están
activos y la matriz ya no muestra etiquetas de sprint.

Exportación (HU12): R01, R02, R03, R09, R10, R11 y R12 tienen «Exportar a Excel»; toda pantalla de
consulta tiene «Imprimir o guardar en PDF» (§7.13).

Cada consulta de reporte se registra en `rpt.consulta` (usuario, reporte, filtros, duración en
milisegundos). Sirve para evidenciar el indicador «tiempo de generación de reportes» de la tesis.

---

## 7. Indicadores y reglas de negocio

### 7.1 Franja de indicadores

Componente `IndicadoresViewComponent` que recibe una lista de `Indicador` (título, valor,
formato, tono, detalle, enlace, icono) construida por el servicio de cada pantalla. Orden fijo de
cada pantalla de consulta: encabezado (título y «Datos actualizados al dd/MM/yyyy HH:mm») →
franja de indicadores → filtros → contenido.

Indicadores del panel de inicio (respetan los filtros aplicados):

| Código | Indicador | Tono | Enlace |
|---|---|---|---|
| I01 | Productos activos | Neutro | R01 |
| I02 | Unidades disponibles | Neutro | R01 |
| I03 | Valor del inventario (S/), solo con `Stock.VerCostos` | Neutro | R01 |
| I04 | Productos sin stock | Rojo `#B42318` | R02 |
| I05 | Productos bajo mínimo | Ámbar `#B54708` | R02 |
| I06 | Productos en sobreinventario | Azul `#3657A8` | R01 filtrado |
| I07 | Lotes por vencer (≤ horizonte) y vencidos | Ámbar / rojo | R03 |
| I08 | Exactitud del último conteo cerrado (%), o «Sin datos» | Verde si ≥ 95 %, ámbar si menor | R05 |

Indicadores de cada reporte:

| Reporte | Indicadores superiores |
|---|---|
| R01 | Productos, unidades disponibles, valor (con permiso), sin stock, bajo mínimo, sobreinventario |
| R02 | Productos sin stock, productos bajo mínimo, unidades faltantes para llegar al mínimo, valor estimado de reposición (con permiso) |
| R03 | Lotes vencidos, unidades vencidas, valor vencido (con permiso), lotes por vencer en ≤ 30 días, en ≤ 60 días y en ≤ horizonte |
| R04 | Coincidencias, con stock disponible, sin stock disponible |
| R05 | Exactitud (%), lotes contados, lotes con diferencia, diferencia absoluta total en unidades |
| R06 | Fecha de la última carga completada, filas cargadas, filas rechazadas, porcentaje de rechazo |
| R07 | Cambios de hoy, cambios de los últimos 7 días, eliminaciones, desactivaciones y anulaciones |
| R08 | Usuarios activos, solicitudes pendientes, cuentas bloqueadas, cuentas inactivas |
| R09 | Productos de alta rotación, de rotación media, de baja rotación, sin movimiento (y cuántos tienen stock), unidades consumidas en el periodo |
| R10 | Productos en sobreinventario, sobre el máximo, sin ventas en el periodo, con cobertura excesiva, unidades en exceso, valor inmovilizado (con permiso) |
| R11 | Productos a reponer, sin stock disponible, unidades sugeridas, costo estimado de la compra (con permiso) |
| R12 | Quiebres de stock, disponibilidad de productos, exactitud del inventario, productos en sobreinventario, rotación del inventario, alertas de stock, lotes vencidos o por vencer, tiempo promedio de los reportes |

Requisitos de presentación: tarjetas con texto además del color (accesibilidad), cuatro por fila en
escritorio, dos en tableta y una en teléfono; cada tarjeta enlaza al reporte filtrado
correspondiente; los valores en soles usan `S/ 1,234.56` y las cantidades separador de miles.

### 7.2 Estado del stock (por producto)
- Stock total = suma de `inv.stock.cantidad` de los lotes con estado «Activo».
- Stock disponible = stock total sin los lotes vencidos (DD26).
- Estado, calculado con el stock disponible: Sin stock (= 0); Bajo mínimo (0 < stock < mínimo);
  Normal (mínimo ≤ stock ≤ máximo); Sobreinventario (> máximo). Si el producto no tiene máximo
  definido, nunca se clasifica como Sobreinventario; con mínimo 0, nunca como Bajo mínimo.
- Los umbrales mínimo y máximo pertenecen al SBI (DD17): se copian de `latgroup` solo cuando el
  producto se inserta por primera vez y después los mantiene el Jefe de Almacén (HU17).
- Con filtro de almacén, el cálculo se limita a ese almacén.

### 7.3 Orden de criticidad (HU02 CA2)
Primero «Sin stock»; luego «Bajo mínimo» por cobertura ascendente (stock disponible / stock mínimo);
a igual cobertura, por nombre.

### 7.4 Vencimiento (por lote)
- Vencido: fecha de vencimiento < hoy. Por vencer: 0 ≤ días restantes ≤ horizonte. Vigente: el resto.
- Lote sin fecha de vencimiento: se considera vigente y se informa como observación de calidad de datos.
- Horizonte: parámetro `DiasAlertaVencimiento` (90 por defecto), modificable en el filtro de R03.

### 7.5 Validaciones de carga (paridad con el Sprint 1)
Se aplican en `etl.usp_validar_carga` a cada fila de staging. Una fila con rechazo no se aplica.

| Regla | Motivo registrado |
|---|---|
| Campo obligatorio vacío: código, nombre, categoría, almacén, lote, stock actual, mínimo, máximo, costo | «Campo obligatorio vacío: {columna}.» |
| Código de producto de más de 50 caracteres | «El código de producto supera los 50 caracteres.» |
| Valor no numérico en stock o costo | «Valor no numérico en {columna}: «{valor}».» |
| Valor negativo | «Valor negativo en {columna}.» |
| Mínimo mayor que máximo | «El stock mínimo es mayor que el stock máximo.» |
| Fecha de vencimiento inválida (formatos dd/MM/yyyy, yyyy-MM-dd y fecha de Excel) | «Fecha de vencimiento inválida: «{valor}».» |
| RUC que no tiene 11 dígitos | «El RUC del proveedor debe tener 11 dígitos.» |
| Duplicado de producto + lote + almacén en la misma carga | «Fila duplicada: mismo producto, lote y almacén.» |
| Producto administrado desde `latgroup` (solo importación de archivos) | «El producto se administra desde latgroup; actualízalo mediante la sincronización.» |

- Estructura inválida (faltan columnas obligatorias o no hay filas): la carga queda «Fallida» sin
  tocar datos (HU13 CA2).
- Porcentaje de rechazo > `MaxPorcentajeRechazo` (20): la carga queda «Fallida» y se revierte (DD13).
- Sincronización con `latgroup`: además, si la fuente devuelve menos del 80 % de los productos de la
  última carga completada, la carga queda «Fallida» por extracción sospechosa (DD24).
- RUC con dígito verificador inválido en datos de `latgroup`: el proveedor se migra sin RUC y se
  registra una advertencia (severidad «Advertencia», no cuenta para el umbral).
- En el mantenimiento de proveedores (HU19) el RUC se valida completo: 11 dígitos, prefijo 10, 15,
  16, 17 o 20, y dígito verificador (factores 5, 4, 3, 2, 7, 6, 5, 4, 3, 2; dígito = 11 − (suma mod 11);
  10 → 0 y 11 → 1).

### 7.6 Mantenimiento
- Producto: código único (máximo 50), nombre obligatorio (máximo 200), categoría y unidad
  obligatorias, mínimo ≥ 0; máximo opcional (vacío = sin máximo definido) y, si se indica, ≥ mínimo.
- Lote: número único por producto (máximo 50); vencimiento ≥ fabricación; stock ≥ 0 por almacén;
  costo unitario ≥ 0.
- Ajuste de stock: solo lotes con origen distinto de `LATGROUP`; motivo obligatorio (mínimo 10
  caracteres); genera `inv.movimiento` de tipo AJUSTE_POSITIVO o AJUSTE_NEGATIVO.
- Concurrencia optimista con `rowversion`: si otro usuario cambió el registro, se informa y se pide recargar.
- Eliminación (DD18): física solo sin dependencias; con dependencias, producto y catálogos se
  desactivan, el lote se anula y el usuario se desactiva. Un usuario pendiente o rechazado, que nunca
  ingresó, sí puede eliminarse físicamente.
- Toda operación de mantenimiento queda en `seg.auditoria` (RNF10).

### 7.7 Conteo físico y exactitud
- Exactitud (%) = [1 − Σ|contado − sistema| / Σ contado] × 100, con los lotes del conteo cerrado.
- Si Σ contado = 0 o no hay conteos cerrados: «Sin datos suficientes».
- Un conteo cerrado no se modifica ni se elimina; puede haber varios conteos por almacén y fecha.

### 7.8 Parámetros del sistema (`seg.parametro`)

| Clave | Valor por defecto | Descripción |
|---|---|---|
| `DiasAlertaVencimiento` | 90 | Horizonte de «por vencer» |
| `MaxPorcentajeRechazo` | 20 | Umbral para anular una carga |
| `MinPorcentajeExtraccion` | 80 | Mínimo de productos respecto de la carga anterior |
| `MetaExactitud` | 95 | Meta de exactitud del inventario (%); ajustar a la meta definida en la tesis |
| `TamanoPagina` | 25 | Filas por página en listados |
| `DiasPeriodoRotacion` | 90 | Días del periodo por defecto para calcular el consumo (R09, R10 y R11); rango 7 a 730 |
| `DiasRotacionAlta` | 30 | Días de inventario hasta los que la rotación es alta; debe ser menor que `DiasRotacionBaja` |
| `DiasRotacionBaja` | 90 | Días de inventario a partir de los cuales la rotación es baja |
| `DiasCoberturaExceso` | 180 | Días de inventario a partir de los cuales hay sobreinventario |
| `DiasCoberturaReposicion` | 30 | Días de consumo que cubre la sugerencia de reposición, además del mínimo |

### 7.9 Consumo y rotación (HU04, DD44, DD45)
- Consumo del periodo = ventas (`SALIDA` con transacción `MSV`) − devoluciones de clientes
  (`INGRESO` con transacción `MDC`), sumadas en todos los almacenes o en el almacén filtrado. Los
  traslados (`NS`, `NIN`), las compras (`MCO`), los ajustes del SBI y las sincronizaciones no son
  demanda. Si el resultado es negativo, el consumo es 0.
- Periodo por defecto: los `DiasPeriodoRotacion` días que terminan en la fecha de la última carga
  completada (hasta ahí llegan los movimientos), o en la fecha de hoy si no hay cargas. El filtro
  admite otro periodo; nunca termina después de hoy ni dura más de 730 días. Un periodo con la fecha
  inicial posterior a la final se reemplaza por el periodo por defecto, con un aviso.
- Consumo promedio diario = consumo del periodo / días del periodo (ambos extremos incluidos).
- Días de inventario = stock disponible / consumo promedio diario (sin consumo, no se calcula).
- Rotación (veces) = consumo del periodo / stock disponible (sin stock, no se calcula).
- Clase: alta si los días de inventario son ≤ `DiasRotacionAlta`; media si son ≤ `DiasRotacionBaja`;
  baja si son mayores; sin movimiento si no hubo consumo. Un producto sin stock y con ventas tiene 0
  días de inventario: rotación alta (y aparece en R11).
- Los resultados intermedios (días de inventario, cobertura y stock objetivo) se redondean a 6 decimales, para que
  una división periódica no mueva un producto de clase ni sume una unidad en el límite exacto.
- Orden de R09: alta, media, baja y sin movimiento; dentro de cada clase, por días de inventario
  ascendentes y, sin movimiento, primero los que tienen stock.

### 7.10 Sobreinventario (HU05, DD46)
Se evalúa con el stock disponible, en este orden:
1. **Sobre el máximo:** stock disponible > máximo definido. Exceso = stock − máximo.
2. **Sin ventas en el periodo:** hay stock disponible y el consumo es 0. Exceso = todo el stock.
3. **Cobertura excesiva:** stock disponible > consumo diario × `DiasCoberturaExceso`. Exceso = stock −
   consumo diario × `DiasCoberturaExceso`.

Valor del exceso = exceso × costo promedio del stock disponible (valor disponible / stock disponible),
solo con `Stock.VerCostos`. Orden: por motivo y de mayor a menor exceso. El indicador I06 del panel y
el estado «Sobreinventario» de R01 siguen siendo solo el criterio del máximo (§7.2).

### 7.11 Sugerencia de reposición (HU06, DD47)
- Stock objetivo = mínimo + consumo diario × `DiasCoberturaReposicion`, sin pasar del máximo si está
  definido.
- Cantidad sugerida = stock objetivo − stock disponible (negativo se toma como 0), redondeada al entero
  superior; con máximo, nunca más de lo que cabe hasta el máximo. Solo se listan los productos con
  cantidad sugerida mayor que cero.
- Sin consumo en el periodo, la sugerencia solo repone hasta el mínimo (igual que el faltante de R02).
- Orden de urgencia: primero sin stock disponible; luego por días de inventario ascendentes (los que
  no tienen consumo, al final) y por nombre.
- Costo estimado = cantidad sugerida × costo del último lote registrado del producto, solo con
  `Stock.VerCostos`.

### 7.12 Quiebres de stock y disponibilidad (HU08, DD50)
- Stock disponible de un producto al cierre de cada día del periodo = suma de sus lotes activos y no
  vencidos ese día en los almacenes que cuentan como disponibles (o en el almacén filtrado), igual que
  el stock disponible (DD26, DD31). Se reconstruye hacia atrás desde el stock vigente: el saldo de un
  día es el del día siguiente menos el efecto de los movimientos del día siguiente (ingresos y ajustes
  positivos suman; salidas y ajustes negativos restan; las sincronizaciones no cuentan).
- Quiebre: día en que el stock disponible de un producto llega a cero (o menos) después de haber tenido
  unidades el día anterior. Si el producto ya estaba en cero el día anterior al periodo, ese cero no
  cuenta como un quiebre nuevo.
- Días sin stock: días del periodo con stock disponible en cero, solo de los productos que tuvieron
  stock en algún día del periodo (o el día anterior); los que nunca tuvieron stock no se evalúan.
- Disponibilidad (%) = [1 − días sin stock / (productos evaluados × días del periodo)] × 100, con dos
  decimales; «Sin datos» si no hay productos evaluados.
- Los quiebres se agrupan por el mes del día en que ocurrieron. Antes del primer movimiento
  registrado no se puede saber si hubo quiebres: el tablero lo avisa.

### 7.13 Exportación e impresión (HU12, DD51)
- Excel (.xlsx, ClosedXML): título con el código del reporte, empresa, fecha y hora de generación,
  usuario y perfil, «Datos actualizados al», filtros con los nombres de los catálogos, número de filas,
  los mismos indicadores de la franja superior y la tabla completa con autofiltro, encabezado fijo y
  formatos de número y fecha. Los valores en soles solo se agregan con `Stock.VerCostos`.
- Nombre del archivo: `Rxx_nombre-del-reporte_AAAAMMDD-HHMM.xlsx`, sin tildes ni espacios.
- PDF: el botón «Imprimir o guardar en PDF» abre el diálogo de impresión del navegador, que permite
  guardar como PDF. La hoja de impresión (A4 horizontal) oculta el menú lateral, la sesión, los
  filtros, los botones y la paginación, y agrega una línea con la fecha de impresión, el usuario y la
  fecha de actualización de los datos. Imprime la página visible; la lista completa va en Excel.
