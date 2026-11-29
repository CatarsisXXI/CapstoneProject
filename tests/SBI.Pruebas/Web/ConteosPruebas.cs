using System.Net;
using Microsoft.EntityFrameworkCore;
using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Conteos;
using SBI.Pruebas.Infraestructura;

namespace SBI.Pruebas.Web;

/// <summary>Conteo físico ciego (HU14, DD27), reporte R05 de exactitud y reporte R07 de auditoría, probados desde la web.</summary>
[Collection(ColeccionBaseDatos.Nombre)]
[Trait(TiposPrueba.Clave, TiposPrueba.Funcional)]
public class ConteosPruebas(BaseDatosPrueba bd) : IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        await bd.LimpiarDatosOperativosAsync();
        await UsuariosPrueba.AsegurarAsync(bd);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static DateOnly Hoy => DateOnly.FromDateTime(DateTime.Today);

    /// <summary>Almacén con dos lotes de un producto: «L-A» y «L-B» con el stock indicado.</summary>
    private async Task<(Almacen Almacen, Lote A, Lote B)> AlmacenConLotesAsync(decimal stockA = 100, decimal stockB = 50)
    {
        await using var db = bd.CrearContexto();
        var datos = new DatosPrueba(db);
        var (categoria, unidad) = await datos.CatalogosAsync();
        var producto = await datos.ProductoAsync(categoria, unidad);
        var almacen = await datos.AlmacenAsync();
        var a = await datos.LoteAsync(producto, almacen, stockA, Hoy.AddYears(1));
        var b = await datos.LoteAsync(producto, almacen, stockB, Hoy.AddYears(2));
        a.NumeroLote = "L-A";
        b.NumeroLote = "L-B";
        await db.SaveChangesAsync();
        return (almacen, a, b);
    }

    private static async Task<int> AbrirAsync(Navegador navegador, int idAlmacen, DateOnly fecha)
    {
        var respuesta = await navegador.EnviarAsync("/Conteos", "/Conteos/Abrir", new Dictionary<string, string>
        {
            ["idAlmacen"] = idAlmacen.ToString(), ["fechaConteo"] = fecha.ToString("yyyy-MM-dd"), ["observacion"] = "Conteo de prueba"
        });
        Assert.StartsWith("/Conteos/Registrar/", respuesta.Ruta());
        return int.Parse(respuesta.Ruta().Split('/')[^1]);
    }

    private static async Task<Formulario> FormularioConteoAsync(Navegador navegador, int id) =>
        await navegador.FormularioAsync($"/Conteos/Registrar/{id}", "#formulario-conteo");

    private async Task<Dictionary<string, int>> DetallesAsync(int idConteo)
    {
        await using var db = bd.CrearContexto();
        return await db.ConteoDetalles.Where(d => d.IdConteo == idConteo).Select(d => new { d.Lote!.NumeroLote, d.Id })
            .ToDictionaryAsync(d => d.NumeroLote, d => d.Id);
    }

    private static string Mensaje(AngleSharp.Dom.IDocument documento) =>
        string.Join(" ", documento.QuerySelectorAll(".mensaje").Select(m => m.TextContent.Trim()));

    // ================================================================== HU14

    [Fact]
    public async Task HU14_CA1_LasCantidadesContadasSeGuardanConLaFechaDelConteoYElRegistroEsCiego()
    {
        var (almacen, _, _) = await AlmacenConLotesAsync(stockA: 4321, stockB: 50);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        var fecha = Hoy.AddDays(-2);

        var id = await AbrirAsync(jefe, almacen.Id, fecha);
        var (_, pagina) = await jefe.PaginaAsync($"/Conteos/Registrar/{id}");
        var detalles = await DetallesAsync(id);
        await (await FormularioConteoAsync(jefe, id))
            .Con(ConteoServicio.CampoCantidad(detalles["L-A"]), "4300").Con(ConteoServicio.CampoCantidad(detalles["L-B"]), "50").EnviarAsync();

        // Conteo ciego (DD27): el stock del sistema no aparece en la pantalla de registro.
        Assert.NotNull(pagina.QuerySelector("#aviso-ciego"));
        Assert.DoesNotContain("4,321", pagina.QuerySelector("#tabla-conteo")!.TextContent);
        Assert.DoesNotContain(pagina.QuerySelectorAll("#tabla-conteo input"), i => i.GetAttribute("value") is "4321" or "50");
        await using var db = bd.CrearContexto();
        var conteo = await db.Conteos.Include(c => c.Detalles).SingleAsync(c => c.Id == id);
        Assert.Equal(fecha, conteo.FechaConteo);
        Assert.Equal(EstadoConteo.Abierto, conteo.Estado);
        Assert.Equal(4300, conteo.Detalles.Single(d => d.Id == detalles["L-A"]).CantidadContada);
        Assert.Equal(4321, conteo.Detalles.Single(d => d.Id == detalles["L-A"]).StockSistema);
    }

    [Fact]
    public async Task HU14_CA1_ElGuardadoParcialConservaElAvanceYNoSePuedeCerrarConLotesSinContar()
    {
        var (almacen, _, _) = await AlmacenConLotesAsync();
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        var id = await AbrirAsync(jefe, almacen.Id, Hoy);
        var detalles = await DetallesAsync(id);

        var parcial = await (await FormularioConteoAsync(jefe, id)).Con(ConteoServicio.CampoCantidad(detalles["L-A"]), "98").EnviarAsync();
        var cerrar = await (await FormularioConteoAsync(jefe, id)).Con("cerrar", "true").EnviarAsync();

        var documento = await Navegador.DocumentoAsync(parcial);
        Assert.Contains("Faltan 1 lote(s)", Mensaje(documento));
        Assert.Contains("1 de 2", documento.QuerySelector("#avance-conteo")!.TextContent);
        Assert.Equal("98", documento.QuerySelector($"#cantidad-{detalles["L-A"]}")!.GetAttribute("value"));
        Assert.Contains("Faltan 1 lote(s) por contar", Mensaje(await Navegador.DocumentoAsync(cerrar)));
        await using var db = bd.CrearContexto();
        Assert.Equal(EstadoConteo.Abierto, (await db.Conteos.SingleAsync(c => c.Id == id)).Estado);
    }

    [Fact]
    public async Task HU14_UnaCantidadNegativaSeRechazaJuntoAlLote()
    {
        var (almacen, _, _) = await AlmacenConLotesAsync();
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        var id = await AbrirAsync(jefe, almacen.Id, Hoy);
        var detalles = await DetallesAsync(id);

        var respuesta = await (await FormularioConteoAsync(jefe, id)).Con(ConteoServicio.CampoCantidad(detalles["L-B"]), "-4").EnviarAsync();

        var documento = await Navegador.DocumentoAsync(respuesta);
        var celda = documento.QuerySelector($"#cantidad-{detalles["L-B"]}")!.ParentElement!;
        Assert.Contains("no puede ser negativa", celda.QuerySelector(".campo-error")!.TextContent);
        Assert.Equal("-4", documento.QuerySelector($"#cantidad-{detalles["L-B"]}")!.GetAttribute("value"));
        await using var db = bd.CrearContexto();
        Assert.All(await db.ConteoDetalles.Where(d => d.IdConteo == id).ToListAsync(), d => Assert.Null(d.CantidadContada));
    }

    [Fact]
    public async Task HU14_CA2_AlCerrarSeVeLaDiferenciaDeCadaLoteYLaExactitudSinCambiarElStock()
    {
        var (almacen, a, b) = await AlmacenConLotesAsync(stockA: 100, stockB: 50);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        var id = await AbrirAsync(jefe, almacen.Id, Hoy);
        var detalles = await DetallesAsync(id);

        var cierre = await (await FormularioConteoAsync(jefe, id))
            .Con(ConteoServicio.CampoCantidad(detalles["L-A"]), "90").Con(ConteoServicio.CampoCantidad(detalles["L-B"]), "52")
            .Con(ConteoServicio.CampoObservacion(detalles["L-A"]), "Faltan dos cajas").Con("cerrar", "true").EnviarAsync();
        var (_, r05) = await jefe.PaginaAsync($"/Reportes/Conteos?conteo={id}");

        // Exactitud = [1 − (10 + 2) / (90 + 52)] × 100 = 91,55 %.
        Assert.Contains("Exactitud: 91.55 %", Mensaje(await Navegador.DocumentoAsync(cierre)));
        Assert.Equal("91.55 %", Navegador.ValorIndicador(r05, "R05-1"));
        Assert.Equal("2", Navegador.ValorIndicador(r05, "R05-2"));
        Assert.Equal("2", Navegador.ValorIndicador(r05, "R05-3"));
        Assert.Equal("12", Navegador.ValorIndicador(r05, "R05-4"));
        var filas = r05.QuerySelectorAll("#tabla-diferencias tr[data-lote]").ToList();
        Assert.Equal(["L-A", "L-B"], filas.Select(f => f.GetAttribute("data-lote")));
        Assert.Equal("-10", filas[0].QuerySelectorAll("td")[4].TextContent.Trim());
        Assert.Equal("+2", filas[1].QuerySelectorAll("td")[4].TextContent.Trim());
        Assert.Contains("Faltan dos cajas", filas[0].TextContent);
        await using var db = bd.CrearContexto();
        Assert.Equal(EstadoConteo.Cerrado, (await db.Conteos.SingleAsync(c => c.Id == id)).Estado);
        Assert.Equal(2, await db.HechosConteo.CountAsync(h => h.IdConteo == id));
        Assert.Equal(100, (await db.Stocks.SingleAsync(s => s.IdLote == a.Id)).Cantidad);
        Assert.Equal(50, (await db.Stocks.SingleAsync(s => s.IdLote == b.Id)).Cantidad);
        var (_, panel) = await jefe.PaginaAsync("/");
        Assert.Equal("91.55 %", Navegador.ValorIndicador(panel, "I08"));
    }

    [Fact]
    public async Task HU14_CA3_UnConteoDeUnaFechaAnteriorNoSobrescribeLosPreviosYUnoCerradoNoSeModifica()
    {
        var (almacen, _, _) = await AlmacenConLotesAsync(stockA: 10, stockB: 10);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        var reciente = await AbrirAsync(jefe, almacen.Id, Hoy);
        var detallesReciente = await DetallesAsync(reciente);
        await (await FormularioConteoAsync(jefe, reciente)).Con(ConteoServicio.CampoCantidad(detallesReciente["L-A"]), "10")
            .Con(ConteoServicio.CampoCantidad(detallesReciente["L-B"]), "10").Con("cerrar", "true").EnviarAsync();

        var anterior = await AbrirAsync(jefe, almacen.Id, Hoy.AddDays(-30));
        var detallesAnterior = await DetallesAsync(anterior);
        await (await FormularioConteoAsync(jefe, anterior)).Con(ConteoServicio.CampoCantidad(detallesAnterior["L-A"]), "5")
            .Con(ConteoServicio.CampoCantidad(detallesAnterior["L-B"]), "10").Con("cerrar", "true").EnviarAsync();
        var modificar = await jefe.EnviarListaAsync($"/Conteos", $"/Conteos/Registrar/{reciente}",
            [new(ConteoServicio.CampoCantidad(detallesReciente["L-A"]), "1"), new("cerrar", "false")]);
        var descartar = await jefe.EnviarAsync("/Conteos", $"/Conteos/Descartar/{reciente}");
        var (_, r05) = await jefe.PaginaAsync("/Reportes/Conteos");

        Assert.Contains("está cerrado", Mensaje(await Navegador.DocumentoAsync(modificar)));
        Assert.Contains("no se puede eliminar", Mensaje(await Navegador.DocumentoAsync(descartar)));
        var historial = r05.QuerySelectorAll("#tabla-historial-conteos tr[data-conteo]").Select(f => f.GetAttribute("data-conteo")).ToList();
        Assert.Equal([reciente.ToString(), anterior.ToString()], historial);
        Assert.Equal("100.00 %", r05.QuerySelector($"tr[data-conteo='{reciente}']")!.QuerySelectorAll("td")[4].TextContent.Trim());
        Assert.Equal("66.67 %", r05.QuerySelector($"tr[data-conteo='{anterior}']")!.QuerySelectorAll("td")[4].TextContent.Trim());
        await using var db = bd.CrearContexto();
        Assert.Equal(10, (await db.ConteoDetalles.SingleAsync(d => d.Id == detallesReciente["L-A"])).CantidadContada);
        Assert.Equal(2, await db.Conteos.CountAsync(c => c.IdAlmacen == almacen.Id && c.Estado == EstadoConteo.Cerrado));
        // I08 sigue mostrando el conteo de fecha más reciente, aunque el anterior se haya cerrado después.
        var (_, panel) = await jefe.PaginaAsync("/");
        Assert.Equal("100.00 %", Navegador.ValorIndicador(panel, "I08"));
    }

    [Fact]
    public async Task HU14_UnConteoAbiertoSePuedeDescartarYNoSeAbreUnoEnUnAlmacenSinStock()
    {
        var (almacen, _, _) = await AlmacenConLotesAsync();
        Almacen vacio;
        await using (var db0 = bd.CrearContexto())
        {
            vacio = await new DatosPrueba(db0).AlmacenAsync();
        }

        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        var id = await AbrirAsync(jefe, almacen.Id, Hoy);
        var descartar = await jefe.EnviarAsync("/Conteos", $"/Conteos/Descartar/{id}");
        var sinStock = await jefe.EnviarAsync("/Conteos", "/Conteos/Abrir", new Dictionary<string, string>
        {
            ["idAlmacen"] = vacio.Id.ToString(), ["fechaConteo"] = Hoy.ToString("yyyy-MM-dd")
        });
        var futuro = await jefe.EnviarAsync("/Conteos", "/Conteos/Abrir", new Dictionary<string, string>
        {
            ["idAlmacen"] = almacen.Id.ToString(), ["fechaConteo"] = Hoy.AddDays(1).ToString("yyyy-MM-dd")
        });

        Assert.Contains("Se descartó", Mensaje(await Navegador.DocumentoAsync(descartar)));
        Assert.Contains("no tiene lotes con stock", Mensaje(await Navegador.DocumentoAsync(sinStock)));
        Assert.Contains("posterior a hoy", Mensaje(await Navegador.DocumentoAsync(futuro)));
        await using var db = bd.CrearContexto();
        Assert.False(await db.Conteos.AnyAsync());
    }

    [Theory]
    [InlineData(UsuariosPrueba.Compras, "GET", "/Conteos")]
    [InlineData(UsuariosPrueba.Ventas, "GET", "/Conteos")]
    [InlineData(UsuariosPrueba.Consulta, "GET", "/Conteos")]
    [InlineData(UsuariosPrueba.Gerencia, "GET", "/Conteos/Registrar/{id}")]
    [InlineData(UsuariosPrueba.Gerencia, "POST", "/Conteos/Abrir")]
    [InlineData(UsuariosPrueba.Gerencia, "POST", "/Conteos/Descartar/{id}")]
    [InlineData(UsuariosPrueba.Compras, "GET", "/Reportes/Conteos")]
    [InlineData(UsuariosPrueba.Ventas, "GET", "/Reportes/Conteos")]
    [InlineData(UsuariosPrueba.JefeAlmacen, "GET", "/Reportes/Auditoria")]
    [InlineData(UsuariosPrueba.Compras, "GET", "/Reportes/Auditoria")]
    [InlineData(UsuariosPrueba.Consulta, "GET", "/Reportes/Auditoria")]
    public async Task UnPerfilSinPermisoRecibe403EnConteosYAuditoria(string usuario, string metodo, string plantilla)
    {
        var (almacen, _, _) = await AlmacenConLotesAsync();
        int id;
        using (var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen))
        {
            id = await AbrirAsync(jefe, almacen.Id, Hoy);
        }

        using var navegador = await Navegador.ConSesionAsync(bd, usuario);
        var url = plantilla.Replace("{id}", id.ToString());
        var respuesta = metodo == "GET"
            ? await navegador.GetAsync(url)
            : await navegador.EnviarAsync("/", url, new Dictionary<string, string> { ["idAlmacen"] = almacen.Id.ToString(), ["fechaConteo"] = Hoy.ToString("yyyy-MM-dd") });

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task LaGerenciaConsultaLosConteosSinPoderRegistrarNiCerrar()
    {
        var (almacen, _, _) = await AlmacenConLotesAsync();
        using (var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen))
        {
            await AbrirAsync(jefe, almacen.Id, Hoy);
        }

        using var gerencia = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Gerencia);
        var (respuesta, documento) = await gerencia.PaginaAsync("/Conteos");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Null(documento.QuerySelector("#abrir-conteo"));
        Assert.Single(documento.QuerySelectorAll("#tabla-conteos tr[data-conteo]"));
        Assert.DoesNotContain("Registrar", documento.QuerySelector("#tabla-conteos")!.TextContent);
    }

    [Fact]
    public async Task R05_SinConteosCerradosIndicaQueNoHayDatos()
    {
        using var gerencia = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Gerencia);

        var (_, documento) = await gerencia.PaginaAsync("/Reportes/Conteos");

        Assert.Equal("Sin datos", Navegador.ValorIndicador(documento, "R05-1"));
        Assert.NotNull(documento.QuerySelector("#sin-conteos"));
    }

    // ================================================================== R07

    [Fact]
    public async Task R07_MuestraQuienCambioQueYCuandoYFiltraPorDatoYAccion()
    {
        int id;
        await using (var db = bd.CrearContexto())
        {
            var (categoria, unidad) = await new DatosPrueba(db).CatalogosAsync();
            id = (await new DatosPrueba(db).ProductoAsync(categoria, unidad, minimo: 3)).Id;
        }

        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        await (await jefe.FormularioAsync($"/Productos/Editar/{id}")).Con("StockMinimo", "8").EnviarAsync();
        using var gerencia = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Gerencia);
        var hoy = Hoy.ToString("yyyy-MM-dd");

        var (_, documento) = await gerencia.PaginaAsync($"/Reportes/Auditoria?entidad=producto&accion=Modificar&desde={hoy}&hasta={hoy}");

        var fila = documento.QuerySelector($"#tabla-auditoria tr[data-registro='{id}']")!;
        var cambios = fila.QuerySelector("td.cambios")!.TextContent;
        Assert.Contains(UsuariosPrueba.JefeAlmacen, fila.TextContent);
        Assert.Contains("StockMinimo: 3", cambios);
        Assert.Contains("→ 8", cambios);
        Assert.All(documento.QuerySelectorAll("#tabla-auditoria tr[data-auditoria]"), f =>
        {
            Assert.Equal("producto", f.GetAttribute("data-entidad"));
            Assert.Equal("Modificar", f.GetAttribute("data-accion"));
        });
        Assert.NotEqual("0", Navegador.ValorIndicador(documento, "R07-1"));
    }

    [Theory]
    [InlineData(UsuariosPrueba.Administrador, "/Reportes/Conteos")]
    [InlineData(UsuariosPrueba.JefeAlmacen, "/Reportes/Conteos")]
    [InlineData(UsuariosPrueba.Gerencia, "/Reportes/Conteos")]
    [InlineData(UsuariosPrueba.Administrador, "/Reportes/Auditoria")]
    [InlineData(UsuariosPrueba.Gerencia, "/Reportes/Auditoria")]
    public async Task RNF11_R05YR07MuestranIndicadoresAntesDeFiltrosYContenido(string usuario, string url)
    {
        using var navegador = await Navegador.ConSesionAsync(bd, usuario);

        var (respuesta, documento) = await navegador.PaginaAsync(url);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Navegador.VerificarOrdenIndicadores(documento);
        Assert.NotEmpty(documento.QuerySelectorAll("#indicadores [data-indicador]"));
    }
}
