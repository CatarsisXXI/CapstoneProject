# Manual para demostrar las pruebas del SBI-PE

Este manual explica, paso a paso, cómo ejecutar y mostrar ante el docente o el jurado las **447 pruebas
automatizadas** del proyecto, organizadas en siete tipos. Incluye la preparación, dos formas de ejecutarlas
(Visual Studio o la terminal), un guion de 10 minutos, una prueba que «falla a propósito» para demostrar que
las pruebas sí detectan errores, y las respuestas a las preguntas más probables.

Los resultados ya ejecutados y sus reportes están en `docs/EVIDENCIAS_PRUEBAS.md` y `docs/evidencias/pruebas/`;
la relación de cada criterio de aceptación con su prueba, en `docs/TRAZABILIDAD_PRUEBAS.md`.

## 1. Qué se demuestra

| Tipo | Casos | Duración aprox. | Qué verifica | Ejemplo para contar |
|---|---|---|---|---|
| Unitarias | 194 | 5 s | Reglas del negocio sin base de datos ni servidor web | Con stock 10 y mínimo 10, el producto está «Normal», no «Bajo mínimo» |
| Integración | 67 | 30 s | Componentes junto con SQL Server real | La base rechaza un stock negativo; una carga con más de 20 % de rechazos se anula |
| Funcionales y de aceptación | 154 (78 de aceptación) | 2 min | La aplicación web de punta a punta, como un usuario | HU17 CA2: registrar un código repetido muestra el error junto al campo y no guarda |
| Funcionales en navegador (Selenium) | 5 | 1 min 20 s | Microsoft Edge real controlado por Selenium: escribe, pulsa y lee la pantalla | El navegador registra un código repetido y ve el error en rojo junto al campo |
| No funcionales · seguridad y usabilidad | 25 | 30 s | Permisos (403), bloqueo de cuenta, cabeceras, indicadores arriba | Cada acción protegida devuelve «Acceso denegado» al perfil sin permiso |
| No funcionales · carga | 1 | 30 s | 10 usuarios a la vez, 200 solicitudes | Ninguna respuesta tarda más de 10 s (RNF05) |
| No funcionales · estrés | 1 | 1 min | 10, 25 y 50 usuarios a la vez, 850 solicitudes | Todas responden sin errores en cada etapa; la tabla muestra cómo crecen los tiempos |
| **Total** | **447** | **de 6 a 10 min** | | |

Mensaje central de la demostración: **cada criterio de aceptación de los sprints 1, 2 y 3 (60 en total) tiene al
menos una prueba automática con su código en el nombre** (`HU17_CA2_…`), y todas se ejecutan con un solo comando.

## 2. Preparación

### El día anterior

1. **SQL Server encendido.** Las pruebas de integración, funcionales, de seguridad y de carga usan
   `DESKTOP-F1JOSS0\SQLEXPRESS`. Para comprobarlo, en PowerShell:

   ```powershell
   sqlcmd -S "DESKTOP-F1JOSS0\SQLEXPRESS" -E -C -Q "SELECT @@VERSION"
   ```

   Si falla, abre *Servicios* de Windows (`services.msc`) e inicia «SQL Server (SQLEXPRESS)».
2. **Ensayo completo.** Desde la carpeta del proyecto ejecuta `dotnet test` una vez (de 4 a 8 minutos, según lo
   que esté abierto en el equipo). Debe terminar con
   `Correctas! - Con error: 0, Superado: 447, Omitido: 0, Total: 447`.
3. **No se necesita MySQL.** Las pruebas no se conectan a `latgroup`: usan una fuente de datos simulada.

### 15 minutos antes

1. **Detén la aplicación** si la tienes abierta desde Visual Studio (*Depurar › Detener depuración* o
   Mayús+F5). Si sigue abierta, la compilación de las pruebas falla con
   «No se pudo copiar … bloqueado por: "SBI.Web"».
2. Abre una ventana de **PowerShell** en la carpeta del proyecto y aumenta el tamaño de letra (Ctrl+rueda
   del ratón) para que se lea en el proyector.
3. Compila una vez para que las ejecuciones en vivo sean rápidas: `dotnet build` (0 errores, 0 advertencias).
4. Ten abiertos de antemano, en pestañas:
   - `docs/evidencias/pruebas/Funcional.html` (doble clic, se abre en el navegador);
   - `docs/TRAZABILIDAD_PRUEBAS.md`;
   - en Visual Studio: `tests/SBI.Pruebas/Dominio/ReglasDominioPruebas.cs`,
     `tests/SBI.Pruebas/Web/MantenimientoPruebas.cs` y `src/SBI.Dominio/Reglas/ReglasStock.cs`.
5. Opcional: abre **SQL Server Management Studio** conectado a `DESKTOP-F1JOSS0\SQLEXPRESS`, para mostrar
   cómo aparece y desaparece la base temporal de pruebas (paso 4 del guion).

> Las pruebas **nunca tocan** la base real `PharmaElite_SBI`: crean una base temporal `PharmaElite_SBI_Test`,
> la llenan con datos de prueba y la eliminan al terminar. Si una ejecución se interrumpe, la siguiente la
> borra y la vuelve a crear sola.

## 3. Opción A · Desde Visual Studio 2026 (la más visual)

1. Abre `SBI.PharmaElite.slnx`.
2. Menú *Prueba › Explorador de pruebas* (Ctrl+E, T).
3. En la barra del Explorador, botón **Agrupar por › Rasgos**. Aparecen cinco grupos:
   `Tipo [Unitaria]`, `Tipo [Integracion]`, `Tipo [Funcional]`, `Tipo [Selenium]`, `Tipo [Seguridad]`, `Tipo [Carga]` y
   `Tipo [Estres]`.
4. Clic derecho sobre un grupo › **Ejecutar**. Cada prueba correcta queda con un círculo verde; arriba se
   ve el total de correctas y el tiempo.
5. Para mostrar las pruebas de una historia, escribe `HU17` en el cuadro de búsqueda del Explorador.
6. Doble clic sobre una prueba abre su código. En la prueba de carga, el panel de detalle muestra el enlace
   **Salida** con la tabla de tiempos.
7. Para abrir un resultado ya guardado: *Prueba › Explorador de pruebas › Abrir archivo de resultados* y elige
   un `.trx` de `docs/evidencias/pruebas/`.

## 4. Opción B · Desde la terminal (PowerShell)

Todos los comandos se ejecutan en la carpeta del proyecto.

| Qué ejecutar | Comando |
|---|---|
| Todas | `dotnet test` |
| Unitarias | `dotnet test --filter "Tipo=Unitaria"` |
| Integración | `dotnet test --filter "Tipo=Integracion"` |
| Funcionales y de aceptación | `dotnet test --filter "Tipo=Funcional"` |
| Seguridad y usabilidad | `dotnet test --filter "Tipo=Seguridad"` |
| Selenium (Edge sin ventana) | `dotnet test --filter "Tipo=Selenium"` |
| Selenium viendo el navegador (todo en una línea, en la misma ventana) | `$env:SBI_SELENIUM_VISIBLE = "1"; $env:SBI_SELENIUM_PAUSA_MS = "800"; dotnet test --filter "Tipo=Selenium" --logger "console;verbosity=detailed"` |
| Carga, con la tabla de tiempos | `dotnet test --filter "Tipo=Carga" --logger "console;verbosity=detailed"` |
| Estrés, con la tabla por etapas | `dotnet test --filter "Tipo=Estres" --logger "console;verbosity=detailed"` |
| Solo las de aceptación (todas las historias) | `dotnet test --filter "FullyQualifiedName~_CA"` |
| Las de una historia (por ejemplo, HU17) | `dotnet test --filter "FullyQualifiedName~HU17_"` |
| Una clase de prueba | `dotnet test --filter "FullyQualifiedName~ReglasStockPruebas"` |
| Ver el nombre de cada prueba mientras corre | agrega `--logger "console;verbosity=normal"` a cualquier comando |

Resultado esperado al final de cada ejecución (ejemplo de las unitarias):

```
Correctas! - Con error:     0, Superado:   144, Omitido:     0, Total:   144, Duración: 4 s - SBI.Pruebas.dll (net10.0)
```

## 5. Guion de la demostración (10 minutos)

| Minuto | Qué hacer | Qué decir |
|---|---|---|
| 0:00 – 1:00 | Mostrar la tabla del apartado 1 o la Figura 25 del informe. | «El producto tiene 447 pruebas automatizadas de siete tipos. Ninguna historia se dio por terminada sin pruebas que verifiquen sus criterios.» |
| 1:00 – 2:00 | **Unitarias:** `dotnet test --filter "Tipo=Unitaria"` (5 s). Abrir `ReglasDominioPruebas.cs` (líneas 10 a 27). | «Cada fila `InlineData` es un caso: stock, mínimo, máximo y el estado esperado. Probamos los valores límite: con stock 10 y mínimo 10 el estado es Normal; con 9,99 es Bajo mínimo.» |
| 2:00 – 3:30 | **Prueba que falla a propósito** (apartado 6). | «Si alguien cambia la regla por error, la prueba lo detecta de inmediato y dice qué esperaba y qué obtuvo.» |
| 3:30 – 4:30 | **Integración:** `dotnet test --filter "Tipo=Integracion"` (30 s). Mientras corre, en SSMS refrescar *Bases de datos*: aparece `PharmaElite_SBI_Test`; al terminar, refrescar otra vez: desaparece. | «Estas pruebas usan SQL Server real, pero en una base temporal: comprueban que la base rechaza stock negativo, códigos repetidos y vencimientos anteriores a la fabricación, y que una carga con más de 20 % de errores se anula sin tocar los datos anteriores.» |
| 4:30 – 6:30 | **Aceptación:** `dotnet test --filter "FullyQualifiedName~HU17_"` (25 pruebas, 35 s). Abrir `MantenimientoPruebas.cs`, prueba `HU17_CA2_UnCodigoRepetidoMuestraElErrorJuntoAlCampoYNoGuarda` (línea 240). Mostrar en `TRAZABILIDAD_PRUEBAS.md` la fila de HU17 CA2 y luego `Funcional.html` con las 142 correctas. | «La prueba se lee como el criterio: **dado** un producto existente, **cuando** el Jefe de Almacén registra otro con el mismo código, **entonces** ve el error junto al campo y en la base sigue habiendo uno solo. Se ejecuta sobre la aplicación real, con inicio de sesión y formulario.» |
| 6:30 – 8:00 | **Seguridad:** `dotnet test --filter "Tipo=Seguridad"` (30 s). | «Una sola prueba recorre todas las acciones protegidas y comprueba que cada perfil sin permiso recibe 403, aunque escriba la dirección. Otras verifican el bloqueo al quinto intento fallido, las contraseñas y que los indicadores estén siempre arriba.» |
| 8:00 – 9:30 | **Carga:** `dotnet test --filter "Tipo=Carga" --logger "console;verbosity=detailed"` (30 s). Señalar la tabla de tiempos. | «Diez usuarios a la vez hacen 200 solicitudes sobre un inventario del tamaño del real. No hubo errores y la más lenta tardó menos de un segundo; el requisito RNF05 pide menos de 10.» |
| 9:30 – 10:00 | Cierre: mostrar el resultado del ensayo completo (`Superado: 447`) y la carpeta `docs/evidencias/pruebas/`. | «Cada tipo dejó su reporte HTML y TRX como evidencia, y cualquiera puede repetir la ejecución con `dotnet test`.» |

Si el tiempo es corto, ejecuta en vivo solo las unitarias y la prueba que falla a propósito, y muestra el resto con
los reportes HTML de `docs/evidencias/pruebas/`.

## 6. La prueba que falla a propósito

Demuestra que las pruebas no «pasan siempre»: si se rompe una regla del negocio, la detectan.

1. Abre `src/SBI.Dominio/Reglas/ReglasStock.cs`. En la línea 19 cambia `<` por `<=`:

   ```csharp
   if (stockDisponible <= stockMinimo)   // antes: stockDisponible < stockMinimo
   ```

   Guarda el archivo (Ctrl+S).
2. Ejecuta solo las pruebas de esa regla:

   ```powershell
   dotnet test --filter "FullyQualifiedName~ReglasStockPruebas"
   ```

3. Resultado (comprobado el 11/10/2026): **1 de 23 falla** y explica por qué:

   ```
   EstadoDelStockSegunMinimoYMaximo(stock: 10, minimo: 10, maximo: 20, esperado: Normal) [FAIL]
   Assert.Equal() Failure: Values differ
   Expected: Normal
   Actual:   BajoMinimo
   Con error! - Con error:     1, Superado:    22, Omitido:     0, Total:    23
   ```

   Explica: «con stock igual al mínimo, el producto ya cubre su mínimo y debe estar Normal; el cambio lo
   marcaba como Bajo mínimo y habría generado alertas falsas».
4. **Deshaz el cambio** (importante):

   ```powershell
   git checkout -- src/SBI.Dominio/Reglas/ReglasStock.cs
   ```

5. Vuelve a ejecutar el comando del paso 2: `Superado: 23`.

Al terminar, `git status` no debe mostrar archivos modificados.

## 7. Regenerar las evidencias (reportes HTML y TRX)

Si cambias algo y quieres actualizar los reportes de `docs/evidencias/pruebas/`, ejecuta en PowerShell:

```powershell
foreach ($t in "Unitaria","Integracion","Funcional","Selenium","Seguridad","Carga","Estres") {
  dotnet test --filter "Tipo=$t" --logger "html;LogFileName=$t.html" --logger "trx;LogFileName=$t.trx" --results-directory docs/evidencias/pruebas
}
```

El HTML se abre con doble clic en cualquier navegador; el TRX, en Visual Studio (apartado 3, paso 7).

## 8. Preguntas probables y cómo responderlas

| Pregunta | Respuesta |
|---|---|
| ¿Las pruebas usan los datos reales de la empresa? | No. Usan una base temporal con datos de prueba que se crea y se elimina en cada ejecución. Los datos reales se verificaron aparte con la conciliación contra `latgroup` y con los tiempos registrados en `rpt.consulta`. |
| ¿Qué diferencia hay entre una prueba funcional y una de aceptación? | Las funcionales prueban la aplicación de punta a punta. Las de aceptación son funcionales cuyo nombre empieza con el criterio que verifican (`HUxx_CAy_`): son la prueba objetiva de que la historia cumple lo acordado. |
| ¿Cómo sé que todos los criterios tienen prueba? | `docs/TRAZABILIDAD_PRUEBAS.md` relaciona los 51 criterios con sus pruebas y su resultado. |
| ¿Usaron Selenium? | Sí: cinco pruebas controlan Microsoft Edge con Selenium WebDriver sobre la aplicación en un puerto real. Las otras 142 funcionales usan Mvc.Testing, que levanta la aplicación en memoria, y AngleSharp, que lee el HTML: son más rápidas (menos de 1 s cada una frente a unos 15 s) y no dependen de un navegador. |
| ¿Por qué no JMeter o K6 para el estrés? | JMeter exige instalar Java y K6 tiene licencia AGPL, que el proyecto no admite (DD43). La prueba de estrés usa xUnit y se ejecuta con `dotnet test`, como todas las demás. |
| ¿Cómo se prueba la seguridad si los botones están ocultos? | Las pruebas no usan los botones: envían la solicitud directamente a la dirección. El servidor responde 403 si el perfil no tiene permiso. |
| ¿Y la validación con los usuarios? | Está prevista con el usuario clave de Pharma Elite en la fase de pruebas y validación del cronograma; las pruebas automatizadas aseguran que el producto que se valida cumple los criterios. |
| ¿Cuánto tarda la aplicación con los datos reales? | Medido con `rpt.consulta`: el panel 0,42 s y el stock consolidado 0,15 s en promedio (`docs/EVIDENCIAS_PRUEBAS.md`). |

## 9. Problemas frecuentes

| Síntoma | Causa y solución |
|---|---|
| «No se pudo copiar … apphost.exe … bloqueado por: "SBI.Web"» | La aplicación sigue abierta. Detén la depuración en Visual Studio (Mayús+F5) o cierra la ventana de `dotnet run`, y vuelve a ejecutar. |
| «A network-related or instance-specific error» o «Cannot open database» | SQL Server está apagado: inícialo en `services.msc`. Si usas otro servidor, indícalo antes de ejecutar: `$env:SBI_PRUEBAS_SERVIDOR = "NOMBRE\SQLEXPRESS"`. |
| La primera ejecución tarda mucho más | Es la compilación inicial. Ejecuta `dotnet build` antes de la demostración. |
| Los tiempos de la prueba de carga cambian entre ejecuciones | Es normal: dependen de lo que esté haciendo el equipo. El límite es 10 s y los valores típicos están por debajo de 1 s. |
| Quedó la base `PharmaElite_SBI_Test` después de cancelar | No pasa nada: la siguiente ejecución la elimina y la crea de nuevo. |
| Las pruebas de Selenium pasan pero no se ve el navegador | La variable `SBI_SELENIUM_VISIBLE` no llegó a la prueba (se configuró en otra ventana o con la sintaxis de cmd). La consola lo indica con «Microsoft Edge sin ventana (headless)». Ejecuta la línea completa de la tabla del apartado 4, que configura la variable y la prueba juntas. |
| Olvidaste deshacer el cambio del apartado 6 | `git checkout -- src/SBI.Dominio/Reglas/ReglasStock.cs` y luego `git status` para confirmar. |
