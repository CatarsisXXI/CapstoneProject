# Manual de usuario · SBI-PE Pharma Elite

Guía breve para usar el sistema según tu perfil (RNF09). Cada persona ve solo el menú, los reportes y
las acciones que su perfil permite; si intentas abrir otra pantalla, incluso escribiendo la dirección,
el sistema muestra «Acceso denegado».

## 1. Ingresar al sistema

1. Abre la dirección del sistema e ingresa tu **usuario** y **contraseña**.
2. Si aún no tienes cuenta, pulsa **Solicitar acceso**, completa tus datos y espera a que el
   administrador apruebe tu solicitud y te asigne un perfil. Mientras tanto no podrás ingresar.
3. Si el administrador te dio una contraseña temporal, el sistema te pedirá cambiarla al ingresar.
   La contraseña debe tener al menos 10 caracteres, con mayúscula, minúscula, número y símbolo.
4. Tras **5 intentos fallidos** la cuenta se bloquea **15 minutos**. Si olvidaste tu contraseña, pide
   al administrador que la restablezca.
5. Para salir, pulsa **Cerrar sesión** en la parte superior derecha.

## 2. Cómo está organizada cada pantalla

- **Menú lateral:** «Situación general», reportes y los grupos «Análisis», «Mantenimiento», «Control» y
  «Administración», según tu perfil.
- **Encabezado:** título de la pantalla y «Datos actualizados al …», la fecha de la última carga de datos.
  Si tu perfil lo permite, verás el buscador **«¿Hay stock?»** para consultar la disponibilidad de un
  producto desde cualquier pantalla.
- **Indicadores:** tarjetas con las cifras clave, siempre en la parte superior. Muchas son enlaces:
  al pulsarlas se abre el reporte ya filtrado.
- **Filtros:** se combinan entre sí; pulsa **Aplicar** para ver el resultado y **Limpiar filtros**
  para volver a la vista completa. La dirección de la página guarda los filtros, así que puedes
  compartirla o recargarla.
- **Exportar e imprimir:** encima del contenido de cada reporte están **Exportar a Excel** (descarga un
  `.xlsx` con los mismos filtros, columnas e indicadores y con todas las filas, no solo la página que
  ves) e **Imprimir o guardar en PDF** (abre el diálogo de impresión; elige «Guardar como PDF» como
  impresora). La versión impresa no lleva el menú ni los filtros, e incluye la fecha de impresión y tu
  usuario. Si tu perfil no ve costos, el archivo tampoco los tiene.

### Cómo leer los estados

| Estado | Significado |
|---|---|
| Sin stock | No hay unidades disponibles |
| Bajo mínimo | Hay stock, pero menos que el mínimo definido para el producto |
| Normal | Entre el mínimo y el máximo |
| Sobreinventario | Más que el máximo (solo si el producto tiene máximo) |
| Vencido · Por vencer · Vigente | Por lote: vencido antes de hoy; por vencer dentro del horizonte (90 días por defecto) |

El **stock disponible** no cuenta los lotes vencidos ni anulados, ni los almacenes de cuarentena,
contramuestras, devoluciones y bajas.

## 3. Qué puede hacer cada perfil

### Jefe de Almacén
- **Cargas de datos:** sincroniza con `latgroup` (marca «Solo simular» para revisar sin guardar) o importa
  un archivo `.xlsx` o `.csv` con la plantilla. Al terminar verás las filas cargadas y rechazadas con su motivo.
- **Productos y lotes:** registra, modifica, desactiva o reactiva productos. En el detalle de un
  producto puedes registrar lotes con su stock inicial por almacén.
  - Un producto con lotes o movimientos no se borra: se **desactiva** y se conserva su historial.
  - **Ajustar stock** (solo lotes registrados en el SBI): escribe la cantidad que debe quedar y el motivo
    (al menos 10 caracteres). La diferencia queda como movimiento de ajuste.
  - Los lotes que vienen de `latgroup` se actualizan con la sincronización; si encuentras diferencias,
    regístralas con el conteo físico.
  - **Anular un lote:** indica el motivo; su stock deja de sumarse en los reportes.
- **Catálogos:** categorías, laboratorios, unidades, proveedores (RUC de 11 dígitos válido) y almacenes.
  Un elemento en uso se desactiva en lugar de borrarse.
- **Conteo físico:** elige el almacén y la fecha y pulsa **Abrir conteo**. Escribe lo que cuentas (0 si
  un lote no está); puedes **Guardar avance** y seguir después. El stock del sistema no se muestra
  mientras cuentas. Al terminar, **Guardar y cerrar conteo**: ya no se podrá modificar y verás la
  exactitud en «Exactitud del inventario».
- **Reportes:** stock consolidado, bajo mínimo, vencimientos, disponibilidad, exactitud e historial de cargas.
- **Análisis:** tablero de gestión (ver Gerente de Operaciones), rotación, sobreinventario y sugerencia de
  reposición (ver Responsable de Compras).

### Responsable de Compras
- **Bajo mínimo:** productos que necesitan reposición, del más crítico al menos crítico, con las
  unidades que faltan para el mínimo y el valor estimado de reposición.
- **Vencimientos:** lotes vencidos y por vencer; cambia el horizonte de días en el filtro para
  anticiparte (no cambia el valor del sistema para los demás).
- **Stock consolidado** y **Disponibilidad**, con costos y valores en soles.
- **Rotación** (menú «Análisis»): cuánto se vendió de cada producto en el periodo (ventas menos
  devoluciones; los traslados entre almacenes no cuentan) y para cuántos días alcanza su stock a ese
  ritmo. Alta rotación: hasta 30 días; media: de 31 a 90; baja: más de 90; sin movimiento: no se vendió.
  Por defecto se analizan los 90 días que terminan en la última actualización de los datos; cambia
  «Desde» y «Hasta» para otro periodo.
- **Sobreinventario:** productos con más stock del necesario, con el motivo (sobre el máximo, sin
  ventas en el periodo o stock para más de 180 días), las unidades que sobran y el valor inmovilizado.
  Antes de volver a comprarlos, revisa esta lista.
- **Sugerencia de reposición:** qué productos pedir y cuántas unidades, del más urgente (sin stock) al
  menos urgente. La cantidad cubre el mínimo más 30 días de consumo, sin pasar del máximo, y viene
  con su costo estimado. Es una guía: la orden de compra se sigue emitiendo en `latgroup`.

### Responsable de Ventas
- **¿Hay stock?:** escribe parte del nombre o el código (no importan mayúsculas ni tildes) y verás el
  stock disponible por almacén y el lote que vence primero.
- **Vencimientos** y **Stock consolidado**, sin costos ni valores en soles.

### Gerente de Operaciones
- Consulta todo sin modificar: panel, reportes, cargas, conteos, **Exactitud del inventario**,
  **Auditoría de cambios** (quién cambió qué, cuándo y los valores anteriores y nuevos) y los reportes
  de **Análisis** (rotación, sobreinventario y sugerencia de reposición).
- **Tablero de gestión** (menú «Análisis»): los indicadores del inventario en una sola pantalla, con el
  mismo periodo y los mismos filtros de los reportes de análisis:
  - **Quiebres de stock:** cuántas veces un producto con stock se quedó en cero en el periodo, por mes y
    por producto, con los días que estuvo sin stock y la fecha del último quiebre.
  - **Disponibilidad de productos:** porcentaje de días con stock de los productos que tuvieron stock en
    el periodo.
  - **Exactitud del inventario:** la del último conteo cerrado, con la serie de los últimos conteos y los
    productos con mayor diferencia entre lo contado y lo registrado. Si aún no hay conteos cerrados, el
    tablero lo indica.
  - **Sobreinventario, rotación, alertas de stock, lotes vencidos o por vencer** y **tiempo promedio de
    los reportes**.
  - Cada tarjeta lleva a su reporte de detalle con los mismos filtros. Para la lista completa de los
    quiebres, usa **Exportar a Excel**.

### Consulta
- Panel, **Stock consolidado** y **Disponibilidad**, sin costos.

### Administrador (Encargado de TI)
- **Usuarios:** aprueba (asignando perfil) o rechaza (con motivo) las solicitudes pendientes; el número
  junto a «Usuarios» indica cuántas hay. También puede registrar usuarios con contraseña temporal,
  cambiar su perfil o estado y restablecer contraseñas. Una cuenta que ya usó el sistema se desactiva
  en lugar de borrarse, y siempre debe quedar al menos un administrador activo.
- **Perfiles y permisos:** marca en la matriz qué puede hacer y qué reportes ve cada perfil. Los
  cambios rigen desde la siguiente página que abra el usuario y quedan en la auditoría.
- **Parámetros:** días de alerta de vencimiento, porcentaje máximo de rechazo, porcentaje mínimo de
  extracción frente a la carga anterior, meta de exactitud, filas por página y los de análisis:
  días del periodo de consumo, límites de rotación alta y baja, días de cobertura que se consideran
  sobreinventario y días de consumo que cubre la sugerencia de reposición.
- **Usuarios y perfiles** y **Auditoría de cambios**.

## 4. Mensajes frecuentes

| Mensaje | Qué hacer |
|---|---|
| «Acceso denegado» | Tu perfil no tiene esa opción. Si la necesitas, pídela al administrador. |
| «Tu cuenta no está habilitada» | Tu solicitud está pendiente, fue rechazada o la cuenta está inactiva. |
| «Otro usuario modificó este registro…» | Alguien guardó antes que tú. Recarga la página y repite tu cambio. |
| «Este lote proviene de latgroup…» | Su stock solo cambia con la sincronización; registra la diferencia con el conteo físico. |
| «…se desactivó en lugar de eliminarse» | El registro tiene historial; puedes reactivarlo cuando lo necesites. |
| Carga en estado «Fallida» | Hubo un problema (por ejemplo, más del 20 % de filas con errores) y no se cambió nada. Revisa los motivos en el detalle de la carga y vuelve a cargar. |
