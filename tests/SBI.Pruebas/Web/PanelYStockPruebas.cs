using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SBI.Dominio.Entidades;
using SBI.Infraestructura.Cargas;
using SBI.Pruebas.Cargas;
using SBI.Pruebas.Infraestructura;
using SBI.Web.Modelos;

namespace SBI.Pruebas.Web;

/// <summary>Panel (HU01), stock consolidado R01 con filtros (HU11), orden de los indicadores (RNF11) y costos por permiso.</summary>
[Collection(ColeccionBaseDatos.Nombre)]
[Trait(TiposPrueba.Clave, TiposPrueba.Funcional)]
public class PanelYStockPruebas(BaseDatosPrueba bd) : IAsyncLifetime
{
    private int idCategoriaFarmacos;
    private int idCategoriaSinClasificar;
    private DateTime fechaCarga;

    public async Task InitializeAsync()
    {
        await bd.LimpiarDatosOperativosAsync();
        await UsuariosPrueba.AsegurarAsync(bd);

        // 6 productos: 1 a 4 en «Farmacos» con stock; 5 sin lotes ni movimientos; 6 en «Sin clasificar», bajo mínimo.
        var fuente = FuenteFalsa.Basica(4);
        fuente.Producto(5, nombre: "PRODUCTO SIN MOVIMIENTOS");
        fuente.Producto(6, nombre: "PRODUCTO BAJO MINIMO", minimo: "100", categoria: "TIPO-1");
        fuente.Lote(106, 6, "L006");
        fuente.Stock(106, 1, 10);
        await using var db = bd.CrearContexto();
        var resumen = await new CargaServicio(db, NullLogger<CargaServicio>.Instance).EjecutarAsync(fuente, new OpcionesCarga(false));
        Assert.Equal(SBI.Dominio.Enumeraciones.EstadoCarga.Completada, resumen.Estado);
        idCategoriaFarmacos = await db.Categorias.Where(c => c.Nombre == "Farmacos").Select(c => c.Id).SingleAsync();
        idCategoriaSinClasificar = await db.Categorias.Where(c => c.Nombre == "Sin clasificar").Select(c => c.Id).SingleAsync();
        fechaCarga = (await db.Cargas.AsNoTracking().SingleAsync(c => c.Id == resumen.IdCarga)).FechaFin!.Value;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task HU01_CA1_ElTableroMuestraLosProductosConStockCategoriaYUnidad()
    {
        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var (respuesta, documento) = await navegador.PaginaAsync("/Reportes/Stock?orden=nombre");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var fila = documento.QuerySelector("tr[data-producto='COD002']")!;
        var celdas = fila.QuerySelectorAll("td").Select(c => c.TextContent.Trim()).ToList();
        Assert.Contains("PRODUCTO 2", celdas[0]);
        Assert.Equal("Farmacos", celdas[1]);
        Assert.Contains("20", celdas[3]);
        Assert.Contains("UND", celdas[3]);
        Assert.Equal(6, documento.QuerySelectorAll("#tabla-stock tbody tr[data-producto]").Length);
    }

    [Fact]
    public async Task HU01_CA2_ElEncabezadoMuestraLaFechaYHoraDeLaUltimaActualizacion()
    {
        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Consulta);

        foreach (var url in new[] { "/", "/Reportes/Stock" })
        {
            var (_, documento) = await navegador.PaginaAsync(url);
            Assert.Contains(Formatos.FechaHora(fechaCarga), documento.QuerySelector("#fecha-actualizacion")!.TextContent);
        }
    }

    [Fact]
    public async Task HU01_CA3_UnProductoSinMovimientosApareceConSuStock()
    {
        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var (_, documento) = await navegador.PaginaAsync("/Reportes/Stock?q=SIN%20MOVIMIENTOS");

        var fila = documento.QuerySelector("tr[data-producto='COD005']")!;
        Assert.Contains("PRODUCTO SIN MOVIMIENTOS", fila.TextContent);
        Assert.Equal("0", fila.QuerySelectorAll("td")[3].ChildNodes[0].TextContent.Trim());
        Assert.Contains("Sin stock", fila.TextContent);
    }

    [Fact]
    public async Task HU01_ElPanelMuestraLosIndicadoresDelInventario()
    {
        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var (_, documento) = await navegador.PaginaAsync("/");

        Assert.Equal("6", Navegador.ValorIndicador(documento, "I01"));
        Assert.Equal("110", Navegador.ValorIndicador(documento, "I02"));
        Assert.Equal("S/ 275.00", Navegador.ValorIndicador(documento, "I03"));
        Assert.Equal("1", Navegador.ValorIndicador(documento, "I04"));
        Assert.Equal("1", Navegador.ValorIndicador(documento, "I05"));
        Assert.Equal("Sin datos", Navegador.ValorIndicador(documento, "I08"));
        Assert.NotNull(documento.QuerySelector("canvas#grafico-categorias"));
        Assert.NotNull(documento.QuerySelector("canvas#grafico-vencimientos"));
    }

    [Fact]
    public async Task HU11_CA1_AlFiltrarPorCategoriaSeRecalculanIndicadoresYListados()
    {
        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var (_, panel) = await navegador.PaginaAsync($"/?categoria={idCategoriaFarmacos}");
        var (_, stock) = await navegador.PaginaAsync($"/Reportes/Stock?categoria={idCategoriaFarmacos}");

        Assert.Equal("5", Navegador.ValorIndicador(panel, "I01"));
        Assert.Equal("100", Navegador.ValorIndicador(panel, "I02"));
        Assert.Equal("5", Navegador.ValorIndicador(stock, "R01-1"));
        Assert.Equal(5, stock.QuerySelectorAll("#tabla-stock tbody tr[data-producto]").Length);
        Assert.All(stock.QuerySelectorAll("#tabla-stock tbody tr[data-producto]"), f => Assert.Equal("Farmacos", f.QuerySelectorAll("td")[1].TextContent.Trim()));
    }

    [Fact]
    public async Task HU11_CA2_LosFiltrosCombinadosSeAplicanALaVez()
    {
        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var (_, documento) = await navegador.PaginaAsync($"/Reportes/Stock?categoria={idCategoriaFarmacos}&estado=Sin%20stock");
        var (_, otro) = await navegador.PaginaAsync($"/Reportes/Stock?categoria={idCategoriaSinClasificar}&estado=Bajo%20m%C3%ADnimo&q=MINIMO");

        var filas = documento.QuerySelectorAll("#tabla-stock tbody tr[data-producto]");
        Assert.Single(filas);
        Assert.Equal("COD005", filas[0].GetAttribute("data-producto"));
        Assert.Equal("COD006", otro.QuerySelectorAll("#tabla-stock tbody tr[data-producto]").Single().GetAttribute("data-producto"));
    }

    [Fact]
    public async Task HU11_CA3_LimpiarFiltrosVuelveALaInformacionCompleta()
    {
        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        var (_, filtrado) = await navegador.PaginaAsync($"/Reportes/Stock?categoria={idCategoriaFarmacos}&estado=Normal");

        var limpiar = filtrado.QuerySelector("#limpiar-filtros")!.GetAttribute("href")!;
        var (_, completo) = await navegador.PaginaAsync(limpiar);

        Assert.Equal("/Reportes/Stock", limpiar);
        Assert.Equal(6, completo.QuerySelectorAll("#tabla-stock tbody tr[data-producto]").Length);
        Assert.Equal("6", Navegador.ValorIndicador(completo, "R01-1"));
        Assert.Null(completo.QuerySelector("#limpiar-filtros"));
    }

    [Fact]
    public async Task HU11_ElPeriodoSeFiltraPorLaFechaDeCorte()
    {
        await using (var db = bd.CrearContexto())
        {
            var stock = await db.Stocks.FirstAsync(s => s.Lote!.IdOrigen == "101");
            stock.Cantidad = 999;
            await db.SaveChangesAsync();
        }

        await using var verificacion = bd.CrearContexto();
        var idCorte = await verificacion.Cortes.MaxAsync(c => c.IdCorte);
        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        var (_, vigente) = await navegador.PaginaAsync("/Reportes/Stock?q=COD001");
        var (_, enCorte) = await navegador.PaginaAsync($"/Reportes/Stock?q=COD001&corte={idCorte}");

        Assert.Contains("999", vigente.QuerySelector("tr[data-producto='COD001']")!.TextContent);
        Assert.Contains("10", enCorte.QuerySelector("tr[data-producto='COD001']")!.QuerySelectorAll("td")[3].TextContent);
        Assert.DoesNotContain("999", enCorte.QuerySelector("tr[data-producto='COD001']")!.TextContent);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Reportes/Stock")]
    [InlineData("/Reportes/Cargas")]
    public async Task RNF11_LosIndicadoresVanAntesDeLosFiltrosYDelContenido(string url)
    {
        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Administrador);

        var (respuesta, documento) = await navegador.PaginaAsync(url);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Navegador.VerificarOrdenIndicadores(documento);
        Assert.NotEmpty(documento.QuerySelectorAll("#indicadores [data-indicador]"));
    }

    [Fact]
    public async Task RNF11_ElDetalleDeUnProductoTambienTieneLosIndicadoresArriba()
    {
        await using var db = bd.CrearContexto();
        var id = await db.Productos.Where(p => p.Codigo == "COD003").Select(p => p.Id).SingleAsync();
        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Compras);

        var (_, documento) = await navegador.PaginaAsync($"/Reportes/Stock/Producto/{id}");

        Navegador.VerificarOrdenIndicadores(documento);
        Assert.Single(documento.QuerySelectorAll("#tabla-lotes tbody tr"));
        Assert.Contains("S/", documento.QuerySelector("#tabla-lotes")!.TextContent);
    }

    [Fact]
    public async Task HU20_CA4_SinElPermisoVerCostosNoSeMuestranValoresEnSoles()
    {
        await using var db = bd.CrearContexto();
        var id = await db.Productos.Where(p => p.Codigo == "COD003").Select(p => p.Id).SingleAsync();
        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Ventas);

        foreach (var url in new[] { "/", "/Reportes/Stock", "/Reportes/Stock?orden=valor", $"/Reportes/Stock/Producto/{id}" })
        {
            var (_, documento) = await navegador.PaginaAsync(url);
            Assert.DoesNotContain("S/", documento.QuerySelector("#indicadores")!.TextContent);
            Assert.DoesNotContain("S/", documento.QuerySelector("#contenido")!.TextContent);
            Assert.Null(Navegador.ValorIndicador(documento, "I03"));
        }
    }

    [Fact]
    public async Task CadaConsultaDeUnReporteQuedaRegistrada()
    {
        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        await using var antes = bd.CrearContexto();
        var cantidad = await antes.ConsultasReporte.CountAsync(c => c.CodigoReporte == "R01");

        await navegador.GetAsync($"/Reportes/Stock?categoria={idCategoriaFarmacos}");

        await using var db = bd.CrearContexto();
        var ultima = await db.ConsultasReporte.Where(c => c.CodigoReporte == "R01").OrderByDescending(c => c.Id).FirstAsync();
        Assert.Equal(cantidad + 1, await db.ConsultasReporte.CountAsync(c => c.CodigoReporte == "R01"));
        Assert.Equal(5, ultima.Filas);
        Assert.Contains($"categoria={idCategoriaFarmacos}", ultima.Filtros);
        Assert.NotNull(ultima.IdUsuario);
    }

    [Fact]
    public async Task RNF05_ElPanelTambienRegistraSuTiempoDeCargaConLaVistaIncluida()
    {
        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Gerencia);
        var inicio = DateTime.Now.AddSeconds(-1);

        await navegador.GetAsync($"/?categoria={idCategoriaFarmacos}");
        await navegador.GetAsync("/Reportes/Stock");

        await using var db = bd.CrearContexto();
        var panel = await db.ConsultasReporte.Where(c => c.CodigoReporte == SBI.Dominio.Reportes.CatalogoReportes.CodigoPanel && c.FechaHora >= inicio)
            .OrderByDescending(c => c.Id).FirstAsync();
        Assert.Equal(5, panel.Filas);
        Assert.Contains($"categoria={idCategoriaFarmacos}", panel.Filtros);
        Assert.InRange(panel.DuracionMs, 0, 10_000);
        Assert.True(await db.ConsultasReporte.AnyAsync(c => c.CodigoReporte == "R01" && c.FechaHora >= inicio && c.DuracionMs < 10_000));
    }

    [Fact]
    public async Task ElOrdenSoloAdmiteColumnasDeLaListaBlanca()
    {
        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var (respuesta, documento) = await navegador.PaginaAsync("/Reportes/Stock?orden=nombre;DROP%20TABLE&pagina=-5");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal(6, documento.QuerySelectorAll("#tabla-stock tbody tr[data-producto]").Length);
        Assert.Equal("COD005", documento.QuerySelectorAll("#tabla-stock tbody tr[data-producto]")[0].GetAttribute("data-producto"));
    }

    [Fact]
    public async Task HU20_CA1_ElCentroDeReportesMuestraSoloLosPermitidosAgrupadosPorTipo()
    {
        using var consulta = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Consulta);
        using var gerencia = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Gerencia);

        var (_, paraConsulta) = await consulta.PaginaAsync("/Reportes");
        var (_, paraGerencia) = await gerencia.PaginaAsync("/Reportes");

        Assert.Equal(["R01", "R04"], paraConsulta.QuerySelectorAll("[data-reporte]").Select(e => e.GetAttribute("data-reporte")!));
        Assert.Equal(["R01", "R02", "R03", "R04", "R05", "R06", "R07", "R09", "R10", "R11", "R12"],
            paraGerencia.QuerySelectorAll("[data-reporte]").Select(e => e.GetAttribute("data-reporte")!));
        Assert.Equal(["Operativo", "De control", "De administración", "De gestión"],
            paraGerencia.QuerySelectorAll("[data-tipo-reporte]").Select(e => e.GetAttribute("data-tipo-reporte")!));
    }
}

/// <summary>Auditoría automática de cambios (RNF10, DD23).</summary>
[Collection(ColeccionBaseDatos.Nombre)]
[Trait(TiposPrueba.Clave, TiposPrueba.Funcional)]
public class AuditoriaPruebas(BaseDatosPrueba bd) : IAsyncLifetime
{
    public Task InitializeAsync() => bd.LimpiarDatosOperativosAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task HU17_CA4_UnaModificacionQuedaRegistradaConValoresAnterioresYNuevos()
    {
        await using (var carga = bd.CrearContexto())
        {
            await new CargaServicio(carga, NullLogger<CargaServicio>.Instance).EjecutarAsync(FuenteFalsa.Basica(1), new OpcionesCarga(false));
        }

        await using var alcance = bd.Fabrica.Services.CreateAsyncScope();
        var db = alcance.ServiceProvider.GetRequiredService<SBI.Infraestructura.Datos.SbiDbContext>();
        var producto = await db.Productos.SingleAsync();
        producto.Nombre = "NOMBRE MODIFICADO";
        producto.StockMinimo = 12;
        await db.SaveChangesAsync();

        var registro = await db.Auditorias.Where(a => a.Entidad == "producto" && a.IdRegistro == producto.Id.ToString())
            .OrderByDescending(a => a.Id).FirstAsync();
        Assert.Equal(SBI.Dominio.Enumeraciones.AccionAuditoria.Modificar, registro.Accion);
        Assert.Contains("\"Nombre\":\"PRODUCTO 1\"", registro.ValoresAnteriores);
        Assert.Contains("\"Nombre\":\"NOMBRE MODIFICADO\"", registro.ValoresNuevos);
        Assert.Contains("\"StockMinimo\":5", registro.ValoresAnteriores);
        Assert.Contains("\"StockMinimo\":12", registro.ValoresNuevos);
        Assert.Equal("sistema", registro.NombreUsuario);
        Assert.True(registro.FechaHora > DateTime.Now.AddMinutes(-5));
    }

    [Fact]
    public async Task InsercionDesactivacionYEliminacionQuedanRegistradas()
    {
        await using var alcance = bd.Fabrica.Services.CreateAsyncScope();
        var db = alcance.ServiceProvider.GetRequiredService<SBI.Infraestructura.Datos.SbiDbContext>();
        var categoria = new Categoria { Nombre = "Categoría auditada" };
        db.Categorias.Add(categoria);
        await db.SaveChangesAsync();
        categoria.Activo = false;
        await db.SaveChangesAsync();
        db.Categorias.Remove(categoria);
        await db.SaveChangesAsync();

        var acciones = await db.Auditorias.Where(a => a.Entidad == "categoria" && a.IdRegistro == categoria.Id.ToString())
            .OrderBy(a => a.Id).Select(a => a.Accion).ToListAsync();
        Assert.Equal([SBI.Dominio.Enumeraciones.AccionAuditoria.Insertar, SBI.Dominio.Enumeraciones.AccionAuditoria.Desactivar,
            SBI.Dominio.Enumeraciones.AccionAuditoria.Eliminar], acciones);
    }
}
