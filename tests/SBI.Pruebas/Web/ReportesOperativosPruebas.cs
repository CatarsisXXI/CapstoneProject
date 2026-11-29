using System.Net;
using Microsoft.EntityFrameworkCore;
using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Dominio.Parametros;
using SBI.Pruebas.Infraestructura;

namespace SBI.Pruebas.Web;

/// <summary>Alertas y R02 (HU02), vencimientos R03 (HU03) y disponibilidad R04 (HU07), probados desde la web.</summary>
[Collection(ColeccionBaseDatos.Nombre)]
[Trait(TiposPrueba.Clave, TiposPrueba.Funcional)]
public class ReportesOperativosPruebas(BaseDatosPrueba bd) : IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        await bd.LimpiarDatosOperativosAsync();
        await UsuariosPrueba.AsegurarAsync(bd);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static DateOnly Hoy => DateOnly.FromDateTime(DateTime.Today);

    /// <summary>Crea un producto con nombre y código fijos y, si se indica, un lote con stock en el almacén.</summary>
    private async Task<Producto> ProductoAsync(string codigo, string nombre, decimal minimo, decimal stock, Almacen almacen, DateOnly? vence = null)
    {
        await using var db = bd.CrearContexto();
        var datos = new DatosPrueba(db);
        var (categoria, unidad) = await datos.CatalogosAsync();
        var producto = await datos.ProductoAsync(categoria, unidad, minimo, maximo: null);
        producto.Codigo = codigo;
        producto.Nombre = nombre;
        await db.SaveChangesAsync();
        if (stock > 0)
        {
            await datos.LoteAsync(producto, almacen, stock, vence ?? Hoy.AddYears(2));
        }

        return producto;
    }

    private async Task<Almacen> AlmacenAsync(TipoAlmacen tipo = TipoAlmacen.Aprobados)
    {
        await using var db = bd.CrearContexto();
        return await new DatosPrueba(db).AlmacenAsync(tipo);
    }

    private async Task<Lote> LoteAsync(Producto producto, Almacen almacen, decimal cantidad, DateOnly? vence, EstadoLote estado = EstadoLote.Activo,
        string? numero = null)
    {
        await using var db = bd.CrearContexto();
        var lote = await new DatosPrueba(db).LoteAsync(producto, almacen, cantidad, vence, estado);
        if (numero is not null)
        {
            lote.NumeroLote = numero;
            await db.SaveChangesAsync();
        }

        return lote;
    }

    // ================================================================== HU02 · alertas y R02

    [Fact]
    public async Task HU02_CA1_UnProductoBajoElMinimoApareceResaltadoEnLasAlertasDelPanel()
    {
        var almacen = await AlmacenAsync();
        await ProductoAsync("ALR-BAJO", "Amoxicilina 500 mg", minimo: 10, stock: 4, almacen);
        await ProductoAsync("ALR-OK", "Ibuprofeno 400 mg", minimo: 10, stock: 50, almacen);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var (_, panel) = await jefe.PaginaAsync("/");

        var alerta = panel.QuerySelector("#alertas-stock [data-alerta='ALR-BAJO']");
        Assert.NotNull(alerta);
        Assert.Contains("alerta-ambar", alerta.ClassName);
        Assert.Contains("Bajo mínimo", alerta.TextContent);
        Assert.Contains("faltan 6", alerta.TextContent);
        Assert.Null(panel.QuerySelector("#alertas-stock [data-alerta='ALR-OK']"));
        Assert.Null(panel.QuerySelector("#sin-alertas"));
        Assert.StartsWith("/Reportes/BajoMinimo", panel.QuerySelector("#ver-alertas")!.GetAttribute("href"));
    }

    [Fact]
    public async Task HU02_CA2_LasAlertasVanDelMasCriticoAlMenosCriticoEnElPanelYEnR02()
    {
        var almacen = await AlmacenAsync();
        await ProductoAsync("ORD-5", "Producto cobertura media", minimo: 10, stock: 5, almacen);
        await ProductoAsync("ORD-3B", "Beta cobertura baja", minimo: 10, stock: 3, almacen);
        await ProductoAsync("ORD-0", "Zeta sin stock", minimo: 10, stock: 0, almacen);
        await ProductoAsync("ORD-3A", "Alfa cobertura baja", minimo: 10, stock: 3, almacen);
        await ProductoAsync("ORD-2", "Producto cobertura mínima", minimo: 10, stock: 2, almacen);
        string[] esperado = ["ORD-0", "ORD-2", "ORD-3A", "ORD-3B", "ORD-5"];
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var (_, panel) = await jefe.PaginaAsync("/");
        var (_, r02) = await jefe.PaginaAsync("/Reportes/BajoMinimo");

        Assert.Equal(esperado, panel.QuerySelectorAll("#lista-alertas [data-alerta]").Select(e => e.GetAttribute("data-alerta")!));
        Assert.Equal(esperado, r02.QuerySelectorAll("#tabla-bajo-minimo tr[data-producto]").Select(e => e.GetAttribute("data-producto")!));
        Assert.Contains("alerta-critica", panel.QuerySelector("[data-alerta='ORD-0']")!.ClassName);
    }

    [Fact]
    public async Task HU02_CA3_SinProductosBajoElMinimoSeIndicaQueNoHayAlertasActivas()
    {
        var almacen = await AlmacenAsync();
        await ProductoAsync("SIN-ALR", "Producto con stock suficiente", minimo: 5, stock: 40, almacen);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var (_, panel) = await jefe.PaginaAsync("/");
        var (_, r02) = await jefe.PaginaAsync("/Reportes/BajoMinimo");

        Assert.Contains("No hay alertas activas", panel.QuerySelector("#sin-alertas")!.TextContent);
        Assert.Empty(panel.QuerySelectorAll("#lista-alertas [data-alerta]"));
        Assert.Contains("No hay alertas activas", r02.QuerySelector("#sin-alertas")!.TextContent);
        Assert.Equal("0", Navegador.ValorIndicador(r02, "R02-1"));
        Assert.Equal("0", Navegador.ValorIndicador(r02, "R02-2"));
    }

    [Fact]
    public async Task HU02_R02CalculaFaltanteYReposicionYRespetaLosFiltros()
    {
        var almacen = await AlmacenAsync();
        var otro = await AlmacenAsync();
        var producto = await ProductoAsync("REP-1", "Producto a reponer", minimo: 20, stock: 0, almacen);
        await LoteAsync(producto, almacen, 5, Hoy.AddYears(1));
        await ProductoAsync("REP-2", "Producto en otro almacén", minimo: 10, stock: 2, otro);
        using var compras = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Compras);

        var (_, todo) = await compras.PaginaAsync("/Reportes/BajoMinimo");
        var (_, filtrado) = await compras.PaginaAsync($"/Reportes/BajoMinimo?almacen={otro.Id}");

        Assert.Equal("23", Navegador.ValorIndicador(todo, "R02-3"));
        Assert.Equal("S/ 34.50", Navegador.ValorIndicador(todo, "R02-4"));
        Assert.Contains("15", todo.QuerySelector("tr[data-producto='REP-1']")!.QuerySelectorAll("td")[4].TextContent);
        Assert.NotNull(filtrado.QuerySelector("tr[data-producto='REP-2']"));
        // En el otro almacén REP-1 no tiene stock: aparece como sin stock con su mínimo completo por reponer.
        Assert.Contains("Sin stock", filtrado.QuerySelector("tr[data-producto='REP-1']")!.TextContent);
    }

    [Fact]
    public async Task HU02_LasTarjetasDelPanelEnlazanSoloALosReportesQueElPerfilPuedeAbrir()
    {
        var almacen = await AlmacenAsync();
        await ProductoAsync("ENL-1", "Producto bajo mínimo", minimo: 10, stock: 1, almacen);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        using var consulta = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Consulta);

        var (_, deJefe) = await jefe.PaginaAsync("/");
        var (_, deConsulta) = await consulta.PaginaAsync("/");

        string? Enlace(AngleSharp.Dom.IDocument d, string codigo) =>
            d.QuerySelector($"[data-indicador='{codigo}']")?.QuerySelector("a")?.GetAttribute("href") ?? d.QuerySelector($"a[data-indicador='{codigo}']")?.GetAttribute("href");
        Assert.StartsWith("/Reportes/BajoMinimo", Enlace(deJefe, "I05"));
        Assert.StartsWith("/Reportes/Vencimientos", Enlace(deJefe, "I07"));
        Assert.StartsWith("/Reportes/Stock", Enlace(deConsulta, "I05"));
        Assert.Null(Enlace(deConsulta, "I07"));
        Assert.Null(deConsulta.QuerySelector("#ver-alertas"));
        Assert.NotNull(deConsulta.QuerySelector("#alertas-stock [data-alerta='ENL-1']"));
    }

    // ================================================================== HU03 · R03 vencimientos

    [Fact]
    public async Task HU03_CA1_UnLoteQueVenceDentroDelHorizonteApareceConSuFechaYDiasRestantes()
    {
        var almacen = await AlmacenAsync();
        var producto = await ProductoAsync("VEN-20", "Jarabe por vencer", minimo: 0, stock: 0, almacen);
        await LoteAsync(producto, almacen, 12, Hoy.AddDays(20), numero: "L-POR-VENCER");
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var (_, documento) = await jefe.PaginaAsync("/Reportes/Vencimientos");

        var fila = documento.QuerySelector("#tabla-por-vencer tr[data-lote='L-POR-VENCER']");
        Assert.NotNull(fila);
        var celdas = fila.QuerySelectorAll("td");
        Assert.Equal(Hoy.AddDays(20).ToString("dd/MM/yyyy"), celdas[2].TextContent.Trim());
        Assert.Equal("20", celdas[3].TextContent.Trim());
        Assert.Equal("1", Navegador.ValorIndicador(documento, "R03-4"));
        Assert.Null(documento.QuerySelector("#tabla-vencidos tr[data-lote='L-POR-VENCER']"));
    }

    [Fact]
    public async Task HU03_CA2_UnLoteVencidoSeMuestraEnUnGrupoDistintoYDiferenciado()
    {
        var almacen = await AlmacenAsync();
        var producto = await ProductoAsync("VEN-X", "Crema vencida", minimo: 0, stock: 0, almacen);
        await LoteAsync(producto, almacen, 7, Hoy.AddDays(-15), numero: "L-VENCIDO");
        await LoteAsync(producto, almacen, 3, Hoy.AddDays(-5), EstadoLote.Anulado, "L-ANULADO");
        using var gerencia = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Gerencia);

        var (_, documento) = await gerencia.PaginaAsync("/Reportes/Vencimientos");

        var fila = documento.QuerySelector("#grupo-vencidos #tabla-vencidos tr[data-lote='L-VENCIDO']");
        Assert.NotNull(fila);
        Assert.Contains("hace 15", fila.TextContent);
        Assert.Contains("venc-vencido", fila.QuerySelectorAll("td")[3].ClassName);
        Assert.Null(documento.QuerySelector("#tabla-por-vencer tr[data-lote='L-VENCIDO']"));
        Assert.Null(documento.QuerySelector("tr[data-lote='L-ANULADO']"));
        Assert.Equal("1", Navegador.ValorIndicador(documento, "R03-1"));
        Assert.Equal("7", Navegador.ValorIndicador(documento, "R03-2"));
        Assert.Equal("S/ 10.50", Navegador.ValorIndicador(documento, "R03-3"));
    }

    [Fact]
    public async Task HU03_CA3_AlCambiarElHorizonteLaListaSeRecalculaSinCambiarElParametroGlobal()
    {
        var almacen = await AlmacenAsync();
        var producto = await ProductoAsync("VEN-120", "Tabletas a 120 días", minimo: 0, stock: 0, almacen);
        await LoteAsync(producto, almacen, 30, Hoy.AddDays(120), numero: "L-120");
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var (_, porDefecto) = await jefe.PaginaAsync("/Reportes/Vencimientos");
        var (_, ampliado) = await jefe.PaginaAsync("/Reportes/Vencimientos?horizonte=150");

        Assert.Null(porDefecto.QuerySelector("tr[data-lote='L-120']"));
        Assert.NotNull(ampliado.QuerySelector("#tabla-por-vencer tr[data-lote='L-120']"));
        Assert.Equal("150", ampliado.QuerySelector("#horizonte")!.GetAttribute("value"));
        Assert.Equal("1", Navegador.ValorIndicador(ampliado, "R03-6"));
        await using var db = bd.CrearContexto();
        Assert.Equal("90", (await db.Parametros.SingleAsync(p => p.Clave == ParametrosSistema.DiasAlertaVencimiento)).Valor);
    }

    [Fact]
    public async Task HU03_LosLotesSinFechaSeInformanComoObservacionYElFiltroDeEstadoSeRespeta()
    {
        var almacen = await AlmacenAsync();
        var producto = await ProductoAsync("VEN-MIX", "Producto mixto", minimo: 0, stock: 0, almacen);
        await LoteAsync(producto, almacen, 5, null, numero: "L-SIN-FECHA");
        await LoteAsync(producto, almacen, 5, Hoy.AddDays(-1), numero: "L-AYER");
        await LoteAsync(producto, almacen, 5, Hoy.AddDays(10), numero: "L-DIEZ");
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var (_, todos) = await jefe.PaginaAsync("/Reportes/Vencimientos");
        var (_, soloVencidos) = await jefe.PaginaAsync("/Reportes/Vencimientos?estado=Vencido");

        Assert.Contains("1 lote(s) con stock no tienen fecha", todos.QuerySelector("#lotes-sin-fecha")!.TextContent);
        Assert.Null(todos.QuerySelector("tr[data-lote='L-SIN-FECHA']"));
        Assert.NotNull(soloVencidos.QuerySelector("tr[data-lote='L-AYER']"));
        Assert.Null(soloVencidos.QuerySelector("#grupo-por-vencer"));
    }

    // ================================================================== HU07 · R04 disponibilidad

    [Fact]
    public async Task HU07_CA1_AlBuscarPorCodigoSeMuestraElStockDisponible()
    {
        var aprobados = await AlmacenAsync();
        var cuarentena = await AlmacenAsync(TipoAlmacen.Cuarentena);
        var producto = await ProductoAsync("DISP-001", "Paracetamol 500 mg", minimo: 0, stock: 40, aprobados, Hoy.AddDays(200));
        await LoteAsync(producto, aprobados, 9, Hoy.AddDays(-3));
        await LoteAsync(producto, cuarentena, 11, Hoy.AddDays(300));
        using var ventas = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Ventas);

        var (_, documento) = await ventas.PaginaAsync("/Reportes/Disponibilidad?q=DISP-001");

        var fila = documento.QuerySelector("#tabla-disponibilidad tr[data-producto='DISP-001']");
        Assert.NotNull(fila);
        Assert.Equal("40", fila.QuerySelector("strong")!.TextContent.Trim());
        Assert.Contains(aprobados.Nombre, fila.TextContent);
        Assert.DoesNotContain(cuarentena.Nombre, fila.TextContent);
        Assert.Contains("20 no disponibles", fila.TextContent);
        Assert.Contains(Hoy.AddDays(200).ToString("dd/MM/yyyy"), fila.TextContent);
        Assert.Equal("1", Navegador.ValorIndicador(documento, "R04-1"));
        Assert.Equal("1", Navegador.ValorIndicador(documento, "R04-2"));
    }

    [Fact]
    public async Task HU07_CA2_UnTextoParcialMuestraTodasLasCoincidenciasSinImportarMayusculasNiTildes()
    {
        var almacen = await AlmacenAsync();
        await ProductoAsync("ACI-1", "Ácido fólico 5 mg", minimo: 0, stock: 10, almacen);
        await ProductoAsync("ACI-2", "ACIDO ASCÓRBICO 500 MG", minimo: 0, stock: 0, almacen);
        await ProductoAsync("OTRO-1", "Loratadina 10 mg", minimo: 0, stock: 10, almacen);
        using var ventas = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Ventas);

        var (_, documento) = await ventas.PaginaAsync("/Reportes/Disponibilidad?q=acido");

        var codigos = documento.QuerySelectorAll("#tabla-disponibilidad tr[data-producto]").Select(f => f.GetAttribute("data-producto")).ToList();
        Assert.Equal(["ACI-2", "ACI-1"], codigos);
        Assert.Contains("Sin stock disponible", documento.QuerySelector("tr[data-producto='ACI-2']")!.TextContent);
        Assert.Equal("2", Navegador.ValorIndicador(documento, "R04-1"));
        Assert.Equal("1", Navegador.ValorIndicador(documento, "R04-3"));
    }

    [Fact]
    public async Task HU07_CA3_SiElProductoNoExisteSeIndicaQueNoSeEncontraronResultados()
    {
        using var ventas = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Ventas);

        var (_, documento) = await ventas.PaginaAsync("/Reportes/Disponibilidad?q=producto-que-no-existe");

        Assert.Contains("No se encontraron productos", documento.QuerySelector("#sin-resultados")!.TextContent);
        Assert.Equal("0", Navegador.ValorIndicador(documento, "R04-1"));
    }

    [Fact]
    public async Task HU07_ElBuscadorDeLaBarraSuperiorLlevaALaDisponibilidad()
    {
        var almacen = await AlmacenAsync();
        await ProductoAsync("BUS-1", "Producto del buscador", minimo: 0, stock: 3, almacen);
        using var consulta = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Consulta);

        var (_, panel) = await consulta.PaginaAsync("/");
        var formulario = panel.QuerySelector("#encabezado form#buscador-superior")!;
        var (_, resultado) = await consulta.PaginaAsync($"{formulario.GetAttribute("action")}?q=buscador");

        Assert.Equal("get", formulario.GetAttribute("method"));
        Assert.Equal("/Reportes/Disponibilidad", formulario.GetAttribute("action"));
        Assert.NotNull(resultado.QuerySelector("tr[data-producto='BUS-1']"));
        Assert.Equal("buscador", resultado.QuerySelector("#buscador-superior-q")!.GetAttribute("value"));
    }

    // ================================================================== RNF11 y permisos

    [Theory]
    [InlineData(UsuariosPrueba.Administrador, "/Reportes/BajoMinimo")]
    [InlineData(UsuariosPrueba.JefeAlmacen, "/Reportes/BajoMinimo")]
    [InlineData(UsuariosPrueba.Compras, "/Reportes/BajoMinimo")]
    [InlineData(UsuariosPrueba.Gerencia, "/Reportes/BajoMinimo")]
    [InlineData(UsuariosPrueba.Administrador, "/Reportes/Vencimientos")]
    [InlineData(UsuariosPrueba.JefeAlmacen, "/Reportes/Vencimientos")]
    [InlineData(UsuariosPrueba.Compras, "/Reportes/Vencimientos")]
    [InlineData(UsuariosPrueba.Ventas, "/Reportes/Vencimientos")]
    [InlineData(UsuariosPrueba.Gerencia, "/Reportes/Vencimientos")]
    [InlineData(UsuariosPrueba.Ventas, "/Reportes/Disponibilidad?q=a")]
    [InlineData(UsuariosPrueba.Consulta, "/Reportes/Disponibilidad")]
    [InlineData(UsuariosPrueba.JefeAlmacen, "/Reportes/Disponibilidad?q=a")]
    public async Task RNF11_LosReportesOperativosMuestranIndicadoresAntesDeFiltrosYContenido(string usuario, string url)
    {
        using var navegador = await Navegador.ConSesionAsync(bd, usuario);

        var (respuesta, documento) = await navegador.PaginaAsync(url);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Navegador.VerificarOrdenIndicadores(documento);
        Assert.NotEmpty(documento.QuerySelectorAll("#indicadores [data-indicador]"));
    }

    [Theory]
    [InlineData(UsuariosPrueba.Ventas, "/Reportes/BajoMinimo")]
    [InlineData(UsuariosPrueba.Consulta, "/Reportes/BajoMinimo")]
    [InlineData(UsuariosPrueba.Consulta, "/Reportes/Vencimientos")]
    public async Task UnPerfilSinElReporteRecibe403(string usuario, string url)
    {
        using var navegador = await Navegador.ConSesionAsync(bd, usuario);

        Assert.Equal(HttpStatusCode.Forbidden, (await navegador.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task CadaConsultaDeReporteQuedaRegistradaConSuDuracion()
    {
        using var ventas = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Ventas);
        var inicio = DateTime.Now.AddSeconds(-1);

        await ventas.GetAsync("/Reportes/Disponibilidad?q=xyz");
        await ventas.GetAsync("/Reportes/Vencimientos");

        await using var db = bd.CrearContexto();
        var consultas = await db.ConsultasReporte.Where(c => c.FechaHora >= inicio).ToListAsync();
        Assert.Contains(consultas, c => c.CodigoReporte == "R04" && c.Filtros!.Contains("xyz") && c.DuracionMs >= 0);
        Assert.Contains(consultas, c => c.CodigoReporte == "R03");
    }
}
