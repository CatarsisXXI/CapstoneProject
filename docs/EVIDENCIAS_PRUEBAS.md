# Evidencias de las pruebas

Ejecución del 28/11/2026 en `DESKTOP-F1JOSS0` (.NET 10, SQL Server 2025 Express), compilación Release.
**486 de 486 pruebas correctas** en **7 tipos de prueba**; 0 fallidas y 0 omitidas. Cada tipo se ejecutó por separado
y dejó dos evidencias en `docs/evidencias/pruebas/`: un reporte **HTML** (se abre con doble clic en cualquier navegador) y un
archivo **TRX** (se abre en Visual Studio: *Prueba › Explorador de pruebas › Abrir archivo de resultados*).

## Resumen por tipo

| Tipo de prueba | Qué verifica | Casos | Correctos | Duración | Evidencia |
|---|---|---|---|---|---|
| **Unitarias** | Reglas del negocio y componentes aislados, sin base de datos ni servidor web: estado del stock, vencimientos, exactitud, criticidad, RUC, matriz de permisos, rotación, sobreinventario, reposición, quiebres de stock, exportación a Excel, lector de archivos y verificador de privilegios de latgroup. | 219 | 219 | 10 s | `Unitaria.html`, `Unitaria.trx` |
| **Integración** | Componentes junto con SQL Server real (base temporal `PharmaElite_SBI_Test`, que las pruebas crean y eliminan): migraciones, restricciones CHECK y únicas, procedimientos `etl` y `dw`, vistas y el proceso de carga completo. | 67 | 67 | 30 s | `Integracion.html`, `Integracion.trx` |
| **Funcionales y de aceptación** | La aplicación web de punta a punta (servidor de pruebas y HTML real): inicio de sesión, formularios, reportes y mantenimiento. Las que empiezan con `HUxx_CAy_` verifican cada criterio de aceptación. | 168 | 168 | 139 s | `Funcional.html`, `Funcional.trx` |
| **Funcionales en navegador (Selenium)** | Selenium WebDriver controla Microsoft Edge sobre la aplicación servida por Kestrel en un puerto real: escribe en los formularios, pulsa los botones y lee lo que muestra cada página (registro de productos, solicitud de acceso, acceso denegado, buscador e indicadores arriba). | 5 | 5 | 46 s | `Selenium.html`, `Selenium.trx` |
| **No funcionales · seguridad y usabilidad** | Permisos por perfil (403 en cada acción protegida, recorrida por datos), bloqueo de cuenta, antifalsificación, cabeceras CSP y orden de indicadores arriba en cada pantalla (RNF11). | 25 | 25 | 23 s | `Seguridad.html`, `Seguridad.trx` |
| **No funcionales · carga y rendimiento** | 10 usuarios concurrentes hacen 200 solicitudes al panel y a los reportes sobre un inventario del tamaño del real; cada respuesta debe tardar menos de 10 s (RNF05). | 1 | 1 | 26 s | `Carga.html`, `Carga.trx` |
| **No funcionales · estrés** | La concurrencia sube por etapas (10, 25 y 50 usuarios, 850 solicitudes) para ver cómo crecen los tiempos; todas las solicitudes deben responder sin errores en cada etapa (los tiempos se informan). | 1 | 1 | 48 s | `Estres.html`, `Estres.trx` |
| **Total** | | **486** | **486** | | |

Dentro de las funcionales, **91 casos son pruebas de aceptación** (nombre `HUxx_CAy_…`): cubren los 60 criterios
de aceptación de los sprints 1 a 4. Además, cuatro pruebas con Selenium repiten criterios (HU07, HU16, HU17 y HU20) en un navegador
real. La relación criterio → prueba está en `docs/TRAZABILIDAD_PRUEBAS.md`.

## Cómo ejecutarlas (para la demostración)

Desde la carpeta del proyecto, en PowerShell (o en Visual Studio: *Prueba › Explorador de pruebas*, agrupar por *Rasgo*):

| Tipo | Comando |
|---|---|
| Unitarias | `dotnet test --filter "Tipo=Unitaria"` |
| Integración | `dotnet test --filter "Tipo=Integracion"` |
| Funcionales y de aceptación | `dotnet test --filter "Tipo=Funcional"` |
| Funcionales en navegador (Selenium) | `dotnet test --filter "Tipo=Selenium"` |
| No funcionales · seguridad y usabilidad | `dotnet test --filter "Tipo=Seguridad"` |
| No funcionales · carga y rendimiento | `dotnet test --filter "Tipo=Carga"` |
| No funcionales · estrés | `dotnet test --filter "Tipo=Estres"` |
| Solo aceptación | `dotnet test --filter "FullyQualifiedName~_CA"` |
| Todas | `dotnet test` |

Para regenerar las evidencias de un tipo con reporte HTML y TRX:

```powershell
dotnet test --filter "Tipo=Unitaria" --logger "html;LogFileName=Unitaria.html" --logger "trx;LogFileName=Unitaria.trx" --results-directory docs/evidencias/pruebas
```

Todas, salvo las unitarias, crean la base temporal `PharmaElite_SBI_Test` y la eliminan al terminar; nunca tocan `PharmaElite_SBI`.
Las de Selenium necesitan Microsoft Edge; la primera vez, Selenium Manager descarga el controlador de Edge. Para ver el navegador
trabajar: `$env:SBI_SELENIUM_VISIBLE = "1"` (y, opcional, `$env:SBI_SELENIUM_PAUSA_MS = "800"`) antes de `dotnet test`.

## Unitarias · 219 de 219

Reglas del negocio y componentes aislados, sin base de datos ni servidor web: estado del stock, vencimientos, exactitud, criticidad, RUC, matriz de permisos, rotación, sobreinventario, reposición, quiebres de stock, exportación a Excel, lector de archivos y verificador de privilegios de latgroup.

| Clase de prueba | Casos | Correctos | Ejemplos |
|---|---|---|---|
| ClasificadorTablasPruebas | 17 | 17 | `TablaConColumnasDePersonaEsSensible`, `ClasificaTablasNuevasPorNombre` |
| CodigoBdPruebas | 3 | 3 | `UnCodigoDesconocidoSeRechaza`, `CadaValorSeConvierteEnSuCodigoYVuelve` |
| ConsultasExtraccionPruebas | 20 | 20 | `HU21_CA5_ConsultaSoloLee`, `HU21_CA5_ConsultaNoContieneColumnasExcluidas` |
| CriticidadPruebas | 4 | 4 | `HU02_CA2_OrdenaDelMasCriticoAlMenosCritico`, `CoberturaEsStockEntreMinimo` |
| ExactitudPruebas | 5 | 5 | `ConteoSinDiferenciasTieneExactitudCien`, `SinLineasOSinCantidadContadaNoHayDatosSuficientes` |
| ExportacionPruebas | 5 | 5 | `ElNombreDelArchivoNoTieneTildesNiEspacios`, `LosIndicadoresDeLaPantallaPasanAlArchivo` |
| FuenteArchivoPruebas | 11 | 11 | `HU13_CA2_ArchivoQueNoSePuedeProcesar`, `NormalizaLasCabecerasComoElSprint1` |
| OrganizacionPruebas | 1 | 1 | `CadaClaseDePruebaDeclaraSuTipo` |
| PermisosYReportesPruebas | 36 | 36 | `MatrizPorDefectoDeRequisitos`, `LosCodigosDePermisoSonUnicos` |
| PruebasHumo | 1 | 1 | `Humo_LaSolucionCompilaYEjecutaPruebas` |
| ReglasQuiebresPruebas | 15 | 15 | `UnProductoQueNuncaTuvoStockNoSumaQuiebresNiDiasSinStock`, `ElStockNegativoCuentaComoSinStockYSinDatosNoHayQuiebres` |
| ReglasReposicionPruebas | 10 | 10 | `LosDiasDeCoberturaSonUnParametro`, `SiElStockCubreLaNecesidadNoSeSugiereNada` |
| ReglasRotacionPruebas | 24 | 24 | `EnElLimiteExactoLaDivisionPeriodicaNoCambiaLaClase`, `ConsumoPromedioDiarioEsElConsumoEntreLosDias` |
| ReglasSobreinventarioPruebas | 9 | 9 | `ConStockParaExactamenteLosDiasConfiguradosNoHayExceso`, `SinExcesoNoHaySobreinventario` |
| ReglasStockPruebas | 23 | 23 | `FaltanteParaLlegarAlMinimo`, `EstadoDelStockSegunMinimoYMaximo` |
| ReglasVencimientoPruebas | 10 | 10 | `HorizontePorDefectoEsNoventaDias`, `LoteSinFechaDeVencimientoEsVigente` |
| RucPruebas | 14 | 14 | `RucValido`, `ReglaDeOnceDigitosDeLasCargas` |
| VerificadorPrivilegiosPruebas | 11 | 11 | `HU21_CA5_SinGrantsNoSeConsideraSoloLectura`, `HU21_CA5_CuentaConPrivilegiosDeEscrituraOrolSeRechaza` |

## Integración · 67 de 67

Componentes junto con SQL Server real (base temporal `PharmaElite_SBI_Test`, que las pruebas crean y eliminan): migraciones, restricciones CHECK y únicas, procedimientos `etl` y `dw`, vistas y el proceso de carga completo.

| Clase de prueba | Casos | Correctos | Ejemplos |
|---|---|---|---|
| CargaServicioPruebas | 16 | 16 | `HU21_MovimientosHistoricosSeSincronizanSinDuplicarse`, `HU21_CambioDeStockSeRegistraComoMovimientoDeSincronizacion` |
| CoherenciaVistasPruebas | 24 | 24 | `ElRucDelProcedimientoCoincideConElDelDominio`, `ConversionDeTextoAFechaConLosFormatosDelSprint1` |
| ImportacionArchivoPruebas | 6 | 6 | `HU13_ElArchivoNoModificaProductosAdministradosDesdeLatgroup`, `HU13_CA1_ArchivoValidoActualizaElInventario` |
| InicializadorDatosPruebas | 7 | 7 | `EsIdempotenteYNoPisaLosCambiosDelAdministrador`, `RestablecerAdministradorConUnaClaveDebilNoQuitaLaClaveActual` |
| MigracionesPruebas | 6 | 6 | `ExistenLosCincoEsquemasYLosObjetosProgramables`, `ElCalendarioCubreDel2024Al2028` |
| PruebasHumoWeb | 1 | 1 | `Humo_SaludDevuelve200` |
| RestriccionesPruebas | 7 | 7 | `UnRegistroDeStockPorLoteYAlmacen`, `HU17_CA2_ElMinimoMayorQueElMaximoSeRechaza` |

## Funcionales y de aceptación · 168 de 168

La aplicación web de punta a punta (servidor de pruebas y HTML real): inicio de sesión, formularios, reportes y mantenimiento. Las que empiezan con `HUxx_CAy_` verifican cada criterio de aceptación.

| Clase de prueba | Casos | Correctos | Ejemplos |
|---|---|---|---|
| AdministracionPruebas | 16 | 16 | `HU20_CA2_y_CA3_QuitarUnReporteDeniegaElAccesoDesdeLaSiguienteSolicitudYSeAudita`, `HU20_ConLosCuatroSprintsTerminadosLaMatrizYaNoMarcaReportesPendientes` |
| AnalisisInventarioPruebas | 12 | 12 | `SinExcesosNiFaltantesR10YR11LoIndicanConUnMensaje`, `HU04_CA2_CadaProductoSeClasificaEnAltaMediaBajaOSinMovimiento` |
| AuditoriaPruebas | 2 | 2 | `HU17_CA4_UnaModificacionQuedaRegistradaConValoresAnterioresYNuevos`, `InsercionDesactivacionYEliminacionQuedanRegistradas` |
| CargasWebPruebas | 11 | 11 | `R06_LosFiltrosPorEstadoYFechaSeAplican`, `HU13_CA3_AlTerminarLaCargaLaFechaDeUltimaCargaSeActualiza` |
| ConteosPruebas | 25 | 25 | `UnPerfilSinPermisoRecibe403EnConteosYAuditoria`, `HU14_CA1_LasCantidadesContadasSeGuardanConLaFechaDelConteoYElRegistroEsCiego` |
| MantenimientoPruebas | 42 | 42 | `HU19_CA1_UnaCategoriaNuevaSeOfreceEnLosFormulariosYEnLosFiltros`, `HU17_CA5_UnPerfilSinPermisoRecibe403AunqueEscribaLaDireccion` |
| PanelYStockPruebas | 17 | 17 | `HU11_ElPeriodoSeFiltraPorLaFechaDeCorte`, `HU11_CA3_LimpiarFiltrosVuelveALaInformacionCompleta` |
| ReportesOperativosPruebas | 29 | 29 | `RNF11_LosReportesOperativosMuestranIndicadoresAntesDeFiltrosYContenido`, `HU07_CA3_SiElProductoNoExisteSeIndicaQueNoSeEncontraronResultados` |
| TableroGestionPruebas | 14 | 14 | `HU10_CA2_LosFiltrosDeCategoriaYAlmacenRecalculanTodoElTablero`, `HU09_CA3_SinConteosCerradosSeInformaQueNoHayDatosSuficientes` |

## Funcionales en navegador (Selenium) · 5 de 5

Selenium WebDriver controla Microsoft Edge sobre la aplicación servida por Kestrel en un puerto real: escribe en los formularios, pulsa los botones y lee lo que muestra cada página (registro de productos, solicitud de acceso, acceso denegado, buscador e indicadores arriba).

| Clase de prueba | Casos | Correctos | Ejemplos |
|---|---|---|---|
| SeleniumPruebas | 5 | 5 | `HU07_CA1_EnElNavegadorElBuscadorDeLaBarraSuperiorEncuentraElProductoAunqueSeEscribaSinTildes`, `HU17_CA2_EnElNavegadorUnCodigoRepetidoMuestraElErrorJuntoAlCampoYNoGuarda` |

Cada prueba guarda una captura de la pantalla final en `capturas-selenium`, dentro de la carpeta de salida de las pruebas
(`tests/SBI.Pruebas/bin/<configuración>/net10.0/capturas-selenium`).

## No funcionales · seguridad y usabilidad · 25 de 25

Permisos por perfil (403 en cada acción protegida, recorrida por datos), bloqueo de cuenta, antifalsificación, cabeceras CSP y orden de indicadores arriba en cada pantalla (RNF11).

| Clase de prueba | Casos | Correctos | Ejemplos |
|---|---|---|---|
| CoberturaPermisosPruebas | 3 | 3 | `RNF11_ElPanelYCadaReporteActivoMuestranLosIndicadoresArribaConCadaPerfilQueTieneAcceso`, `TodasLasAccionesDeLosControladoresDeDatosExigenUnPermiso` |
| SeguridadPruebas | 22 | 22 | `HU16_CA2_CuentaPendienteOInactivaNoIngresaYSeLeIndica`, `PostSinTokenAntifalsificacionDevuelve400` |

## No funcionales · carga y rendimiento · 1 de 1

10 usuarios concurrentes hacen 200 solicitudes al panel y a los reportes sobre un inventario del tamaño del real; cada respuesta debe tardar menos de 10 s (RNF05).

| Clase de prueba | Casos | Correctos | Ejemplos |
|---|---|---|---|
| CargaPruebas | 1 | 1 | `DiezUsuariosConcurrentesConsultanElPanelYLosReportesYCadaRespuestaTardaMenosDe10Segundos` |

Resultado medido (salida de la prueba):

```
Prueba de carga · 10 usuarios concurrentes × 20 solicitudes = 200 solicitudes
Inventario: 150 productos, 300 lotes, 600 registros de stock, 10 almacenes
Duración total: 2988 ms · rendimiento: 66.9 solicitudes/s · errores: 0
Tiempo por solicitud: promedio 142 ms · mediana 125 ms · p95 255 ms · máximo 354 ms
```

| Pantalla | Solicitudes | Promedio (ms) | p95 (ms) | Máximo (ms) |
|---|---|---|---|---|
| / | 33 | 223 | 313 | 354 |
| /Reportes/Stock | 34 | 166 | 244 | 277 |
| /Reportes/Stock?estado=Sin%20stock&orden=valor&desc=true | 34 | 170 | 255 | 274 |
| /Reportes/BajoMinimo | 34 | 99 | 207 | 220 |
| /Reportes/Vencimientos | 33 | 95 | 132 | 133 |
| /Reportes/Disponibilidad?q=carga%201 | 32 | 96 | 154 | 197 |

## No funcionales · estrés · 1 de 1

La concurrencia sube por etapas (10, 25 y 50 usuarios, 850 solicitudes) para ver cómo crecen los tiempos; todas las solicitudes deben responder sin errores en cada etapa (los tiempos se informan).

| Clase de prueba | Casos | Correctos | Ejemplos |
|---|---|---|---|
| EstresPruebas | 1 | 1 | `LaConcurrenciaSubeDe10A50UsuariosYLaAplicacionRespondeTodoSinErroresEnCadaEtapa` |

Resultado medido (salida de la prueba):

```
Prueba de estrés · etapas de 10, 25, 50 usuarios concurrentes × 10 solicitudes
Inventario: 150 productos, 300 lotes, 600 registros de stock, 10 almacenes
```

| Usuarios | Solicitudes | Errores | Promedio (ms) | p95 (ms) | Máximo (ms) | Solicitudes/s |
|---|---|---|---|---|---|---|
| 10 | 100 | 0 | 136 | 252 | 418 | 64.4 |
| 25 | 250 | 0 | 436 | 1040 | 2532 | 51.5 |
| 50 | 500 | 0 | 659 | 2275 | 4200 | 64.5 |

## Rendimiento con los datos reales (RNF05)

Además de la prueba de carga, los tiempos se midieron con los datos migrados de `latgroup` (151 productos) y la aplicación
en Release, desde `rpt.consulta`, que registra cada consulta con su duración:

| Pantalla | Consultas | Promedio | Máximo |
|---|---|---|---|
| Panel «Situación general» | 7 | 417 ms | 1 470 ms (primera carga) |
| R01 Stock consolidado | 8 | 149 ms | 246 ms |

Para repetirlo: usa la aplicación unos minutos y ejecuta en SSMS
`SELECT codigo_reporte, COUNT(*) AS consultas, AVG(duracion_ms) AS promedio, MAX(duracion_ms) AS maximo FROM rpt.consulta GROUP BY codigo_reporte;`.
