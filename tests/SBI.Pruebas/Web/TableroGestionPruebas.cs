using System.Net;
using System.Text.Json;
using AngleSharp.Dom;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Conteos;
using SBI.Pruebas.Infraestructura;
using SBI.Web.Modelos;

namespace SBI.Pruebas.Web;

/// <summary>
/// Sprint 4 desde la web: quiebres de stock (HU08), exactitud del inventario (HU09), tablero de gestión R12 (HU10) y
/// exportación a Excel e impresión de los reportes (HU12). Sin cargas registradas, el periodo por defecto son los 90 días
/// que terminan hoy; el stock de cada día se reconstruye desde el stock vigente y los movimientos (DD50).
/// </summary>
[Collection(ColeccionBaseDatos.Nombre)]
[Trait(TiposPrueba.Clave, TiposPrueba.Funcional)]
public class TableroGestionPruebas(BaseDatosPrueba bd) : IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        await bd.LimpiarDatosOperativosAsync();
        await UsuariosPrueba.AsegurarAsync(bd);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static DateOnly Hoy => DateOnly.FromDateTime(DateTime.Today);

    private Almacen? almacen;

    private async Task<Almacen> AlmacenAsync()
    {
        if (almacen is null)
        {
            await using var db = bd.CrearContexto();
            almacen = await new DatosPrueba(db).AlmacenAsync();
        }

        return almacen;
    }

    /// <summary>Producto en una categoría nueva con un lote que hoy tiene <paramref name="stock"/> unidades.</summary>
    private async Task<(Lote Lote, Categoria Categoria)> ProductoAsync(string codigo, decimal stock, decimal minimo = 0)
    {
        var destino = await AlmacenAsync();
        await using var db = bd.CrearContexto();
        var datos = new DatosPrueba(db);
        var (categoria, unidad) = await datos.CatalogosAsync();
        var producto = await datos.ProductoAsync(categoria, unidad, minimo);
        producto.Codigo = codigo;
        producto.Nombre = $"Producto {codigo}";
        await db.SaveChangesAsync();
        return (await datos.LoteAsync(producto, destino, stock, Hoy.AddYears(2)), categoria);
    }

    private async Task MovimientoAsync(Lote lote, TipoMovimiento tipo, string documento, decimal cantidad, int haceDias)
    {
        await using var db = bd.CrearContexto();
        db.Movimientos.Add(new Movimiento
        {
            FechaHora = Hoy.AddDays(-haceDias).ToDateTime(new TimeOnly(10, 0)),
            IdLote = lote.Id,
            IdAlmacen = (await AlmacenAsync()).Id,
            Tipo = tipo,
            Cantidad = cantidad,
            DocumentoReferencia = documento,
            Origen = OrigenDato.Latgroup,
            IdOrigen = Guid.NewGuid().ToString("N")
        });
        await db.SaveChangesAsync();
    }

    private Task CompraAsync(Lote lote, decimal cantidad, int haceDias) => MovimientoAsync(lote, TipoMovimiento.Ingreso, "MCO", cantidad, haceDias);

    private Task VentaAsync(Lote lote, decimal cantidad, int haceDias) => MovimientoAsync(lote, TipoMovimiento.Salida, "MSV", cantidad, haceDias);

    private static string[] Codigos(IDocument documento, string tabla) =>
        documento.QuerySelectorAll($"#{tabla} tr[data-producto]").Select(e => e.GetAttribute("data-producto")!).ToArray();

    private static string[] Celdas(IDocument documento, string tabla, string codigo) =>
        documento.QuerySelector($"#{tabla} tr[data-producto='{codigo}']")?.QuerySelectorAll("td").Select(c => c.TextContent.Trim()).ToArray()
        ?? throw new Xunit.Sdk.XunitException($"No aparece {codigo} en {tabla}.");

    private static int[] Valores(IDocument documento, string grafico) =>
        JsonSerializer.Deserialize<int[]>(documento.QuerySelector($"#{grafico}")!.GetAttribute("data-valores")!)!;

    /// <summary>Abre, registra y cierra un conteo con las cantidades indicadas por número de lote, como lo hace el Jefe de Almacén.</summary>
    private async Task ConteoCerradoAsync(Navegador jefe, IReadOnlyDictionary<string, decimal> contado)
    {
        var abrir = await jefe.EnviarAsync("/Conteos", "/Conteos/Abrir", new Dictionary<string, string>
        {
            ["idAlmacen"] = (await AlmacenAsync()).Id.ToString(), ["fechaConteo"] = Hoy.ToString("yyyy-MM-dd"), ["observacion"] = "Conteo de prueba"
        });
        var id = int.Parse(abrir.Ruta().Split('/')[^1]);
        await using var db = bd.CrearContexto();
        var detalles = await db.ConteoDetalles.Where(d => d.IdConteo == id).Select(d => new { d.Lote!.NumeroLote, d.Id }).ToListAsync();
        var formulario = await jefe.FormularioAsync($"/Conteos/Registrar/{id}", "#formulario-conteo");
        foreach (var d in detalles)
        {
            formulario.Con(ConteoServicio.CampoCantidad(d.Id), contado[d.NumeroLote].ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        await formulario.Con("cerrar", "true").EnviarAsync();
        Assert.Equal(EstadoConteo.Cerrado, (await db.Conteos.AsNoTracking().SingleAsync(c => c.Id == id)).Estado);
    }

    private static async Task<XLWorkbook> ExcelAsync(HttpResponseMessage respuesta)
    {
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", respuesta.Content.Headers.ContentType?.MediaType);
        return new XLWorkbook(new MemoryStream(await respuesta.Content.ReadAsByteArrayAsync()));
    }

    private static IXLCell Celda(IXLWorksheet hoja, string texto) =>
        hoja.CellsUsed().FirstOrDefault(c => c.GetString() == texto) ?? throw new Xunit.Sdk.XunitException($"El archivo no tiene «{texto}».");

    /// <summary>Títulos de la tabla exportada y códigos de sus filas (primera columna).</summary>
    private static (string[] Columnas, string[] Codigos) Tabla(IXLWorksheet hoja)
    {
        var cabecera = Celda(hoja, "Código").WorksheetRow();
        var columnas = cabecera.CellsUsed().Select(c => c.GetString()).ToArray();
        var codigos = hoja.RowsUsed().Where(r => r.RowNumber() > cabecera.RowNumber()).Select(r => r.Cell(1).GetString()).ToArray();
        return (columnas, codigos);
    }

    // ================================================================== HU08 · quiebres de stock

    [Fact]
    public async Task HU08_CA1_UnProductoQueSeQuedoSinStockEnElPeriodoSeCuentaYApareceConLaFechaDelQuiebre()
    {
        var (quiebre, _) = await ProductoAsync("QB-A", stock: 0);
        await CompraAsync(quiebre, 50, haceDias: 40);
        await VentaAsync(quiebre, 50, haceDias: 10);       // de 50 a 0: quiebre hace 10 días
        var (normal, _) = await ProductoAsync("QB-B", stock: 100);
        await VentaAsync(normal, 20, haceDias: 5);          // nunca llega a cero
        await ProductoAsync("QB-C", stock: 0);              // nunca tuvo stock: no se evalúa
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var (respuesta, r12) = await jefe.PaginaAsync("/Reportes/Indicadores");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Navegador.VerificarOrdenIndicadores(r12);
        Assert.Equal("1", Navegador.ValorIndicador(r12, "R12-1"));
        Assert.Equal(["QB-A"], Codigos(r12, "tabla-quiebres"));
        var c = Celdas(r12, "tabla-quiebres", "QB-A");
        Assert.Equal("1", c[1]);
        Assert.Equal("60", c[2]);                           // 49 días antes de la compra y 11 desde el quiebre
        Assert.Equal(Formatos.Fecha(Hoy.AddDays(-10)), c[3]);
        // Disponibilidad = 1 − 60 / (2 productos con stock × 90 días).
        Assert.Equal(Formatos.Porcentaje(66.67m), Navegador.ValorIndicador(r12, "R12-2"));
        Assert.Contains("1 de 2", r12.QuerySelector("#resumen-quiebres")!.TextContent.Replace("\n", " "));
        await using var db = bd.CrearContexto();
        Assert.True(await db.ConsultasReporte.AnyAsync(x => x.CodigoReporte == "R12"));
    }

    [Fact]
    public async Task HU08_CA2_AlCambiarElPeriodoSeRecalculanLosQuiebresYSeVenPorMes()
    {
        var (lote, _) = await ProductoAsync("QB-P", stock: 0);
        await CompraAsync(lote, 30, haceDias: 60);
        await VentaAsync(lote, 30, haceDias: 50);           // primer quiebre
        await CompraAsync(lote, 20, haceDias: 20);
        await VentaAsync(lote, 20, haceDias: 5);            // segundo quiebre
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var (_, noventa) = await jefe.PaginaAsync("/Reportes/Indicadores");
        var desde = Hoy.AddDays(-29);
        var (_, treinta) = await jefe.PaginaAsync($"/Reportes/Indicadores?desde={FiltroAnalisisModelo.Iso(desde)}&hasta={FiltroAnalisisModelo.Iso(Hoy)}");

        Assert.Equal("2", Navegador.ValorIndicador(noventa, "R12-1"));
        Assert.Equal(2, Valores(noventa, "grafico-quiebres").Sum());
        Assert.Equal("1", Navegador.ValorIndicador(treinta, "R12-1"));
        Assert.Equal("1", Celdas(treinta, "tabla-quiebres", "QB-P")[1]);
        var meses = (Hoy.Year - desde.Year) * 12 + Hoy.Month - desde.Month + 1;
        Assert.Equal(meses, Valores(treinta, "grafico-quiebres").Length);
        Assert.Equal(1, Valores(treinta, "grafico-quiebres").Sum());
        Assert.Contains("(30 días)", treinta.QuerySelector("#periodo-analisis")!.TextContent);
    }

    [Fact]
    public async Task HU08_CA3_SinQuiebresElIndicadorEsCeroYSeExplica()
    {
        var (lote, _) = await ProductoAsync("QB-OK", stock: 80);
        await VentaAsync(lote, 10, haceDias: 3);
        using var gerencia = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Gerencia);

        var (_, r12) = await gerencia.PaginaAsync("/Reportes/Indicadores");

        Assert.Equal("0", Navegador.ValorIndicador(r12, "R12-1"));
        Assert.Contains("Ningún producto se quedó sin stock", r12.QuerySelector("[data-indicador='R12-1']")!.TextContent);
        Assert.NotNull(r12.QuerySelector("#sin-quiebres"));
        Assert.NotNull(r12.QuerySelector("#sin-productos-quiebre"));
        Assert.Equal(Formatos.Porcentaje(100), Navegador.ValorIndicador(r12, "R12-2"));
    }

    // ================================================================== HU09 · exactitud del inventario

    [Fact]
    public async Task HU09_CA1_ConUnConteoCerradoSeVeLaExactitudCalculadaConLaFormulaDelProyecto()
    {
        var (a, _) = await ProductoAsync("EX-A", stock: 100);
        var (b, _) = await ProductoAsync("EX-B", stock: 50);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        await ConteoCerradoAsync(jefe, new Dictionary<string, decimal> { [a.NumeroLote] = 90, [b.NumeroLote] = 52 });

        var (_, r12) = await jefe.PaginaAsync("/Reportes/Indicadores");

        // [1 − (10 + 2) / (90 + 52)] × 100 = 91,55 %.
        Assert.Equal(Formatos.Porcentaje(91.55m), Navegador.ValorIndicador(r12, "R12-3"));
        Assert.Contains("Último conteo cerrado", r12.QuerySelector("[data-indicador='R12-3']")!.TextContent);
        Assert.Equal("[91.55]", r12.QuerySelector("#grafico-exactitud")!.GetAttribute("data-valores"));
    }

    [Fact]
    public async Task HU09_CA2_SeVenLosProductosConMayorDiferenciaEntreElStockRegistradoYElContado()
    {
        var (a, _) = await ProductoAsync("DF-A", stock: 100);
        var (b, _) = await ProductoAsync("DF-B", stock: 50);
        var (c, _) = await ProductoAsync("DF-C", stock: 20);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        await ConteoCerradoAsync(jefe, new Dictionary<string, decimal> { [a.NumeroLote] = 90, [b.NumeroLote] = 52, [c.NumeroLote] = 20 });

        var (_, r12) = await jefe.PaginaAsync("/Reportes/Indicadores");

        Assert.Equal(["DF-A", "DF-B"], Codigos(r12, "tabla-diferencias"));   // de mayor a menor diferencia; DF-C cuadra
        Assert.Equal("-10", Celdas(r12, "tabla-diferencias", "DF-A")[4]);
        Assert.Equal("+2", Celdas(r12, "tabla-diferencias", "DF-B")[4]);
    }

    [Fact]
    public async Task HU09_CA3_SinConteosCerradosSeInformaQueNoHayDatosSuficientes()
    {
        await ProductoAsync("SC-A", stock: 10);
        using var gerencia = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Gerencia);

        var (_, r12) = await gerencia.PaginaAsync("/Reportes/Indicadores");

        Assert.Equal("Sin datos", Navegador.ValorIndicador(r12, "R12-3"));
        Assert.Contains("No hay datos suficientes", r12.QuerySelector("[data-indicador='R12-3']")!.TextContent);
        Assert.Contains("No hay datos suficientes", r12.QuerySelector("#sin-exactitud")!.TextContent);
        Assert.Empty(Codigos(r12, "tabla-diferencias"));
    }

    // ================================================================== HU10 · tablero de gestión R12

    [Fact]
    public async Task HU10_CA1_UnaSolaPantallaMuestraLosIndicadoresDeGestionArribaYSusGraficos()
    {
        var (lote, _) = await ProductoAsync("TB-A", stock: 5, minimo: 10);
        await VentaAsync(lote, 45, haceDias: 8);
        using var gerencia = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Gerencia);
        await gerencia.PaginaAsync("/Reportes/Stock");   // deja una consulta registrada para el tiempo promedio

        var (respuesta, r12) = await gerencia.PaginaAsync("/Reportes/Indicadores");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Navegador.VerificarOrdenIndicadores(r12);
        Assert.Equal(Enumerable.Range(1, 8).Select(i => $"R12-{i}"),
            r12.QuerySelectorAll("#indicadores [data-indicador]").Select(e => e.GetAttribute("data-indicador")!));
        Assert.Equal("1", Navegador.ValorIndicador(r12, "R12-6"));    // bajo mínimo
        Assert.Contains("1 bajo mínimo", r12.QuerySelector("[data-indicador='R12-6']")!.TextContent);
        Assert.EndsWith("veces", Navegador.ValorIndicador(r12, "R12-5"));
        Assert.Matches(@"^\d+ ms$|^\d+(\.\d+)? s$", Navegador.ValorIndicador(r12, "R12-8")!);
        foreach (var grafico in new[] { "grafico-rotacion", "grafico-tiempos" })
        {
            Assert.NotNull(r12.QuerySelector($"#contenido #{grafico}"));
        }

        Assert.NotNull(r12.QuerySelector("nav a[href='/Reportes/Indicadores']"));
    }

    [Fact]
    public async Task HU10_CA2_LosFiltrosDeCategoriaYAlmacenRecalculanTodoElTablero()
    {
        var (a, categoriaA) = await ProductoAsync("FC-A", stock: 0, minimo: 5);
        await CompraAsync(a, 10, haceDias: 30);
        await VentaAsync(a, 10, haceDias: 4);
        var (b, _) = await ProductoAsync("FC-B", stock: 0, minimo: 5);
        await CompraAsync(b, 10, haceDias: 30);
        await VentaAsync(b, 10, haceDias: 6);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var (_, todo) = await jefe.PaginaAsync("/Reportes/Indicadores");
        var (_, categoria) = await jefe.PaginaAsync($"/Reportes/Indicadores?categoria={categoriaA.Id}");
        int otro;
        await using (var db = bd.CrearContexto())
        {
            otro = (await new DatosPrueba(db).AlmacenAsync()).Id;   // otro almacén, sin stock
        }

        var (_, almacenVacio) = await jefe.PaginaAsync($"/Reportes/Indicadores?almacen={otro}");

        Assert.Equal("2", Navegador.ValorIndicador(todo, "R12-1"));
        Assert.Equal("2", Navegador.ValorIndicador(todo, "R12-6"));
        Assert.Equal("1", Navegador.ValorIndicador(categoria, "R12-1"));
        Assert.Equal("1", Navegador.ValorIndicador(categoria, "R12-6"));
        Assert.Equal(["FC-A"], Codigos(categoria, "tabla-quiebres"));
        Assert.Equal("0", Navegador.ValorIndicador(almacenVacio, "R12-1"));
        Assert.Contains(categoriaA.Id.ToString(), categoria.QuerySelector("[data-indicador='R12-6']")!.GetAttribute("href"));
    }

    [Fact]
    public async Task HU10_CA3_CadaIndicadorLlevaASuReporteDeDetalle()
    {
        var (lote, _) = await ProductoAsync("DT-A", stock: 2, minimo: 10);
        await VentaAsync(lote, 8, haceDias: 3);
        using var gerencia = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Gerencia);

        var (_, r12) = await gerencia.PaginaAsync("/Reportes/Indicadores");
        string Enlace(string codigo) => r12.QuerySelector($"a[data-indicador='{codigo}']")?.GetAttribute("href")
                                        ?? throw new Xunit.Sdk.XunitException($"{codigo} no tiene enlace.");

        Assert.Equal("#quiebres", Enlace("R12-1"));
        Assert.StartsWith("/Reportes/Conteos", Enlace("R12-3"));
        Assert.StartsWith("/Reportes/Sobreinventario", Enlace("R12-4"));
        Assert.StartsWith("/Reportes/Rotacion", Enlace("R12-5"));
        Assert.StartsWith("/Reportes/BajoMinimo", Enlace("R12-6"));
        Assert.StartsWith("/Reportes/Vencimientos", Enlace("R12-7"));
        var (respuesta, r02) = await gerencia.PaginaAsync(Enlace("R12-6"));
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(["DT-A"], Codigos(r02, "tabla-bajo-minimo"));
    }

    [Fact]
    public async Task HU10_ElTableroSoloLoVenLosPerfilesConPermisoYElServidorRechazaALosDemas()
    {
        using var compras = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Compras);
        using var ventas = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Ventas);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        Assert.Equal(HttpStatusCode.Forbidden, (await compras.GetAsync("/Reportes/Indicadores")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ventas.GetAsync("/Reportes/Indicadores?formato=xlsx")).StatusCode);
        var (_, panelCompras) = await compras.PaginaAsync("/Reportes/Rotacion");
        Assert.Null(panelCompras.QuerySelector("nav a[href='/Reportes/Indicadores']"));
        Assert.Equal(HttpStatusCode.OK, (await jefe.GetAsync("/Reportes/Indicadores")).StatusCode);
    }

    // ================================================================== HU12 · exportación e impresión

    [Fact]
    public async Task HU12_CA1_ElExcelTieneLosMismosFiltrosColumnasEIndicadoresQueLaPantallaYTodasLasFilas()
    {
        var (a, categoria) = await ProductoAsync("XL-A", stock: 0, minimo: 5);
        await ProductoAsync("XL-B", stock: 3, minimo: 5);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var (_, r02) = await jefe.PaginaAsync($"/Reportes/BajoMinimo?categoria={categoria.Id}");
        var enlace = r02.QuerySelector("#exportar-excel")!.GetAttribute("href")!;
        var respuesta = await jefe.GetAsync(enlace);
        using var libro = await ExcelAsync(respuesta);
        var hoja = libro.Worksheet(1);

        Assert.Contains("formato=xlsx", enlace);
        Assert.Contains($"categoria={categoria.Id}", enlace);
        Assert.Equal("R02 · Bajo mínimo y sin stock", hoja.Cell(1, 1).GetString());
        Assert.Contains($"Categoría: {categoria.Nombre}", Celda(hoja, $"Filtros: Categoría: {categoria.Nombre}").GetString());
        Assert.Equal(Navegador.ValorIndicador(r02, "R02-1"), Celda(hoja, "Productos sin stock").CellRight().GetString());
        var (columnas, codigos) = Tabla(hoja);
        Assert.Equal(["XL-A"], codigos);
        Assert.Contains("Faltante", columnas);
        Assert.Equal(5m, Celda(hoja, "XL-A").CellRight(7).GetValue<decimal>());
        Assert.Matches(@"^R02_bajo-minimo-y-sin-stock_\d{8}-\d{4}\.xlsx$", respuesta.Content.Headers.ContentDisposition!.FileName!.Trim('"'));
        await using var db = bd.CrearContexto();
        Assert.True(await db.ConsultasReporte.AnyAsync(x => x.CodigoReporte == "R02" && x.Filtros!.Contains("formato=xlsx")));
    }

    [Fact]
    public async Task HU12_CA1_LosReportesDeAnalisisYElTableroTambienSeExportan()
    {
        var (lote, _) = await ProductoAsync("XL-R", stock: 0);
        await CompraAsync(lote, 40, haceDias: 20);
        await VentaAsync(lote, 40, haceDias: 2);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        foreach (var (ruta, titulo) in new[]
                 {
                     ("/Reportes/Stock", "R01 · Stock consolidado"), ("/Reportes/Vencimientos", "R03 · Vencimientos"),
                     ("/Reportes/Rotacion", "R09 · Rotación de inventario"), ("/Reportes/Sobreinventario", "R10 · Sobreinventario"),
                     ("/Reportes/Reposicion", "R11 · Sugerencia de reposición"), ("/Reportes/Indicadores", "R12 · Tablero de indicadores de gestión")
                 })
        {
            var (_, pagina) = await jefe.PaginaAsync(ruta);
            using var libro = await ExcelAsync(await jefe.GetAsync(pagina.QuerySelector("#exportar-excel")!.GetAttribute("href")!));
            Assert.Equal(titulo, libro.Worksheet(1).Cell(1, 1).GetString());
        }

        var (_, r12) = await jefe.PaginaAsync("/Reportes/Indicadores");
        using var quiebres = await ExcelAsync(await jefe.GetAsync(r12.QuerySelector("#exportar-excel")!.GetAttribute("href")!));
        Assert.Equal(["XL-R"], Tabla(quiebres.Worksheet(1)).Codigos);
        Assert.Equal("1", Celda(quiebres.Worksheet(1), "Quiebres de stock").CellRight().GetString());
    }

    [Fact]
    public async Task HU12_CA2_HayUnaVersionImprimibleSinMenuNiFiltrosConTituloFechaEIndicadores()
    {
        await ProductoAsync("PR-A", stock: 10);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var (_, r01) = await jefe.PaginaAsync("/Reportes/Stock");
        var css = await (await jefe.GetAsync("/css/app.css")).Content.ReadAsStringAsync();

        var boton = r01.QuerySelector("#imprimir")!;
        Assert.True(boton.HasAttribute("data-imprimir"));
        Assert.Contains("Imprimir o guardar en PDF", boton.TextContent);
        var datos = r01.QuerySelector("#datos-impresion.solo-impresion")!.TextContent;
        Assert.Contains("Impreso el", datos);
        Assert.True(datos.Contains("Datos actualizados al", StringComparison.Ordinal) || datos.Contains("Aún no hay datos cargados", StringComparison.Ordinal));
        Assert.NotNull(r01.QuerySelector("#encabezado h1"));
        var impresion = css[css.IndexOf("@media print", StringComparison.Ordinal)..];
        Assert.Contains(".lateral", impresion);
        Assert.Contains("#filtros", impresion);
        Assert.Contains(".acciones-reporte", impresion);
        Assert.Contains(".solo-impresion { display: block", impresion);
        Assert.Null(r01.QuerySelector("script:not([src])"));   // el botón usa app.js, sin scripts en línea
    }

    [Fact]
    public async Task HU12_CA3_SinPermisoDeCostosElArchivoNoTieneValoresEnSoles()
    {
        await ProductoAsync("CO-A", stock: 10);
        using var ventas = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Ventas);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        using var sinCostos = await ExcelAsync(await ventas.GetAsync("/Reportes/Stock?formato=xlsx"));
        using var conCostos = await ExcelAsync(await jefe.GetAsync("/Reportes/Stock?formato=xlsx"));

        var hojaSin = sinCostos.Worksheet(1);
        Assert.DoesNotContain(hojaSin.CellsUsed(), c => c.GetString().Contains("S/", StringComparison.Ordinal) || c.GetString().StartsWith("Valor", StringComparison.Ordinal));
        Assert.DoesNotContain("Valor disponible", Tabla(hojaSin).Columnas);
        Assert.Contains("Valor disponible", Tabla(conCostos.Worksheet(1)).Columnas);
        Assert.Equal(15m, Celda(conCostos.Worksheet(1), "CO-A").WorksheetRow().LastCellUsed().GetValue<decimal>());   // 10 × 1,50
    }
}
