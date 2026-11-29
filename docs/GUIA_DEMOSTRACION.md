# Guion de demostración · Sustentación final (15 minutos)

Objetivo: mostrar las funcionalidades principales de los cuatro sprints con los datos reales migrados de
`latgroup` y cómo cambia lo que ve cada perfil. La rúbrica pide una demostración de al menos 10 minutos;
este guion dura 15 y los bloques marcados con «(opcional)» se pueden saltar si el tiempo es corto. Cada
bloque indica el usuario, qué mostrar y qué historia o criterio evidencia.

## Antes de la demostración (20 minutos antes)

1. Inicia la aplicación compilada en Release (más rápida):
   `dotnet run -c Release --project src/SBI.Web` y abre la dirección que muestra la consola.
2. Comprueba que existen los usuarios de demostración (`jalmacen`, `compras`, `ventas`, `gerencia`,
   `consulta`); si no, ejecuta `dotnet run --project src/SBI.Web -- --sembrar-demo`.
3. Abre **dos ventanas** del navegador: una normal y otra en modo privado, para tener dos sesiones a la
   vez (por ejemplo, administrador y consulta).
4. Ten a mano un texto de búsqueda real, por ejemplo «elasti» o «colageno».
5. En «Conteo físico» (como `jalmacen`) puede quedar abierto un conteo de prueba del «ALMACEN DE
   ENFERMERIA»: úsalo en el bloque 6 o descártalo y abre uno nuevo.
6. Ten Excel abierto para mostrar el archivo exportado del bloque 10.
7. No modifiques productos de `latgroup` durante la demostración: en el bloque 5 se crea un producto de
   prueba propio («DEMO-001») que al final se desactiva.
8. Si vas a mostrar costos, recuerda que son datos internos de la empresa: para el público usa los perfiles
   `ventas` o `consulta`, o comenta los valores sin leerlos.

## Desarrollo

| N.º | Minuto | Usuario | Qué mostrar | Evidencia |
|---|---|---|---|---|
| 1 | 0:00 – 1:00 | — | Problema y solución en una diapositiva: antes, Excel manual y sin indicadores; ahora, `latgroup` (solo lectura) → carga validada → SQL Server → aplicación web y Power BI. | Contexto |
| 2 | 1:00 – 2:00 | `consulta` | Inicio de sesión. Menú reducido; panel con los indicadores **arriba** (antes de filtros y gráficos). Escribir en la barra `/Reportes/Vencimientos` → «Acceso denegado». | HU15, RNF11, HU20 CA2 |
| 3 | 2:00 – 3:00 | (sin sesión) y `admin` | «Solicitar acceso» con un nombre nuevo → «Solicitud enviada»; intentar ingresar → «cuenta no habilitada». Como `admin`: contador en «Usuarios», **Solicitudes pendientes**, aprobar con perfil «Consulta». | HU16 CA1–CA3 |
| 4 | 3:00 – 4:00 | `jalmacen` | **Cargas de datos › Sincronizar con latgroup** con «Solo simular»: filas leídas, rechazadas con su motivo, sin cambios. **Historial de cargas** (R06) con la carga real del 10/10/2026. | HU13, HU21 |
| 5 | 4:00 – 5:00 | `jalmacen` | Panel: bloque **Alertas de stock**; tarjeta «Productos sin stock» → R02 con faltantes. Filtro por categoría en R01 (la dirección guarda los filtros). R03 Vencimientos: cambiar el horizonte de 90 a 365 días. | HU01, HU02, HU03, HU11 |
| 6 | 5:00 – 6:30 | `jalmacen` | **Productos y lotes › Registrar producto** «DEMO-001» (primero con un código repetido: error junto al campo). En su detalle, **Registrar lote** con stock en dos almacenes; **Ajustar stock** con motivo. **Eliminar** «DEMO-001»: se desactiva porque tiene lotes. | HU17, HU18, DD18 |
| 7 | 6:30 – 7:30 | `jalmacen` | **Conteo físico**: registrar cantidades sin ver el stock del sistema, **Guardar y cerrar**. **Exactitud del inventario** (R05): exactitud y diferencias por lote. | HU14 |
| 8 | 7:30 – 8:00 | `ventas` | Buscador **«¿Hay stock?»** con un texto parcial y sin tildes: stock disponible por almacén. Ningún valor en soles en pantalla. | HU07, HU20 CA4 |
| 9 | 8:00 – 9:30 | `compras` | Menú **Análisis**: **Rotación** (alta, media, baja y sin movimiento; cambiar el periodo y ver cómo se recalcula), **Sobreinventario** (motivo y unidades en exceso) y **Sugerencia de reposición** (primero los productos sin stock; cantidad = mínimo + 30 días de consumo − stock). | HU04, HU05, HU06 |
| 10 | 9:30 – 11:30 | `gerencia` | **Tablero de gestión** (R12): los ocho indicadores arriba. **Quiebres de stock** por mes y por producto, con los días sin stock; cambiar el periodo a 30 días. **Exactitud del inventario** con los productos de mayor diferencia (o el mensaje «no hay datos suficientes» si no hay conteos cerrados). Clic en «Alertas de stock» → R02 con los mismos filtros. | HU08, HU09, HU10 |
| 11 | 11:30 – 12:30 | `compras` | En **Sugerencia de reposición**, **Exportar a Excel**: abrir el archivo (título, filtros, indicadores y todas las filas). **Imprimir o guardar en PDF**: vista previa sin menú ni filtros, con «Impreso el …». Con `ventas`, exportar R01: el archivo no tiene columnas en soles. | HU12 CA1–CA3 |
| 12 | 12:30 – 13:30 | `admin` y `consulta` | **Perfiles y permisos**: marcar «Vencimientos» para Consulta y guardar; en la ventana de `consulta`, recargar: aparece sin volver a ingresar. Desmarcarlo. **Auditoría de cambios** (R07): el producto, el lote, el ajuste y el cambio de permisos de esta demostración. | HU20 CA1, CA3, RNF10 |
| 13 | 13:30 – 14:30 | — | (opcional) Power BI Desktop conectado a `dw.vw_stock_vigente`: los mismos totales que el panel (`docs/GUIA_POWERBI.md`). | RF03, DD02 |
| 14 | 14:30 – 15:00 | — | Cierre: datos reales (151 productos, 61 almacenes, 28 362 movimientos), tiempos medidos (todas las pantallas por debajo de 10 s), pruebas automáticas en verde por tipo (`docs/EVIDENCIAS_PRUEBAS.md`) y los 97 puntos del backlog implementados. | RNF05, calidad |

## Qué cambia según el perfil (para comentar durante el recorrido)

| Perfil | Menú y reportes | Costos en soles | Puede modificar |
|---|---|---|---|
| Administrador | Todo, incluida Administración | Sí | Todo |
| Jefe de Almacén | Panel, R01–R06, R09–R12, Mantenimiento, Conteo físico, Cargas | Sí | Productos, lotes, stock, catálogos, cargas y conteos |
| Responsable de Compras | Panel, R01–R04, R09–R11 | Sí | Nada |
| Responsable de Ventas | Panel, R01, R03, R04 | No | Nada |
| Gerente de Operaciones | Panel, R01–R07, R09–R12, conteos y cargas en consulta | Sí | Nada |
| Consulta | Panel, R01, R04 | No | Nada |

## Si algo falla durante la demostración

| Situación | Qué hacer |
|---|---|
| La página tarda la primera vez | Es la carga en frío; la segunda consulta es inmediata. Abre las pantallas una vez antes de empezar. |
| «Acceso denegado» con un perfil | Es el comportamiento esperado si el perfil no tiene el permiso: úsalo como evidencia de HU20. |
| No hay conteos cerrados | El tablero muestra «No hay datos suficientes» (HU09 CA3); cierra el conteo del bloque 7 y recarga. |
| El navegador no abre el diálogo de impresión | Usa Ctrl + P; la hoja de impresión se aplica igual. |

## Después de la demostración

- Deja desactivado el producto «DEMO-001» (sus lotes y movimientos se conservan en el historial).
- Si aprobaste una cuenta de prueba, desactívala o elimínala en «Usuarios».
- Comprueba en «Perfiles y permisos» que la matriz quedó como al inicio.
