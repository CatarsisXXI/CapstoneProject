# Trazabilidad de las pruebas

Relación historia → criterio de aceptación → prueba automatizada → resultado, y requisito → componente.
Generado a partir de `docs/REQUISITOS.md`, del código de `tests/SBI.Pruebas` y de los resultados de `dotnet test` por tipo (`docs/evidencias/pruebas/*.trx`)
del 28/11/2026: **486 de 486 pruebas correctas**, 0 fallidas y 0 omitidas.

Convención: el nombre de cada prueba empieza con el código del criterio que verifica (por ejemplo,
`HU02_CA1_…`). En «Casos», una prueba con datos (`[Theory]`) cuenta cada combinación de datos que ejecuta.

## 1. Resumen por historia

| Historia | Sprint | Criterios | Criterios con prueba |
|---|---|---|---|
| HU13 · Actualizar la información del sistema mediante un procedimiento sencillo | 1 | 3 | 3 de 3 ✔ |
| HU01 · Visualizar en un solo tablero el stock actual de todos los productos | 1 | 3 | 3 de 3 ✔ |
| HU11 · Filtrar la información por categoría, proveedor y periodo de tiempo | 1 | 3 | 3 de 3 ✔ |
| HU21 · Migrar y sincronizar los datos desde la base latgroup | 1 | 5 | 5 de 5 ✔ |
| HU02 · Identificar los productos cuyo stock está por debajo del mínimo establecido | 2 | 3 | 3 de 3 ✔ |
| HU03 · Conocer los productos vencidos y los próximos a vencer | 2 | 3 | 3 de 3 ✔ |
| HU07 · Consultar rápidamente la disponibilidad de un producto por su nombre o código | 2 | 3 | 3 de 3 ✔ |
| HU14 · Registrar el resultado del conteo físico de los productos | 2 | 3 | 3 de 3 ✔ |
| HU15 · Asignar perfiles de acceso a los usuarios del sistema | 2 | 3 | 3 de 3 ✔ |
| HU16 · Registrar usuarios con aprobación del administrador | 2 | 5 | 5 de 5 ✔ |
| HU17 · Mantener el catálogo de productos | 2 | 5 | 5 de 5 ✔ |
| HU18 · Mantener los lotes y su stock por almacén | 2 | 5 | 5 de 5 ✔ |
| HU19 · Mantener los catálogos de clasificación | 2 | 3 | 3 de 3 ✔ |
| HU20 · Definir el acceso a reportes y acciones por perfil | 2 | 4 | 4 de 4 ✔ |
| HU04 · Consultar la rotación de cada producto durante un periodo determinado | 3 | 3 | 3 de 3 ✔ |
| HU05 · Identificar los productos que tienen exceso de stock | 3 | 3 | 3 de 3 ✔ |
| HU06 · Recibir una sugerencia de qué productos reponer y en qué cantidad | 3 | 3 | 3 de 3 ✔ |
| HU08 · Conocer la cantidad de quiebres de stock ocurridos en el periodo | 4 | 3 | 3 de 3 ✔ |
| HU09 · Conocer el porcentaje de exactitud del inventario | 4 | 3 | 3 de 3 ✔ |
| HU10 · Disponer de un tablero que reúna los indicadores principales del inventario | 4 | 3 | 3 de 3 ✔ |
| HU12 · Exportar a Excel o PDF el reporte que estoy visualizando | 4 | 3 | 3 de 3 ✔ |

## 2. Historia → criterio → prueba → resultado

### HU13 · Actualizar la información del sistema mediante un procedimiento sencillo

Sprint 1 · Requisitos: RF01, RF12

| Criterio | Prueba | Clase | Casos correctos |
|---|---|---|---|
| **CA1.** Dado que dispongo de los archivos actualizados, cuando ejecuto el procedimiento de actualización, entonces los tableros muestran la información más reciente. | `HU13_CA1_ArchivoValidoActualizaElInventario` | ImportacionArchivoPruebas | 1 de 1 ✔ |
| 〃 | `HU13_CA1_ReimportarElMismoArchivoNoDuplica` | ImportacionArchivoPruebas | 1 de 1 ✔ |
| 〃 | `HU13_CA1_AlImportarElArchivoLosTablerosMuestranLaInformacionMasReciente` | CargasWebPruebas | 1 de 1 ✔ |
| **CA2.** Dado que un archivo fuente tiene un formato incorrecto, cuando ejecuto la actualización, entonces el sistema informa el error sin alterar la información previamente cargada. | `HU13_CA2_ArchivoQueNoSePuedeProcesar` | FuenteArchivoPruebas | 4 de 4 ✔ |
| 〃 | `HU13_CA2_EstructuraInvalidaIndicaLasColumnasFaltantes` | FuenteArchivoPruebas | 1 de 1 ✔ |
| 〃 | `HU13_CA2_EstructuraInvalidaNoAlteraLosDatosCargados` | ImportacionArchivoPruebas | 1 de 1 ✔ |
| 〃 | `HU13_CA2_UnArchivoConFormatoIncorrectoInformaElErrorSinAlterarLosDatos` | CargasWebPruebas | 1 de 1 ✔ |
| **CA3.** Dado que finaliza la actualización, cuando reviso el tablero, entonces la fecha y hora de última carga se muestran actualizadas. | `HU13_CA3_AlTerminarLaCargaLaFechaDeUltimaCargaSeActualiza` | CargasWebPruebas | 1 de 1 ✔ |

Pruebas adicionales de HU13 (reglas y casos límite):

- `HU13_ElArchivoNoModificaProductosAdministradosDesdeLatgroup` (ImportacionArchivoPruebas): 1 de 1 ✔
- `HU13_FilasConErrorSeRechazanConElMotivoDelSprint1` (ImportacionArchivoPruebas): 1 de 1 ✔
- `HU13_ExcesoDeRechazosAnulaLaCargaSinTocarDatos` (ImportacionArchivoPruebas): 1 de 1 ✔
- `HU13_ElArchivoSeVerificaPorExtensionYContenido` (CargasWebPruebas): 2 de 2 ✔
- `HU13_ElExcesoDeRechazosAnulaLaCargaYSeInformaEnLaPantalla` (CargasWebPruebas): 1 de 1 ✔

### HU01 · Visualizar en un solo tablero el stock actual de todos los productos

Sprint 1 · Requisitos: RF01, RF03

| Criterio | Prueba | Clase | Casos correctos |
|---|---|---|---|
| **CA1.** Dado que ingreso al tablero de inventarios, cuando este termina de cargar, entonces veo el listado de productos con su stock actual, su categoría y su unidad de medida. | `HU01_CA1_ElTableroMuestraLosProductosConStockCategoriaYUnidad` | PanelYStockPruebas | 1 de 1 ✔ |
| **CA2.** Dado que el tablero está abierto, cuando reviso el encabezado, entonces observo la fecha y hora de la última actualización de los datos. | `HU01_CA2_ElEncabezadoMuestraLaFechaYHoraDeLaUltimaActualizacion` | PanelYStockPruebas | 1 de 1 ✔ |
| **CA3.** Dado que un producto no registra movimientos, cuando consulto el tablero, entonces el producto igualmente aparece listado con su stock correspondiente. | `HU01_CA3_UnProductoSinMovimientosApareceConSuStock` | PanelYStockPruebas | 1 de 1 ✔ |

Pruebas adicionales de HU01 (reglas y casos límite):

- `HU01_ElPanelMuestraLosIndicadoresDelInventario` (PanelYStockPruebas): 1 de 1 ✔

### HU11 · Filtrar la información por categoría, proveedor y periodo de tiempo

Sprint 1 · Requisitos: RF04

| Criterio | Prueba | Clase | Casos correctos |
|---|---|---|---|
| **CA1.** Dado que selecciono una categoría, cuando aplico el filtro, entonces todos los indicadores y listados del tablero se recalculan considerando solo esa categoría. | `HU11_CA1_AlFiltrarPorCategoriaSeRecalculanIndicadoresYListados` | PanelYStockPruebas | 1 de 1 ✔ |
| **CA2.** Dado que aplico varios filtros a la vez, cuando los combino, entonces el sistema aplica todas las condiciones de forma simultánea. | `HU11_CA2_LosFiltrosCombinadosSeAplicanALaVez` | PanelYStockPruebas | 1 de 1 ✔ |
| **CA3.** Dado que apliqué filtros, cuando selecciono la opción de limpiar, entonces el tablero regresa a mostrar la información completa. | `HU11_CA3_LimpiarFiltrosVuelveALaInformacionCompleta` | PanelYStockPruebas | 1 de 1 ✔ |

Pruebas adicionales de HU11 (reglas y casos límite):

- `HU11_ElPeriodoSeFiltraPorLaFechaDeCorte` (PanelYStockPruebas): 1 de 1 ✔

### HU21 · Migrar y sincronizar los datos desde la base latgroup

Sprint 1 · Requisitos: RF17

| Criterio | Prueba | Clase | Casos correctos |
|---|---|---|---|
| **CA1.** Dado que ejecuto la migración completa, cuando termina, entonces el total de productos, de lotes y de unidades en stock por almacén coincide con `latgroup`, descontando las filas rechazadas, que quedan listadas con su motivo. | `HU21_CA1_MigracionCompletaCargaTodoYGeneraElCorte` | CargaServicioPruebas | 1 de 1 ✔ |
| 〃 | `HU21_CA1_FilasRechazadasQuedanListadasConSuMotivo` | CargaServicioPruebas | 1 de 1 ✔ |
| **CA2.** Dado que ejecuto la migración en modo simulado, cuando termina, entonces veo el resumen de lo que se cargaría sin que se modifique ningún dato. | `HU21_CA2_SimulacionMuestraElResumenSinModificarDatos` | CargaServicioPruebas | 1 de 1 ✔ |
| **CA3.** Dado que ejecuto una sincronización, cuando un producto ya existe, entonces se actualiza sin duplicarse; y si el producto fue modificado en el sistema, se informa la diferencia en lugar de sobrescribirla. | `HU21_CA3_SincronizacionActualizaSinDuplicar` | CargaServicioPruebas | 1 de 1 ✔ |
| 〃 | `HU21_CA3_ProductoModificadoEnElSbiNoSeSobrescribeYSeInformaLaDiferencia` | CargaServicioPruebas | 1 de 1 ✔ |
| **CA4.** Dado que la fuente devuelve menos del 80 % de los productos de la carga anterior, o que se rechaza más del 20 % de las filas, cuando se evalúa la carga, entonces esta se anula y los datos anteriores quedan intactos. | `HU21_CA4_RechazoMayorAlVeintePorCientoAnulaLaCargaYConservaLosDatos` | CargaServicioPruebas | 1 de 1 ✔ |
| 〃 | `HU21_CA4_ExtraccionMenorAlOchentaPorCientoAnulaLaCarga` | CargaServicioPruebas | 1 de 1 ✔ |
| **CA5.** Dado que la migración se ejecuta, cuando consulta la base `latgroup`, entonces solo realiza operaciones de lectura y no traslada datos de clientes, usuarios ni precios de venta. | `HU21_CA5_ConsultaSoloLee` | ConsultasExtraccionPruebas | 9 de 9 ✔ |
| 〃 | `HU21_CA5_ConsultaNoContieneColumnasExcluidas` | ConsultasExtraccionPruebas | 9 de 9 ✔ |
| 〃 | `HU21_CA5_SinGrantsNoSeConsideraSoloLectura` | VerificadorPrivilegiosPruebas | 1 de 1 ✔ |
| 〃 | `HU21_CA5_EntidadSeDeduceDelNombreDelArchivo` | ConsultasExtraccionPruebas | 1 de 1 ✔ |
| 〃 | `HU21_CA5_CuentaConPrivilegiosDeEscrituraOrolSeRechaza` | VerificadorPrivilegiosPruebas | 7 de 7 ✔ |
| 〃 | `HU21_CA5_SelectPorColumnasEsSoloLectura` | VerificadorPrivilegiosPruebas | 1 de 1 ✔ |
| 〃 | `HU21_CA5_CuentaConInsertSeRechaza` | VerificadorPrivilegiosPruebas | 1 de 1 ✔ |
| 〃 | `HU21_CA5_CuentaConSelectYShowViewEsSoloLectura` | VerificadorPrivilegiosPruebas | 1 de 1 ✔ |
| 〃 | `HU21_CA5_ExistenLasConsultasDeCadaEntidad` | ConsultasExtraccionPruebas | 1 de 1 ✔ |

Pruebas adicionales de HU21 (reglas y casos límite):

- `HU21_MovimientosHistoricosSeSincronizanSinDuplicarse` (CargaServicioPruebas): 1 de 1 ✔
- `HU21_CambioDeStockSeRegistraComoMovimientoDeSincronizacion` (CargaServicioPruebas): 1 de 1 ✔
- `HU21_VencimientoDeRellenoSeRegistraSinVencimientoConAdvertencia` (CargaServicioPruebas): 1 de 1 ✔
- `HU21_LoteQueDesapareceDeLaFuenteQuedaEnCeroConSuMovimiento` (CargaServicioPruebas): 1 de 1 ✔
- `HU21_RegistrosConOrigenSbiNoSeTocan` (CargaServicioPruebas): 1 de 1 ✔
- `HU21_DuplicadosSeRechazanConSuMotivo` (CargaServicioPruebas): 1 de 1 ✔
- `HU21_RucInvalidoDeLatgroupSeMigraSinRucConAdvertencia` (CargaServicioPruebas): 1 de 1 ✔

### HU02 · Identificar los productos cuyo stock está por debajo del mínimo establecido

Sprint 2 · Requisitos: RF05

| Criterio | Prueba | Clase | Casos correctos |
|---|---|---|---|
| **CA1.** Dado que un producto tiene un stock menor a su mínimo definido, cuando abro el tablero, entonces el producto aparece resaltado en la sección de alertas. | `HU02_CA1_UnProductoBajoElMinimoApareceResaltadoEnLasAlertasDelPanel` | ReportesOperativosPruebas | 1 de 1 ✔ |
| **CA2.** Dado que reviso la lista de alertas, cuando la observo, entonces los productos están ordenados desde el más crítico hasta el menos crítico. | `HU02_CA2_OrdenaDelMasCriticoAlMenosCritico` | CriticidadPruebas | 1 de 1 ✔ |
| 〃 | `HU02_CA2_LasAlertasVanDelMasCriticoAlMenosCriticoEnElPanelYEnR02` | ReportesOperativosPruebas | 1 de 1 ✔ |
| **CA3.** Dado que ningún producto está por debajo del mínimo, cuando abro el tablero, entonces se muestra un mensaje indicando que no hay alertas activas. | `HU02_CA3_SinProductosBajoElMinimoSeIndicaQueNoHayAlertasActivas` | ReportesOperativosPruebas | 1 de 1 ✔ |

Pruebas adicionales de HU02 (reglas y casos límite):

- `HU02_LasTarjetasDelPanelEnlazanSoloALosReportesQueElPerfilPuedeAbrir` (ReportesOperativosPruebas): 1 de 1 ✔
- `HU02_R02CalculaFaltanteYReposicionYRespetaLosFiltros` (ReportesOperativosPruebas): 1 de 1 ✔

### HU03 · Conocer los productos vencidos y los próximos a vencer

Sprint 2 · Requisitos: RF06

| Criterio | Prueba | Clase | Casos correctos |
|---|---|---|---|
| **CA1.** Dado que un lote vence dentro del horizonte configurado, cuando consulto el tablero, entonces el producto aparece en la lista de próximos a vencer con su fecha y los días restantes. | `HU03_CA1_UnLoteQueVenceDentroDelHorizonteApareceConSuFechaYDiasRestantes` | ReportesOperativosPruebas | 1 de 1 ✔ |
| **CA2.** Dado que un lote ya venció, cuando consulto el tablero, entonces el producto se muestra en una categoría distinta y claramente diferenciada. | `HU03_CA2_UnLoteVencidoSeMuestraEnUnGrupoDistintoYDiferenciado` | ReportesOperativosPruebas | 1 de 1 ✔ |
| **CA3.** Dado que deseo anticipar la revisión, cuando modifico el horizonte de días, entonces la lista se recalcula según el nuevo valor. | `HU03_CA3_AlCambiarElHorizonteLaListaSeRecalculaSinCambiarElParametroGlobal` | ReportesOperativosPruebas | 1 de 1 ✔ |

Pruebas adicionales de HU03 (reglas y casos límite):

- `HU03_LosLotesSinFechaSeInformanComoObservacionYElFiltroDeEstadoSeRespeta` (ReportesOperativosPruebas): 1 de 1 ✔

### HU07 · Consultar rápidamente la disponibilidad de un producto por su nombre o código

Sprint 2 · Requisitos: RF09

| Criterio | Prueba | Clase | Casos correctos |
|---|---|---|---|
| **CA1.** Dado que escribo el nombre o el código de un producto, cuando ejecuto la búsqueda, entonces el sistema muestra su stock disponible. | `HU07_CA1_AlBuscarPorCodigoSeMuestraElStockDisponible` | ReportesOperativosPruebas | 1 de 1 ✔ |
| 〃 | `HU07_CA1_EnElNavegadorElBuscadorDeLaBarraSuperiorEncuentraElProductoAunqueSeEscribaSinTildes` | SeleniumPruebas | 1 de 1 ✔ |
| **CA2.** Dado que escribo un texto parcial, cuando ejecuto la búsqueda, entonces el sistema muestra todas las coincidencias encontradas. | `HU07_CA2_UnTextoParcialMuestraTodasLasCoincidenciasSinImportarMayusculasNiTildes` | ReportesOperativosPruebas | 1 de 1 ✔ |
| **CA3.** Dado que el producto buscado no existe, cuando ejecuto la búsqueda, entonces el sistema muestra un mensaje indicando que no se encontraron resultados. | `HU07_CA3_SiElProductoNoExisteSeIndicaQueNoSeEncontraronResultados` | ReportesOperativosPruebas | 1 de 1 ✔ |

Pruebas adicionales de HU07 (reglas y casos límite):

- `HU07_ElBuscadorDeLaBarraSuperiorLlevaALaDisponibilidad` (ReportesOperativosPruebas): 1 de 1 ✔

### HU14 · Registrar el resultado del conteo físico de los productos

Sprint 2 · Requisitos: RF10

| Criterio | Prueba | Clase | Casos correctos |
|---|---|---|---|
| **CA1.** Dado que realizo un conteo físico, cuando registro las cantidades contadas, entonces el sistema las almacena asociadas a la fecha del conteo. | `HU14_CA1_LasCantidadesContadasSeGuardanConLaFechaDelConteoYElRegistroEsCiego` | ConteosPruebas | 1 de 1 ✔ |
| 〃 | `HU14_CA1_ElGuardadoParcialConservaElAvanceYNoSePuedeCerrarConLotesSinContar` | ConteosPruebas | 1 de 1 ✔ |
| **CA2.** Dado que registré un conteo, cuando consulto el resultado, entonces veo la diferencia entre el stock registrado y el contado para cada producto. | `HU14_CA2_AlCerrarSeVeLaDiferenciaDeCadaLoteYLaExactitudSinCambiarElStock` | ConteosPruebas | 1 de 1 ✔ |
| **CA3.** Dado que registro un conteo de un periodo anterior, cuando lo guardo, entonces el sistema conserva los conteos previos sin sobrescribirlos. | `HU14_CA3_UnConteoCerradoNoSePuedeModificar` | RestriccionesPruebas | 1 de 1 ✔ |
| 〃 | `HU14_CA3_UnConteoDeUnaFechaAnteriorNoSobrescribeLosPreviosYUnoCerradoNoSeModifica` | ConteosPruebas | 1 de 1 ✔ |

Pruebas adicionales de HU14 (reglas y casos límite):

- `HU14_UnConteoAbiertoSePuedeDescartarYNoSeAbreUnoEnUnAlmacenSinStock` (ConteosPruebas): 1 de 1 ✔
- `HU14_UnaCantidadNegativaSeRechazaJuntoAlLote` (ConteosPruebas): 1 de 1 ✔

### HU15 · Asignar perfiles de acceso a los usuarios del sistema

Sprint 2 · Requisitos: RNF08

| Criterio | Prueba | Clase | Casos correctos |
|---|---|---|---|
| **CA1.** Dado que asigno a un usuario el perfil de consulta, cuando este ingresa, entonces puede visualizar los tableros pero no modificar el modelo de datos. | `HU15_CA1_ElPerfilConsultaVeLosTablerosPeroNoModifica` | AdministracionPruebas | 1 de 1 ✔ |
| **CA2.** Dado que un usuario no tiene acceso asignado, cuando intenta ingresar, entonces el sistema le deniega el acceso. | `HU15_CA2_UsuarioSinPerfilNoPuedeVerElPanel` | SeguridadPruebas | 1 de 1 ✔ |
| **CA3.** Dado que reviso la configuración, cuando la consulto, entonces puedo ver la lista de usuarios con acceso y el perfil asignado a cada uno. | `HU15_CA3_LaConfiguracionMuestraLosUsuariosConAccesoYSuPerfil` | AdministracionPruebas | 1 de 1 ✔ |

### HU16 · Registrar usuarios con aprobación del administrador

Sprint 2 · Requisitos: RF14

| Criterio | Prueba | Clase | Casos correctos |
|---|---|---|---|
| **CA1.** Dado que un colaborador completa el formulario de registro con datos válidos, cuando envía la solicitud, entonces su cuenta queda en estado «Pendiente» y se le informa que el administrador la revisará. | `HU16_CA1_LaSolicitudQuedaPendienteYSeLeInforma` | AdministracionPruebas | 1 de 1 ✔ |
| 〃 | `HU16_CA1_EnElNavegadorLaSolicitudDeAccesoQuedaPendienteYNoPuedeIngresar` | SeleniumPruebas | 1 de 1 ✔ |
| **CA2.** Dado que una cuenta está pendiente, rechazada o inactiva, cuando su titular intenta iniciar sesión con la contraseña correcta, entonces el sistema no le permite ingresar y le indica que su cuenta no está habilitada. | `HU16_CA2_UnaCuentaRechazadaNoPuedeIngresar` | AdministracionPruebas | 1 de 1 ✔ |
| 〃 | `HU16_CA2_CuentaPendienteOInactivaNoIngresaYSeLeIndica` | SeguridadPruebas | 2 de 2 ✔ |
| **CA3.** Dado que el administrador revisa las solicitudes pendientes, cuando aprueba una y le asigna un perfil, entonces la cuenta pasa a «Activa» y el colaborador ingresa con los permisos de ese perfil. | `HU16_CA3_AlAprobarConUnPerfilElColaboradorIngresaConSusPermisos` | AdministracionPruebas | 1 de 1 ✔ |
| **CA4.** Dado que el administrador registra directamente a un usuario, cuando lo guarda, entonces la cuenta queda activa y el usuario debe cambiar su contraseña temporal en el primer ingreso. | `HU16_CA4_ElAltaDirectaQuedaActivaYExigeCambiarLaClaveTemporal` | AdministracionPruebas | 1 de 1 ✔ |
| 〃 | `HU16_CA4_LaClaveTemporalDebeCambiarseAntesDeContinuar` | SeguridadPruebas | 1 de 1 ✔ |
| **CA5.** Dado que se intenta registrar un nombre de usuario o un correo ya existente, cuando se envía el formulario, entonces el sistema lo rechaza con un mensaje claro. | `HU16_CA5_UnUsuarioOCorreoRepetidoSeRechazaConUnMensajeClaro` | AdministracionPruebas | 1 de 1 ✔ |

### HU17 · Mantener el catálogo de productos

Sprint 2 · Requisitos: RF15, RNF10

| Criterio | Prueba | Clase | Casos correctos |
|---|---|---|---|
| **CA1.** Dado que registro un producto con código único y los datos obligatorios completos, cuando lo guardo, entonces aparece en el listado y en los reportes de stock. | `HU17_CA1_UnProductoNuevoApareceEnElListadoYEnElReporteDeStock` | MantenimientoPruebas | 1 de 1 ✔ |
| **CA2.** Dado que ingreso un código repetido o un stock mínimo mayor que el máximo, cuando intento guardar, entonces el sistema muestra el error junto al campo y no guarda. | `HU17_CA2_ElMinimoMayorQueElMaximoSeRechaza` | RestriccionesPruebas | 1 de 1 ✔ |
| 〃 | `HU17_CA2_ElCodigoDeProductoRepetidoSeRechaza` | RestriccionesPruebas | 1 de 1 ✔ |
| 〃 | `HU17_CA2_UnValorNoNumericoSeRechazaJuntoAlCampo` | MantenimientoPruebas | 1 de 1 ✔ |
| 〃 | `HU17_CA2_UnMinimoMayorQueElMaximoMuestraElErrorJuntoAlCampoYNoGuarda` | MantenimientoPruebas | 1 de 1 ✔ |
| 〃 | `HU17_CA2_UnCodigoRepetidoMuestraElErrorJuntoAlCampoYNoGuarda` | MantenimientoPruebas | 1 de 1 ✔ |
| 〃 | `HU17_CA2_EnElNavegadorUnCodigoRepetidoMuestraElErrorJuntoAlCampoYNoGuarda` | SeleniumPruebas | 1 de 1 ✔ |
| **CA3.** Dado que elimino un producto que tiene lotes o movimientos, cuando confirmo la eliminación, entonces el sistema lo desactiva en lugar de borrarlo y me explica el motivo. | `HU17_CA3_UnProductoConLotesSeDesactivaEnLugarDeBorrarseYSeExplicaElMotivo` | MantenimientoPruebas | 1 de 1 ✔ |
| 〃 | `HU17_CA3_UnProductoSinDependenciasSeEliminaFisicamente` | MantenimientoPruebas | 1 de 1 ✔ |
| **CA4.** Dado que modifico un producto, cuando guardo los cambios, entonces queda registrado quién lo modificó, cuándo y qué valores cambiaron. | `HU17_CA4_LaModificacionRegistraQuienCuandoYQueValoresCambiaron` | MantenimientoPruebas | 1 de 1 ✔ |
| 〃 | `HU17_CA4_UnaModificacionQuedaRegistradaConValoresAnterioresYNuevos` | AuditoriaPruebas | 1 de 1 ✔ |
| **CA5.** Dado que mi perfil no tiene permiso para modificar productos, cuando intento acceder a la edición, incluso escribiendo la dirección en el navegador, entonces el sistema me deniega el acceso. | `HU17_CA5_UnPerfilSinPermisoRecibe403AunqueEscribaLaDireccion` | MantenimientoPruebas | 12 de 12 ✔ |
| 〃 | `HU17_CA5_UnPerfilDeConsultaNoPuedeEnviarCambiosAunqueTengaElFormulario` | MantenimientoPruebas | 1 de 1 ✔ |

Pruebas adicionales de HU17 (reglas y casos límite):

- `HU17_ConcurrenciaOptimista_SiOtroUsuarioModificoElProductoSeInformaYNoSeSobrescribe` (MantenimientoPruebas): 1 de 1 ✔
- `HU17_EditarUnProductoDeLatgroupLoMarcaComoModificadoSalvoQueSoloCambienMinimoYMaximo` (MantenimientoPruebas): 1 de 1 ✔

### HU18 · Mantener los lotes y su stock por almacén

Sprint 2 · Requisitos: RF15, RNF10

| Criterio | Prueba | Clase | Casos correctos |
|---|---|---|---|
| **CA1.** Dado que registro un lote con número único para el producto, fechas válidas y stock inicial por almacén, cuando lo guardo, entonces el stock del producto se recalcula. | `HU18_CA1_UnLoteConStockInicialPorAlmacenRecalculaElStockDelProducto` | MantenimientoPruebas | 1 de 1 ✔ |
| **CA2.** Dado que ingreso una fecha de vencimiento anterior a la de fabricación o un stock negativo, cuando intento guardar, entonces el sistema no lo permite. | `HU18_CA2_ElVencimientoAnteriorALaFabricacionSeRechaza` | RestriccionesPruebas | 1 de 1 ✔ |
| 〃 | `HU18_CA2_ElNumeroDeLoteEsUnicoParaElProducto` | MantenimientoPruebas | 1 de 1 ✔ |
| 〃 | `HU18_CA2_FechasInvalidasOStockNegativoNoSeGuardan` | MantenimientoPruebas | 2 de 2 ✔ |
| **CA3.** Dado que ajusto el stock de un lote registrado en el sistema, cuando confirmo el ajuste, entonces se exige un motivo y el ajuste queda registrado como movimiento. | `HU18_CA3_ElAjusteExigeMotivoYQuedaRegistradoComoMovimiento` | MantenimientoPruebas | 1 de 1 ✔ |
| 〃 | `HU18_CA3_UnAjusteEnOtroAlmacenCreaElStockConAjustePositivo` | MantenimientoPruebas | 1 de 1 ✔ |
| **CA4.** Dado que un lote proviene de `latgroup`, cuando intento modificar su stock, entonces el sistema me indica que ese dato se actualiza desde la fuente y que las diferencias se registran mediante el conteo físico. | `HU18_CA4_UnLoteDeLatgroupNoSeAjustaYSeIndicaQueSeActualizaDesdeLaFuente` | MantenimientoPruebas | 1 de 1 ✔ |
| **CA5.** Dado que anulo un lote, cuando confirmo la anulación con su motivo, entonces su stock deja de sumarse en los reportes y el lote se conserva en el historial. | `HU18_CA5_UnLoteAnuladoDejaDeSumarseYSeConservaEnElHistorial` | MantenimientoPruebas | 1 de 1 ✔ |

Pruebas adicionales de HU18 (reglas y casos límite):

- `HU18_EliminarUnLoteConMovimientosLoAnulaYUnoSinDependenciasSeBorra` (MantenimientoPruebas): 1 de 1 ✔
- `HU18_ConcurrenciaOptimista_UnAjusteConElStockDesactualizadoSeRechaza` (MantenimientoPruebas): 1 de 1 ✔
- `HU18_EditarUnLoteDeLatgroupLoMarcaComoModificado` (MantenimientoPruebas): 1 de 1 ✔

### HU19 · Mantener los catálogos de clasificación

Sprint 2 · Requisitos: RF15, RNF10

| Criterio | Prueba | Clase | Casos correctos |
|---|---|---|---|
| **CA1.** Dado que registro un elemento de catálogo con nombre único, cuando lo guardo, entonces queda disponible en los formularios y en los filtros. | `HU19_CA1_UnaCategoriaNuevaSeOfreceEnLosFormulariosYEnLosFiltros` | MantenimientoPruebas | 1 de 1 ✔ |
| 〃 | `HU19_CA1_ElNombreDebeSerUnicoEnElCatalogo` | MantenimientoPruebas | 1 de 1 ✔ |
| **CA2.** Dado que registro un proveedor, cuando ingreso un RUC que no tiene 11 dígitos o cuyo dígito verificador no es válido, entonces el sistema lo rechaza. | `HU19_CA2_UnRucIncompletoOConPrefijoODigitoInvalidoSeRechaza` | MantenimientoPruebas | 3 de 3 ✔ |
| 〃 | `HU19_CA2_UnRucConDigitoVerificadorErradoSeRechazaYElCorrectoSeAcepta` | MantenimientoPruebas | 1 de 1 ✔ |
| **CA3.** Dado que elimino un elemento de catálogo en uso, cuando confirmo, entonces se desactiva, deja de ofrecerse en los formularios nuevos y se conserva en los registros existentes. | `HU19_CA3_UnElementoEnUsoSeDesactivaDejaDeOfrecerseYSeConservaEnLosRegistros` | MantenimientoPruebas | 1 de 1 ✔ |

Pruebas adicionales de HU19 (reglas y casos límite):

- `HU19_UnElementoSinUsoSeEliminaYUnoInactivoSePuedeReactivar` (MantenimientoPruebas): 1 de 1 ✔
- `HU19_UnAlmacenDeLatgroupMuestraElAvisoDeOrigenYConservaQueNoCuentaComoDisponible` (MantenimientoPruebas): 1 de 1 ✔

### HU20 · Definir el acceso a reportes y acciones por perfil

Sprint 2 · Requisitos: RF16

| Criterio | Prueba | Clase | Casos correctos |
|---|---|---|---|
| **CA1.** Dado que ingreso al centro de reportes, cuando la página carga, entonces veo solo los reportes permitidos para mi perfil, agrupados por tipo. | `HU20_CA1_ElCentroDeReportesMuestraSoloLosPermitidosAgrupadosPorTipo` | PanelYStockPruebas | 1 de 1 ✔ |
| **CA2.** Dado que el administrador quita a un perfil el acceso a un reporte, cuando un usuario de ese perfil intenta abrirlo, incluso escribiendo la dirección, entonces el sistema le deniega el acceso. | `HU20_CA2_y_CA3_QuitarUnReporteDeniegaElAccesoDesdeLaSiguienteSolicitudYSeAudita` | AdministracionPruebas | 1 de 1 ✔ |
| 〃 | `HU20_CA2_EnElNavegadorUnPerfilSinPermisoQueEscribeLaDireccionVeAccesoDenegado` | SeleniumPruebas | 1 de 1 ✔ |
| **CA3.** Dado que el administrador modifica la matriz de permisos, cuando guarda los cambios, entonces se aplican desde la siguiente solicitud del usuario y quedan registrados en la auditoría. | `HU20_CA2_y_CA3_QuitarUnReporteDeniegaElAccesoDesdeLaSiguienteSolicitudYSeAudita` | AdministracionPruebas | 1 de 1 ✔ |
| 〃 | `HU20_CA3_OtorgarUnReporteSeAplicaEnLaSiguienteSolicitudSinVolverAIniciarSesionYSeAudita` | AdministracionPruebas | 1 de 1 ✔ |
| **CA4.** Dado que un perfil no tiene el permiso «Ver costos», cuando sus usuarios consultan reportes o indicadores, entonces no ven costos ni valores en soles. | `HU20_CA4_SinElPermisoVerCostosNoSeMuestranValoresEnSoles` | PanelYStockPruebas | 1 de 1 ✔ |

Pruebas adicionales de HU20 (reglas y casos límite):

- `HU20_ConLosCuatroSprintsTerminadosLaMatrizYaNoMarcaReportesPendientes` (AdministracionPruebas): 1 de 1 ✔
- `HU20_ElAdministradorConservaSiempreLaGestionDeUsuariosYPerfiles` (AdministracionPruebas): 1 de 1 ✔

### HU04 · Consultar la rotación de cada producto durante un periodo determinado

Sprint 3 · Requisitos: RF07

| Criterio | Prueba | Clase | Casos correctos |
|---|---|---|---|
| **CA1.** Dado que existen ventas registradas en el periodo elegido, cuando consulto la rotación, entonces veo para cada producto el consumo del periodo, el consumo promedio diario y los días de inventario. | `HU04_CA1_ConVentasEnElPeriodoSeVeElConsumoElConsumoDiarioYLosDiasDeInventario` | AnalisisInventarioPruebas | 1 de 1 ✔ |
| **CA2.** Dado que consulto la rotación, cuando reviso la clasificación, entonces cada producto aparece como de alta, media o baja rotación según sus días de inventario, o «sin movimiento» si no tuvo ventas en el periodo. | `HU04_CA2_CadaProductoSeClasificaEnAltaMediaBajaOSinMovimiento` | AnalisisInventarioPruebas | 1 de 1 ✔ |
| **CA3.** Dado que cambio el periodo de análisis, cuando aplico el filtro, entonces el consumo y la clasificación se recalculan solo con las ventas y devoluciones de ese periodo; los traslados entre almacenes, las compras y los ajustes no cuentan como consumo. | `HU04_CA3_AlCambiarElPeriodoSeRecalculaYLosTrasladosComprasYAjustesNoSonConsumo` | AnalisisInventarioPruebas | 1 de 1 ✔ |

Pruebas adicionales de HU04 (reglas y casos límite):

- `HU04_UnPeriodoInvalidoSeCorrigeYSeAvisa` (AnalisisInventarioPruebas): 1 de 1 ✔

### HU05 · Identificar los productos que tienen exceso de stock

Sprint 3 · Requisitos: RF08

| Criterio | Prueba | Clase | Casos correctos |
|---|---|---|---|
| **CA1.** Dado que un producto tiene stock disponible por encima de su máximo definido, cuando consulto el sobreinventario, entonces el producto aparece con las unidades en exceso. | `HU05_CA1_UnProductoSobreSuMaximoApareceConLasUnidadesEnExceso` | AnalisisInventarioPruebas | 1 de 1 ✔ |
| **CA2.** Dado que un producto no tiene máximo definido, cuando su stock cubre más días de los configurados (180 por defecto) según su consumo promedio, o no tuvo ventas en el periodo, entonces aparece en el sobreinventario con el motivo correspondiente. | `HU05_CA2_SinMaximoSeDetectaPorCoberturaExcesivaOPorFaltaDeVentas` | AnalisisInventarioPruebas | 1 de 1 ✔ |
| **CA3.** Dado que tengo permiso para ver costos, cuando consulto el sobreinventario, entonces veo el valor inmovilizado del exceso; sin ese permiso no veo valores en soles. | `HU05_CA3_ConPermisoDeCostosSeVeElValorInmovilizadoYSinElPermisoNo` | AnalisisInventarioPruebas | 1 de 1 ✔ |

### HU06 · Recibir una sugerencia de qué productos reponer y en qué cantidad

Sprint 3 · Requisitos: RF13

| Criterio | Prueba | Clase | Casos correctos |
|---|---|---|---|
| **CA1.** Dado que un producto tiene consumo en el periodo, cuando consulto la sugerencia, entonces la cantidad sugerida cubre el stock mínimo más el consumo promedio diario por los días configurados (30 por defecto), descontando el stock disponible y redondeada al entero superior. | `HU06_CA1_LaCantidadCubreElMinimoMasElConsumoDeLosDiasConfiguradosDescontandoElStock` | AnalisisInventarioPruebas | 1 de 1 ✔ |
| **CA2.** Dado que un producto tiene máximo definido, cuando se calcula la sugerencia, entonces la cantidad sugerida no hace que el stock supere el máximo; y un producto cuyo stock ya cubre la necesidad no aparece en la lista. | `HU06_CA2_LaSugerenciaNoSuperaElMaximoYUnProductoCubiertoNoAparece` | AnalisisInventarioPruebas | 1 de 1 ✔ |
| **CA3.** Dado que reviso la sugerencia, cuando la observo, entonces los productos están ordenados por urgencia (primero sin stock disponible, luego por menos días de inventario) y veo el costo estimado de la compra solo si tengo permiso para ver costos. | `HU06_CA3_LosProductosVanPorUrgenciaYElCostoSoloSeVeConPermiso` | AnalisisInventarioPruebas | 1 de 1 ✔ |

### HU08 · Conocer la cantidad de quiebres de stock ocurridos en el periodo

Sprint 4 · Requisitos: RF02

| Criterio | Prueba | Clase | Casos correctos |
|---|---|---|---|
| **CA1.** Dado que un producto se quedó sin stock disponible en algún día del periodo, cuando consulto los quiebres, entonces el quiebre se cuenta y el producto aparece con su número de quiebres, sus días sin stock y la fecha del último quiebre. | `HU08_CA1_UnProductoQueSeQuedoSinStockEnElPeriodoSeCuentaYApareceConLaFechaDelQuiebre` | TableroGestionPruebas | 1 de 1 ✔ |
| **CA2.** Dado que cambio el periodo de análisis, cuando aplico el filtro, entonces la cantidad de quiebres se recalcula solo con ese periodo y se muestra por mes. | `HU08_CA2_AlCambiarElPeriodoSeRecalculanLosQuiebresYSeVenPorMes` | TableroGestionPruebas | 1 de 1 ✔ |
| **CA3.** Dado que ningún producto se quedó sin stock en el periodo, cuando consulto los quiebres, entonces el indicador muestra 0 y un mensaje que lo explica. | `HU08_CA3_SinQuiebresElIndicadorEsCeroYSeExplica` | TableroGestionPruebas | 1 de 1 ✔ |

### HU09 · Conocer el porcentaje de exactitud del inventario

Sprint 4 · Requisitos: RF02, RF10

| Criterio | Prueba | Clase | Casos correctos |
|---|---|---|---|
| **CA1.** Dado que existe un conteo físico registrado, cuando consulto el indicador, entonces veo el porcentaje de exactitud calculado con la fórmula definida en el proyecto. | `HU09_CA1_ConUnConteoCerradoSeVeLaExactitudCalculadaConLaFormulaDelProyecto` | TableroGestionPruebas | 1 de 1 ✔ |
| **CA2.** Dado que reviso el resultado, cuando observo el detalle, entonces puedo ver los productos que presentan mayor diferencia entre el stock registrado y el contado. | `HU09_CA2_SeVenLosProductosConMayorDiferenciaEntreElStockRegistradoYElContado` | TableroGestionPruebas | 1 de 1 ✔ |
| **CA3.** Dado que aún no se ha registrado ningún conteo, cuando consulto el indicador, entonces el sistema informa que no hay datos suficientes para calcularlo. | `HU09_CA3_SinConteosCerradosSeInformaQueNoHayDatosSuficientes` | TableroGestionPruebas | 1 de 1 ✔ |

### HU10 · Disponer de un tablero que reúna los indicadores principales del inventario

Sprint 4 · Requisitos: RF02, RF03

| Criterio | Prueba | Clase | Casos correctos |
|---|---|---|---|
| **CA1.** Dado que ingreso al tablero, cuando se carga la pantalla, entonces veo arriba, en una sola pantalla, los quiebres de stock, la disponibilidad, la exactitud del inventario, el sobreinventario, la rotación, las alertas de stock, los lotes vencidos o por vencer y el tiempo promedio de los reportes, seguidos de sus gráficos. | `HU10_CA1_UnaSolaPantallaMuestraLosIndicadoresDeGestionArribaYSusGraficos` | TableroGestionPruebas | 1 de 1 ✔ |
| **CA2.** Dado que aplico filtros de periodo, categoría, proveedor o almacén, cuando actualizo el tablero, entonces todos los indicadores y gráficos se recalculan con esos filtros. | `HU10_CA2_LosFiltrosDeCategoriaYAlmacenRecalculanTodoElTablero` | TableroGestionPruebas | 1 de 1 ✔ |
| **CA3.** Dado que un indicador me llama la atención, cuando hago clic en él, entonces se abre el reporte de detalle correspondiente con los mismos filtros. | `HU10_CA3_CadaIndicadorLlevaASuReporteDeDetalle` | TableroGestionPruebas | 1 de 1 ✔ |

Pruebas adicionales de HU10 (reglas y casos límite):

- `HU10_ElTableroSoloLoVenLosPerfilesConPermisoYElServidorRechazaALosDemas` (TableroGestionPruebas): 1 de 1 ✔

### HU12 · Exportar a Excel o PDF el reporte que estoy visualizando

Sprint 4 · Requisitos: RF11

| Criterio | Prueba | Clase | Casos correctos |
|---|---|---|---|
| **CA1.** Dado que estoy viendo un reporte con filtros, cuando elijo «Exportar a Excel», entonces descargo un archivo .xlsx con los mismos filtros, columnas e indicadores de la pantalla y con todas las filas, no solo las de la página visible. | `HU12_CA1_LosReportesDeAnalisisYElTableroTambienSeExportan` | TableroGestionPruebas | 1 de 1 ✔ |
| 〃 | `HU12_CA1_ElExcelTieneLosMismosFiltrosColumnasEIndicadoresQueLaPantallaYTodasLasFilas` | TableroGestionPruebas | 1 de 1 ✔ |
| **CA2.** Dado que estoy viendo un reporte, cuando elijo «Imprimir o guardar en PDF», entonces obtengo una versión imprimible sin el menú, los filtros ni los botones, con el título, la fecha de impresión, el usuario y los indicadores. | `HU12_CA2_HayUnaVersionImprimibleSinMenuNiFiltrosConTituloFechaEIndicadores` | TableroGestionPruebas | 1 de 1 ✔ |
| **CA3.** Dado que mi perfil no tiene permiso para ver costos, cuando exporto un reporte, entonces el archivo no contiene valores en soles. | `HU12_CA3_SinPermisoDeCostosElArchivoNoTieneValoresEnSoles` | TableroGestionPruebas | 1 de 1 ✔ |

## 3. Requisitos no funcionales y pruebas transversales

| Requisito | Prueba | Clase | Casos correctos |
|---|---|---|---|
| RNF11 · Indicadores en la parte superior | `RNF11_LosReportesOperativosMuestranIndicadoresAntesDeFiltrosYContenido` | ReportesOperativosPruebas | 12 de 12 ✔ |
| 〃 | `RNF11_LosIndicadoresVanAntesDeLosFiltrosYDelContenido` | PanelYStockPruebas | 3 de 3 ✔ |
| 〃 | `RNF11_ElDetalleDeUnProductoTambienTieneLosIndicadoresArriba` | PanelYStockPruebas | 1 de 1 ✔ |
| 〃 | `RNF11_R05YR07MuestranIndicadoresAntesDeFiltrosYContenido` | ConteosPruebas | 5 de 5 ✔ |
| 〃 | `RNF11_EnElNavegadorLosIndicadoresDelPanelSeDibujanEncimaDelContenido` | SeleniumPruebas | 1 de 1 ✔ |
| 〃 | `RNF11_ElPanelYCadaReporteActivoMuestranLosIndicadoresArribaConCadaPerfilQueTieneAcceso` | CoberturaPermisosPruebas | 1 de 1 ✔ |
| RNF05 · Tiempo de generación de reportes | `RNF05_ElPanelTambienRegistraSuTiempoDeCargaConLaVistaIncluida` | PanelYStockPruebas | 1 de 1 ✔ |
| 〃 | `CadaConsultaDeReporteQuedaRegistradaConSuDuracion` | ReportesOperativosPruebas | 1 de 1 ✔ |
| 〃 | `CadaConsultaDeUnReporteQuedaRegistrada` | PanelYStockPruebas | 1 de 1 ✔ |
| Seguridad: 403 en cada acción protegida (guiada por datos) | `UnPerfilSinPermisoRecibe403EnConteosYAuditoria` | ConteosPruebas | 11 de 11 ✔ |
| 〃 | `UnPerfilSinPermisoDeEjecutarNoPuedeImportarNiSincronizar` | CargasWebPruebas | 1 de 1 ✔ |
| 〃 | `PerfilSinPermisoRecibe403AunqueEscribaLaDireccion` | SeguridadPruebas | 4 de 4 ✔ |
| 〃 | `TodasLasAccionesDeLosControladoresDeDatosExigenUnPermiso` | CoberturaPermisosPruebas | 1 de 1 ✔ |
| 〃 | `CadaAccionProtegidaDevuelve403AUnPerfilSinPermisoAunqueEscribaLaDireccion` | CoberturaPermisosPruebas | 1 de 1 ✔ |
| DD18 · Eliminación física solo sin dependencias | `DD18_UnaSolicitudSinIngresosSeEliminaYUnaCuentaUsadaSeDesactiva` | AdministracionPruebas | 1 de 1 ✔ |

## 4. Pruebas por clase

| Clase | Archivo | Pruebas | Casos | Correctos |
|---|---|---|---|---|
| AdministracionPruebas | `tests/SBI.Pruebas/Web/AdministracionPruebas.cs` | 16 | 16 | 16 |
| AnalisisInventarioPruebas | `tests/SBI.Pruebas/Web/AnalisisInventarioPruebas.cs` | 12 | 12 | 12 |
| AuditoriaPruebas | `tests/SBI.Pruebas/Web/PanelYStockPruebas.cs` | 2 | 2 | 2 |
| CargaPruebas | `tests/SBI.Pruebas/Rendimiento/CargaPruebas.cs` | 1 | 1 | 1 |
| CargaServicioPruebas | `tests/SBI.Pruebas/Cargas/CargaServicioPruebas.cs` | 16 | 16 | 16 |
| CargasWebPruebas | `tests/SBI.Pruebas/Web/CargasWebPruebas.cs` | 10 | 11 | 11 |
| ClasificadorTablasPruebas | `tests/SBI.Pruebas/Latgroup/ClasificadorTablasPruebas.cs` | 3 | 17 | 17 |
| CoberturaPermisosPruebas | `tests/SBI.Pruebas/Web/CoberturaPermisosPruebas.cs` | 3 | 3 | 3 |
| CodigoBdPruebas | `tests/SBI.Pruebas/Dominio/ReglasDominioPruebas.cs` | 3 | 3 | 3 |
| CoherenciaVistasPruebas | `tests/SBI.Pruebas/Infraestructura/BaseDatosPruebas.cs` | 6 | 24 | 24 |
| ConsultasExtraccionPruebas | `` | 4 | 20 | 20 |
| ConteosPruebas | `tests/SBI.Pruebas/Web/ConteosPruebas.cs` | 11 | 25 | 25 |
| CriticidadPruebas | `tests/SBI.Pruebas/Dominio/ReglasDominioPruebas.cs` | 2 | 4 | 4 |
| EstresPruebas | `tests/SBI.Pruebas/Rendimiento/EstresPruebas.cs` | 1 | 1 | 1 |
| ExactitudPruebas | `tests/SBI.Pruebas/Dominio/ReglasDominioPruebas.cs` | 4 | 5 | 5 |
| ExportacionPruebas | `tests/SBI.Pruebas/Dominio/ExportacionPruebas.cs` | 5 | 5 | 5 |
| FuenteArchivoPruebas | `tests/SBI.Pruebas/Cargas/FuenteArchivoPruebas.cs` | 6 | 11 | 11 |
| ImportacionArchivoPruebas | `tests/SBI.Pruebas/Cargas/FuenteArchivoPruebas.cs` | 6 | 6 | 6 |
| InicializadorDatosPruebas | `tests/SBI.Pruebas/Infraestructura/BaseDatosPruebas.cs` | 7 | 7 | 7 |
| MantenimientoPruebas | `tests/SBI.Pruebas/Web/MantenimientoPruebas.cs` | 28 | 42 | 42 |
| MigracionesPruebas | `tests/SBI.Pruebas/Infraestructura/BaseDatosPruebas.cs` | 6 | 6 | 6 |
| OrganizacionPruebas | `tests/SBI.Pruebas/TiposPrueba.cs` | 1 | 1 | 1 |
| PanelYStockPruebas | `tests/SBI.Pruebas/Web/PanelYStockPruebas.cs` | 15 | 17 | 17 |
| PermisosYReportesPruebas | `tests/SBI.Pruebas/Dominio/PermisosYReportesPruebas.cs` | 7 | 36 | 36 |
| PruebasHumo | `tests/SBI.Pruebas/Humo/PruebasHumo.cs` | 1 | 1 | 1 |
| PruebasHumoWeb | `tests/SBI.Pruebas/Humo/PruebasHumo.cs` | 1 | 1 | 1 |
| ReglasQuiebresPruebas | `tests/SBI.Pruebas/Dominio/ReglasQuiebresPruebas.cs` | 8 | 15 | 15 |
| ReglasReposicionPruebas | `tests/SBI.Pruebas/Dominio/ReglasAnalisisPruebas.cs` | 7 | 10 | 10 |
| ReglasRotacionPruebas | `tests/SBI.Pruebas/Dominio/ReglasAnalisisPruebas.cs` | 7 | 24 | 24 |
| ReglasSobreinventarioPruebas | `tests/SBI.Pruebas/Dominio/ReglasAnalisisPruebas.cs` | 6 | 9 | 9 |
| ReglasStockPruebas | `tests/SBI.Pruebas/Dominio/ReglasDominioPruebas.cs` | 5 | 23 | 23 |
| ReglasVencimientoPruebas | `tests/SBI.Pruebas/Dominio/ReglasDominioPruebas.cs` | 4 | 10 | 10 |
| ReportesOperativosPruebas | `tests/SBI.Pruebas/Web/ReportesOperativosPruebas.cs` | 16 | 29 | 29 |
| RestriccionesPruebas | `tests/SBI.Pruebas/Infraestructura/BaseDatosPruebas.cs` | 7 | 7 | 7 |
| RucPruebas | `tests/SBI.Pruebas/Dominio/ReglasDominioPruebas.cs` | 3 | 14 | 14 |
| SeguridadPruebas | `tests/SBI.Pruebas/Web/SeguridadPruebas.cs` | 14 | 22 | 22 |
| SeleniumPruebas | `tests/SBI.Pruebas/Selenium/SeleniumPruebas.cs` | 5 | 5 | 5 |
| TableroGestionPruebas | `tests/SBI.Pruebas/Web/TableroGestionPruebas.cs` | 14 | 14 | 14 |
| VerificadorPrivilegiosPruebas | `tests/SBI.Pruebas/Latgroup/VerificadorPrivilegiosPruebas.cs` | 5 | 11 | 11 |
| **Total** | | **278** | **486** | **486** |

## 5. Requisito → historia → componente

| Requisito | Historias | Componentes principales |
|---|---|---|
| RF01 | HU13, HU01 | HU13: Web `CargasController`; `CargaServicio`, `FuenteArchivo`; `etl.usp_validar_carga`, `etl.usp_distribuir_archivo`, `etl.usp_aplicar_carga`<br>HU01: `InicioController`, `IndicadorServicio`, `IndicadoresViewComponent`; `StockConsultaServicio`; `inv.vw_stock_producto` |
| RF02 | HU08, HU09, HU10 | HU08: `QuiebresServicio` (stock diario reconstruido), regla `ReglasQuiebres`; `ReportesController.Indicadores` (R12)<br>HU09: `ConteoServicio.ResultadoAsync`, regla `Exactitud`; tarjeta R12-3 y tabla de diferencias de R12<br>HU10: `ReportesController.Indicadores` (R12), `Views/Reportes/Indicadores.cshtml`, `ReporteServicio.TiemposAsync` |
| RF03 | HU01, HU10 | HU01: `InicioController`, `IndicadorServicio`, `IndicadoresViewComponent`; `StockConsultaServicio`; `inv.vw_stock_producto`<br>HU10: `ReportesController.Indicadores` (R12), `Views/Reportes/Indicadores.cshtml`, `ReporteServicio.TiemposAsync` |
| RF04 | HU11 | HU11: `FiltroStockModelo`, `ReportesController.Stock`; `StockConsultaServicio` (filtros y `StockEnCorteAsync`); `dw.hecho_inventario` |
| RF05 | HU02 | HU02: `ReportesOperativosServicio.BajoMinimoAsync`, regla `Criticidad`; `ReportesController.BajoMinimo`; bloque `_AlertasStock` del panel |
| RF06 | HU03 | HU03: `ReportesOperativosServicio.VencimientosAsync`, regla `ReglasVencimiento`; `ReportesController.Vencimientos` |
| RF07 | HU04 | HU04: `AnalisisInventarioServicio` (consumo y periodo), regla `ReglasRotacion`; `ReportesController.Rotacion` (R09) |
| RF08 | HU05 | HU05: `AnalisisInventarioServicio.Sobreinventario`, regla `ReglasSobreinventario`; `ReportesController.Sobreinventario` (R10) |
| RF09 | HU07 | HU07: `ReportesOperativosServicio.DisponibilidadAsync`; `ReportesController.Disponibilidad`; buscador de `_Layout` |
| RF10 | HU14, HU09 | HU14: `ConteosController`, `ConteoServicio`, regla `Exactitud`; `ReportesController.Conteos`; `dw.usp_registrar_conteo`, disparadores `inv.tr_conteo_inmutable`<br>HU09: `ConteoServicio.ResultadoAsync`, regla `Exactitud`; tarjeta R12-3 y tabla de diferencias de R12 |
| RF11 | HU12 | HU12: `ExportadorExcel` (ClosedXML), `ExportacionReportes`; barra de `_LayoutReporte` y hoja de impresión de `app.css` |
| RF12 | HU13 | HU13: Web `CargasController`; `CargaServicio`, `FuenteArchivo`; `etl.usp_validar_carga`, `etl.usp_distribuir_archivo`, `etl.usp_aplicar_carga` |
| RF13 | HU06 | HU06: `AnalisisInventarioServicio.Reposicion`, regla `ReglasReposicion`; `ReportesController.Reposicion` (R11) |
| RF14 | HU16 | HU16: `CuentaController.Registrarse`, `ConfirmacionUsuarioActivo`; `Admin/UsuariosController`; `UsuarioServicio` (aprobar, rechazar, eliminar) |
| RF15 | HU17, HU18, HU19 | HU17: `ProductosController`; `ProductoServicio`; `AuditoriaInterceptor`<br>HU18: `LotesController`; `LoteServicio`; `inv.movimiento`<br>HU19: Área `Catalogos` (`CatalogoController` y derivados); `CatalogoServicio`; regla `Ruc` |
| RF16 | HU20 | HU20: `Admin/PerfilesController`, `MatrizPermisosServicio`, `PermisoServicio`; `RequierePermisoAttribute`, `ProveedorPoliticasPermiso`, `ManejadorPermiso` |
| RF17 | HU21 | HU21: Consola `SBI.Migracion` (`migrar`, `conciliar`); `FuenteLatgroup`, `VerificadorPrivilegios`, `ConsultasLatgroup`; `etl.usp_aplicar_carga`, `dw.usp_generar_corte` |
| RNF05 | Todas las consultas | `RegistrarConsultaAttribute` (acción y vista) → `rpt.consulta`; medición en `docs/EVIDENCIAS_PRUEBAS.md` |
| RNF08 | HU15 | HU15: `Perfiles` (dominio), Identity (`Usuario`, `Rol`); `UsuarioServicio`; `ReportesController.Usuarios` (R08) |
| RNF10 | HU16, HU17, HU18, HU19, HU20 | `AuditoriaInterceptor` (valores anteriores y nuevos), `AuditoriaServicio`; R07 `AuditoriaConsultaServicio` |
| RNF11 | Todas las consultas | `_LayoutReporte` (orden `#indicadores` → `#filtros` → `#contenido`), `IndicadoresViewComponent` |

Todos los criterios de aceptación de los sprints 1 a 4 (72) tienen al menos una prueba correcta.
