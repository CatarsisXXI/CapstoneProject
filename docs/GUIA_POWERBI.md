# Guía de Power BI · Pasar el informe del Sprint 1 a `PharmaElite_SBI`

El informe de Power BI del Sprint 1 leía la vista `dbo.vw_stock_vigente` de la base `PharmaElite_DW`.
En el Sprint 2 la información vive en la base `PharmaElite_SBI`, esquema `dw` (esquema estrella por
cortes, DD22). La vista nueva `dw.vw_stock_vigente` conserva las mismas columnas y en el mismo orden,
así que el informe solo cambia de base y de esquema: no hay que rehacer gráficos ni medidas.

La base del Sprint 1 (`PharmaElite_DW`) no se modifica: puedes conservar una copia del informe antiguo
para comparar.

## 1. Qué cambia

| | Sprint 1 | Sprint 2 |
|---|---|---|
| Servidor | `DESKTOP-F1JOSS0\SQLEXPRESS` | El mismo |
| Base de datos | `PharmaElite_DW` | `PharmaElite_SBI` |
| Vista principal | `dbo.vw_stock_vigente` | `dw.vw_stock_vigente` |
| Origen de los datos | Archivo cargado en la web | Sincronización con `latgroup`, archivos y mantenimiento en la web |
| Actualización | Cada carga completada | Cada carga completada genera un corte en `dw` (`dw.usp_generar_corte`) |

Columnas de `dw.vw_stock_vigente`:

| Columna | Igual que en el Sprint 1 | Descripción |
|---|---|---|
| `codigo`, `nombre`, `categoria`, `laboratorio`, `unidad_medida` | Sí | Datos del producto |
| `stock` | Sí | Unidades en todos los lotes activos y almacenes (incluye vencidos) |
| `stock_minimo`, `stock_maximo` | Sí | Umbrales del producto (el máximo puede estar vacío) |
| `valor` | Sí | Valor en soles a costo unitario de cada lote |
| `vence_primero`, `lotes` | Sí | Vencimiento más próximo y lotes con stock |
| `stock_disponible` | Nueva | Sin lotes vencidos ni almacenes que no cuentan como disponibles (DD26, DD31) |
| `estado` | Nueva | Sin stock, Bajo mínimo, Normal o Sobreinventario, calculado con el stock disponible |
| `id_producto`, `id_corte` | Nuevas | Claves para relacionar con las otras vistas |

## 2. Cambiar el origen en Power BI Desktop

1. Abre el informe del Sprint 1 (`.pbix`) en Power BI Desktop.
2. Menú **Inicio › Transformar datos** (se abre el Editor de Power Query).
3. Selecciona la consulta que lee `vw_stock_vigente` y abre **Inicio › Editor avanzado**.
4. Reemplaza el contenido por:

   ```
   let
       Origen = Sql.Database("DESKTOP-F1JOSS0\SQLEXPRESS", "PharmaElite_SBI"),
       Stock = Origen{[Schema = "dw", Item = "vw_stock_vigente"]}[Data]
   in
       Stock
   ```

5. Pulsa **Listo**. Si Power BI pide credenciales, elige **Windows** y «Usar mis credenciales actuales»
   (la misma cuenta con la que entras a SQL Server Management Studio).
6. **Cerrar y aplicar**. Los gráficos del Sprint 1 se recalculan con los datos nuevos.
7. Guarda el informe con otro nombre, por ejemplo `PharmaElite_SBI_Sprint2.pbix`.

Otra forma, sin el editor avanzado: **Transformar datos › Configuración de origen de datos › Cambiar
origen** (base `PharmaElite_SBI`) y luego, en el paso «Navegación» de la consulta, elige `dw.vw_stock_vigente`.

### Usuario de solo lectura para Power BI (opcional)

Si el informe se va a publicar o abrir desde otro equipo, usa el inicio de sesión `sbi_powerbi`, que
solo puede leer el esquema `dw`. Se crea con `database/seguridad/usuarios_bd.sql`; la contraseña se
pasa como variable SQLCMD y no queda escrita en ningún archivo (ver las instrucciones del propio
script). En Power BI elige **Base de datos** como tipo de credencial e ingresa ese usuario.

## 3. Vistas nuevas para el Sprint 2

Agrégalas con **Obtener datos › SQL Server** (misma base) y relaciónalas por `id_producto`:

| Vista | Para qué sirve |
|---|---|
| `dw.vw_historico_stock` | Stock, stock disponible y valor por corte, fecha y producto: evolución en el tiempo |
| `dw.vw_exactitud_conteo` | Exactitud de cada conteo físico cerrado, por almacén y fecha (indicador de la tesis) |

Medidas sugeridas en DAX:

```
Valor del inventario = SUM ( vw_stock_vigente[valor] )
Unidades disponibles = SUM ( vw_stock_vigente[stock_disponible] )
Productos sin stock = CALCULATE ( COUNTROWS ( vw_stock_vigente ), vw_stock_vigente[estado] = "Sin stock" )
Productos bajo mínimo = CALCULATE ( COUNTROWS ( vw_stock_vigente ), vw_stock_vigente[estado] = "Bajo mínimo" )
Exactitud del inventario (%) =
    ( 1 - DIVIDE ( SUM ( vw_exactitud_conteo[diferencia_absoluta] ), SUM ( vw_exactitud_conteo[total_contado] ) ) ) * 100
```

La medida de exactitud suma las diferencias y lo contado antes de dividir, igual que la fórmula de
REQUISITOS §7.7; no promedies los porcentajes de cada conteo.

## 4. Cuándo se actualizan los datos

- Cada sincronización con `latgroup` o importación de archivo completada genera un corte en `dw`.
  Una simulación no genera corte. Al cerrar un conteo físico se agrega a `dw.hecho_conteo`.
- En Power BI pulsa **Actualizar** después de la sincronización diaria.
- Fecha del corte que estás viendo: `SELECT MAX(fecha_hora) FROM dw.corte;`.
- Los cambios hechos en la web (por ejemplo, un ajuste de stock) aparecen en los reportes de la web al
  instante y en Power BI desde el siguiente corte.

## 5. Comprobar que el informe cuadra con la web

Con los mismos datos, los totales del informe deben coincidir con el panel «Situación general» de la
web (sin filtros). Esta consulta da los mismos números que las tarjetas I01, I02, I03 e I04:

```sql
SELECT COUNT(*) AS productos, SUM(stock_disponible) AS unidades_disponibles, SUM(valor) AS valor,
       SUM(CASE WHEN estado = N'Sin stock' THEN 1 ELSE 0 END) AS sin_stock
FROM dw.vw_stock_vigente;
```

Comprobación del 11/10/2026 con los datos migrados (corte 2): 151 productos, 312 747 unidades
disponibles, S/ 4 179 487,01 y 96 productos sin stock, iguales en `dw.vw_stock_vigente` y en el panel.
