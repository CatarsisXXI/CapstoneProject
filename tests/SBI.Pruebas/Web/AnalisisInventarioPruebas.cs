using System.Net;
using AngleSharp.Dom;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Dominio.Seguridad;
using SBI.Infraestructura.Seguridad;
using SBI.Pruebas.Infraestructura;
using SBI.Web.Modelos;

namespace SBI.Pruebas.Web;

/// <summary>
/// Sprint 3 desde la web: rotación R09 (HU04), sobreinventario R10 (HU05) y sugerencia de reposición R11 (HU06).
/// Cada prueba registra ventas (MSV), devoluciones (MDC), traslados (NS/NIN) y compras (MCO) como los trae latgroup.
/// Sin cargas registradas, el periodo por defecto son los 90 días que terminan hoy.
/// </summary>
[Collection(ColeccionBaseDatos.Nombre)]
[Trait(TiposPrueba.Clave, TiposPrueba.Funcional)]
public class AnalisisInventarioPruebas(BaseDatosPrueba bd) : IAsyncLifetime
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

    /// <summary>Producto con un lote (costo 1,50) que tiene <paramref name="stock"/> unidades en un almacén de aprobados.</summary>
    private async Task<Lote> ProductoAsync(string codigo, decimal stock, decimal minimo = 0, decimal? maximo = null)
    {
        var destino = await AlmacenAsync();
        await using var db = bd.CrearContexto();
        var datos = new DatosPrueba(db);
        var (categoria, unidad) = await datos.CatalogosAsync();
        var producto = await datos.ProductoAsync(categoria, unidad, minimo, maximo);
        producto.Codigo = codigo;
        producto.Nombre = $"Producto {codigo}";
        await db.SaveChangesAsync();
        return await datos.LoteAsync(producto, destino, stock, Hoy.AddYears(2));
    }

    /// <summary>Movimiento agregado por día como lo trae latgroup: tipo y código de transacción.</summary>
    private async Task MovimientoAsync(Lote lote, TipoMovimiento tipo, string documento, decimal cantidad, int haceDias, Almacen? en = null)
    {
        await using var db = bd.CrearContexto();
        db.Movimientos.Add(new Movimiento
        {
            FechaHora = Hoy.AddDays(-haceDias).ToDateTime(new TimeOnly(10, 0)),
            IdLote = lote.Id,
            IdAlmacen = (en ?? await AlmacenAsync()).Id,
            Tipo = tipo,
            Cantidad = cantidad,
            DocumentoReferencia = documento,
            Origen = OrigenDato.Latgroup,
            IdOrigen = Guid.NewGuid().ToString("N")
        });
        await db.SaveChangesAsync();
    }

    private Task VentaAsync(Lote lote, decimal cantidad, int haceDias = 5) => MovimientoAsync(lote, TipoMovimiento.Salida, "MSV", cantidad, haceDias);

    private static IHtmlCollection<IElement> Celdas(IDocument documento, string tabla, string codigo) =>
        documento.QuerySelector($"#{tabla} tr[data-producto='{codigo}']")?.QuerySelectorAll("td")
        ?? throw new Xunit.Sdk.XunitException($"No aparece {codigo} en {tabla}.");

    private static string Texto(IElement celda) => celda.TextContent.Trim();

    private static string[] Codigos(IDocument documento, string tabla) =>
        documento.QuerySelectorAll($"#{tabla} tr[data-producto]").Select(e => e.GetAttribute("data-producto")!).ToArray();

    /// <summary>Da un permiso de reporte al perfil Responsable de Ventas (que no ve costos) mientras dura la prueba.</summary>
    private async Task<IAsyncDisposable> PermisoTemporalAVentasAsync(string permiso)
    {
        await using (var db = bd.CrearContexto())
        {
            var rol = await db.Roles.SingleAsync(r => r.Name == Perfiles.ResponsableVentas);
            db.RoleClaims.Add(new() { RoleId = rol.Id, ClaimType = Permisos.TipoClaim, ClaimValue = permiso });
            await db.SaveChangesAsync();
        }

        bd.Fabrica.Services.GetRequiredService<IPermisoServicio>().Invalidar();
        return new Restaurar(async () =>
        {
            await using var db = bd.CrearContexto();
            await db.RoleClaims.Where(c => c.ClaimType == Permisos.TipoClaim && c.ClaimValue == permiso
                                           && db.Roles.Any(r => r.Id == c.RoleId && r.Name == Perfiles.ResponsableVentas)).ExecuteDeleteAsync();
            bd.Fabrica.Services.GetRequiredService<IPermisoServicio>().Invalidar();
        });
    }

    private sealed class Restaurar(Func<Task> accion) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync() => await accion();
    }

    // ================================================================== HU04 · rotación (R09)

    [Fact]
    public async Task HU04_CA1_ConVentasEnElPeriodoSeVeElConsumoElConsumoDiarioYLosDiasDeInventario()
    {
        var lote = await ProductoAsync("ROT-A", stock: 300);
        await VentaAsync(lote, 450, haceDias: 5);
        await VentaAsync(lote, 450, haceDias: 20);
        using var compras = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Compras);

        var (respuesta, r09) = await compras.PaginaAsync("/Reportes/Rotacion");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Navegador.VerificarOrdenIndicadores(r09);
        var c = Celdas(r09, "tabla-rotacion", "ROT-A");
        Assert.Equal("900", Texto(c[2]));      // consumo de los 90 días
        Assert.Equal("10", Texto(c[3]));       // 900 / 90
        Assert.Equal("30", Texto(c[4]));       // 300 / 10
        Assert.Equal("3 veces", Texto(c[5]));  // 900 / 300
        Assert.Equal("Alta rotación", Texto(c[6]));
        Assert.Equal("900", Navegador.ValorIndicador(r09, "R09-5"));
        Assert.Contains(Formatos.Fecha(Hoy.AddDays(-89)), r09.QuerySelector("#periodo-analisis")!.TextContent);
        await using var db = bd.CrearContexto();
        Assert.True(await db.ConsultasReporte.AnyAsync(x => x.CodigoReporte == "R09"));
    }

    [Fact]
    public async Task HU04_CA2_CadaProductoSeClasificaEnAltaMediaBajaOSinMovimiento()
    {
        await VentaAsync(await ProductoAsync("ROT-ALTA", stock: 100), 900);    // 10 días de inventario
        await VentaAsync(await ProductoAsync("ROT-MEDIA", stock: 600), 900);   // 60 días
        await VentaAsync(await ProductoAsync("ROT-BAJA", stock: 2000), 900);   // 200 días
        await ProductoAsync("ROT-SIN", stock: 50);
        await ProductoAsync("ROT-VACIO", stock: 0);
        using var compras = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Compras);

        var (_, r09) = await compras.PaginaAsync("/Reportes/Rotacion");
        var (_, baja) = await compras.PaginaAsync("/Reportes/Rotacion?situacion=Baja");

        Assert.Equal(["ROT-ALTA", "ROT-MEDIA", "ROT-BAJA", "ROT-SIN", "ROT-VACIO"], Codigos(r09, "tabla-rotacion"));
        Assert.Equal(["Alta", "Media", "Baja", "SinMovimiento", "SinMovimiento"],
            r09.QuerySelectorAll("#tabla-rotacion tr[data-producto]").Select(e => e.GetAttribute("data-clase")!));
        Assert.Equal("1", Navegador.ValorIndicador(r09, "R09-1"));
        Assert.Equal("1", Navegador.ValorIndicador(r09, "R09-2"));
        Assert.Equal("1", Navegador.ValorIndicador(r09, "R09-3"));
        Assert.Equal("2", Navegador.ValorIndicador(r09, "R09-4"));
        Assert.Contains("1 con stock", r09.QuerySelector("[data-indicador='R09-4']")!.TextContent);
        Assert.Equal(["ROT-BAJA"], Codigos(baja, "tabla-rotacion"));
    }

    [Fact]
    public async Task HU04_CA3_AlCambiarElPeriodoSeRecalculaYLosTrasladosComprasYAjustesNoSonConsumo()
    {
        var lote = await ProductoAsync("ROT-P", stock: 100);
        await VentaAsync(lote, 300, haceDias: 10);
        await VentaAsync(lote, 600, haceDias: 60);
        await VentaAsync(lote, 999, haceDias: 120);   // fuera del periodo por defecto
        await MovimientoAsync(lote, TipoMovimiento.Ingreso, "MDC", 30, 10);   // devolución de un cliente
        await MovimientoAsync(lote, TipoMovimiento.Salida, "NS", 500, 5);     // traslado a otro almacén
        await MovimientoAsync(lote, TipoMovimiento.Ingreso, "NIN", 500, 5);
        await MovimientoAsync(lote, TipoMovimiento.Ingreso, "MCO", 1000, 15); // compra
        using var compras = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Compras);

        var (_, porDefecto) = await compras.PaginaAsync("/Reportes/Rotacion");
        var desde = FiltroAnalisisModelo.Iso(Hoy.AddDays(-29));
        var (_, treintaDias) = await compras.PaginaAsync($"/Reportes/Rotacion?desde={desde}&hasta={FiltroAnalisisModelo.Iso(Hoy)}");

        Assert.Equal("870", Texto(Celdas(porDefecto, "tabla-rotacion", "ROT-P")[2]));   // 300 + 600 − 30
        var c = Celdas(treintaDias, "tabla-rotacion", "ROT-P");
        Assert.Equal("270", Texto(c[2]));   // 300 − 30
        Assert.Equal("9", Texto(c[3]));     // 270 / 30 días
        Assert.Equal("11", Texto(c[4]));    // 100 / 9
        Assert.Contains("(30 días)", treintaDias.QuerySelector("#periodo-analisis")!.TextContent);
        Assert.Equal(desde, treintaDias.QuerySelector("#desde")!.GetAttribute("value"));
    }

    [Fact]
    public async Task HU04_UnPeriodoInvalidoSeCorrigeYSeAvisa()
    {
        await ProductoAsync("ROT-X", stock: 10);
        using var compras = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Compras);

        var (respuesta, r09) = await compras.PaginaAsync(
            $"/Reportes/Rotacion?desde={FiltroAnalisisModelo.Iso(Hoy)}&hasta={FiltroAnalisisModelo.Iso(Hoy.AddDays(-10))}");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("periodo por defecto", r09.QuerySelector("#aviso-periodo")!.TextContent);
        Assert.Contains("(90 días)", r09.QuerySelector("#periodo-analisis")!.TextContent);
    }

    // ================================================================== HU05 · sobreinventario (R10)

    [Fact]
    public async Task HU05_CA1_UnProductoSobreSuMaximoApareceConLasUnidadesEnExceso()
    {
        await VentaAsync(await ProductoAsync("SOB-MAX", stock: 150, maximo: 100), 900);
        await VentaAsync(await ProductoAsync("SOB-OK", stock: 80, maximo: 100), 900);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var (_, r10) = await jefe.PaginaAsync("/Reportes/Sobreinventario");

        Navegador.VerificarOrdenIndicadores(r10);
        Assert.Equal(["SOB-MAX"], Codigos(r10, "tabla-sobreinventario"));
        var c = Celdas(r10, "tabla-sobreinventario", "SOB-MAX");
        Assert.Equal("100", Texto(c[2]));
        Assert.Equal("50", Texto(c[5]));
        Assert.Equal("Sobre el máximo", Texto(c[7]));
        Assert.Equal("1", Navegador.ValorIndicador(r10, "R10-2"));
        Assert.Equal("50", Navegador.ValorIndicador(r10, "R10-5"));
    }

    [Fact]
    public async Task HU05_CA2_SinMaximoSeDetectaPorCoberturaExcesivaOPorFaltaDeVentas()
    {
        await VentaAsync(await ProductoAsync("SOB-COB", stock: 250), 90);      // 1 diaria: 250 días > 180
        await ProductoAsync("SOB-SIN", stock: 40);                             // sin ventas en el periodo
        await VentaAsync(await ProductoAsync("SOB-NORMAL", stock: 100), 90);   // 100 días
        await ProductoAsync("SOB-CERO", stock: 0);
        using var compras = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Compras);

        var (_, r10) = await compras.PaginaAsync("/Reportes/Sobreinventario");
        var (_, sinVentas) = await compras.PaginaAsync("/Reportes/Sobreinventario?situacion=SinVentas");

        Assert.Equal(["SOB-SIN", "SOB-COB"], Codigos(r10, "tabla-sobreinventario"));
        Assert.Equal("40", Texto(Celdas(r10, "tabla-sobreinventario", "SOB-SIN")[5]));
        Assert.Equal("Sin ventas en el periodo", Texto(Celdas(r10, "tabla-sobreinventario", "SOB-SIN")[7]));
        Assert.Equal("70", Texto(Celdas(r10, "tabla-sobreinventario", "SOB-COB")[5]));   // 250 − 180
        Assert.Equal("Cobertura excesiva", Texto(Celdas(r10, "tabla-sobreinventario", "SOB-COB")[7]));
        Assert.Equal("2", Navegador.ValorIndicador(r10, "R10-1"));
        Assert.Equal("1", Navegador.ValorIndicador(r10, "R10-3"));
        Assert.Equal("1", Navegador.ValorIndicador(r10, "R10-4"));
        Assert.Equal(["SOB-SIN"], Codigos(sinVentas, "tabla-sobreinventario"));
    }

    [Fact]
    public async Task HU05_CA3_ConPermisoDeCostosSeVeElValorInmovilizadoYSinElPermisoNo()
    {
        await ProductoAsync("SOB-VAL", stock: 40);   // 40 unidades sin ventas × S/ 1.50
        using var compras = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Compras);

        var (_, conCostos) = await compras.PaginaAsync("/Reportes/Sobreinventario");
        IDocument sinCostos;
        await using (await PermisoTemporalAVentasAsync(Permisos.VerReporte("R10")))
        {
            using var ventas = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Ventas);
            HttpResponseMessage respuesta;
            (respuesta, sinCostos) = await ventas.PaginaAsync("/Reportes/Sobreinventario");
            Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        }

        Assert.Equal("S/ 60.00", Navegador.ValorIndicador(conCostos, "R10-6"));
        Assert.Equal("S/ 60.00", Texto(Celdas(conCostos, "tabla-sobreinventario", "SOB-VAL")[6]));
        Assert.NotNull(sinCostos.QuerySelector("#tabla-sobreinventario tr[data-producto='SOB-VAL']"));
        Assert.Null(Navegador.ValorIndicador(sinCostos, "R10-6"));
        Assert.DoesNotContain("S/", sinCostos.QuerySelector("#indicadores")!.TextContent);
        Assert.DoesNotContain("S/", sinCostos.QuerySelector("#contenido")!.TextContent);
    }

    // ================================================================== HU06 · sugerencia de reposición (R11)

    [Fact]
    public async Task HU06_CA1_LaCantidadCubreElMinimoMasElConsumoDeLosDiasConfiguradosDescontandoElStock()
    {
        await VentaAsync(await ProductoAsync("REP-A", stock: 15, minimo: 20), 225);   // 2,50 diarias
        await VentaAsync(await ProductoAsync("REP-RED", stock: 4), 31.5m);            // 0,35 diarias
        using var compras = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Compras);

        var (_, r11) = await compras.PaginaAsync("/Reportes/Reposicion");

        Navegador.VerificarOrdenIndicadores(r11);
        var a = Celdas(r11, "tabla-reposicion", "REP-A");
        Assert.Equal("2.50", Texto(a[4]));
        Assert.Equal("95", Texto(a[6]));    // 20 + 2,5 × 30
        Assert.Equal("80", Texto(a[7]));    // 95 − 15
        Assert.Equal("S/ 120.00", Texto(a[8]));
        Assert.Equal("7", Texto(Celdas(r11, "tabla-reposicion", "REP-RED")[7]));   // 10,5 − 4 = 6,5 → 7
        Assert.Equal("87", Navegador.ValorIndicador(r11, "R11-3"));
        Assert.Equal("S/ 130.50", Navegador.ValorIndicador(r11, "R11-4"));
    }

    [Fact]
    public async Task HU06_CA2_LaSugerenciaNoSuperaElMaximoYUnProductoCubiertoNoAparece()
    {
        await VentaAsync(await ProductoAsync("REP-MAX", stock: 40, minimo: 10, maximo: 100), 450);   // objetivo 160 → 100
        await VentaAsync(await ProductoAsync("REP-CUBIERTO", stock: 500, minimo: 20), 90);           // objetivo 50
        using var compras = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Compras);

        var (_, r11) = await compras.PaginaAsync("/Reportes/Reposicion");

        Assert.Equal(["REP-MAX"], Codigos(r11, "tabla-reposicion"));
        var c = Celdas(r11, "tabla-reposicion", "REP-MAX");
        Assert.Equal("100", Texto(c[6]));
        Assert.Equal("60", Texto(c[7]));
    }

    [Fact]
    public async Task HU06_CA3_LosProductosVanPorUrgenciaYElCostoSoloSeVeConPermiso()
    {
        await ProductoAsync("URG-MIN", stock: 3, minimo: 10);                  // sin consumo: al final
        await VentaAsync(await ProductoAsync("URG-20D", stock: 20), 90);       // 20 días
        await VentaAsync(await ProductoAsync("URG-0", stock: 0), 90);          // sin stock: primero
        await VentaAsync(await ProductoAsync("URG-5D", stock: 5), 90);         // 5 días
        using var compras = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Compras);

        var (_, conCostos) = await compras.PaginaAsync("/Reportes/Reposicion");
        IDocument sinCostos;
        await using (await PermisoTemporalAVentasAsync(Permisos.VerReporte("R11")))
        {
            using var ventas = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Ventas);
            (_, sinCostos) = await ventas.PaginaAsync("/Reportes/Reposicion");
        }

        Assert.Equal(["URG-0", "URG-5D", "URG-20D", "URG-MIN"], Codigos(conCostos, "tabla-reposicion"));
        Assert.Contains("fila-critica", conCostos.QuerySelector("tr[data-producto='URG-0']")!.ClassName);
        Assert.Equal("1", Navegador.ValorIndicador(conCostos, "R11-2"));
        Assert.Contains("Costo estimado", conCostos.QuerySelector("#tabla-reposicion thead")!.TextContent);
        Assert.Equal(["URG-0", "URG-5D", "URG-20D", "URG-MIN"], Codigos(sinCostos, "tabla-reposicion"));
        Assert.DoesNotContain("Costo estimado", sinCostos.QuerySelector("#tabla-reposicion thead")!.TextContent);
        Assert.DoesNotContain("S/", sinCostos.QuerySelector("#contenido")!.TextContent);
        Assert.Null(Navegador.ValorIndicador(sinCostos, "R11-4"));
    }

    // ================================================================== estados vacíos, menú y permisos

    [Fact]
    public async Task SinExcesosNiFaltantesR10YR11LoIndicanConUnMensaje()
    {
        await VentaAsync(await ProductoAsync("EQ-1", stock: 60, minimo: 10), 90);   // 60 días: ni exceso ni faltante
        using var gerencia = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Gerencia);

        var (_, r10) = await gerencia.PaginaAsync("/Reportes/Sobreinventario");
        var (_, r11) = await gerencia.PaginaAsync("/Reportes/Reposicion");

        Assert.Contains("No hay productos en sobreinventario", r10.QuerySelector("#sin-resultados")!.TextContent);
        Assert.Contains("No hay productos que reponer", r11.QuerySelector("#sin-resultados")!.TextContent);
        Assert.Equal("0", Navegador.ValorIndicador(r10, "R10-1"));
        Assert.Equal("0", Navegador.ValorIndicador(r11, "R11-1"));
    }

    [Fact]
    public async Task ElMenuDeAnalisisSoloApareceParaLosPerfilesConPermisoYElServidorRechazaALosDemas()
    {
        using var compras = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Compras);
        using var ventas = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Ventas);

        var (_, panelCompras) = await compras.PaginaAsync("/");
        var (_, panelVentas) = await ventas.PaginaAsync("/");

        foreach (var ruta in new[] { "/Reportes/Rotacion", "/Reportes/Sobreinventario", "/Reportes/Reposicion" })
        {
            Assert.NotNull(panelCompras.QuerySelector($"nav a[href='{ruta}']"));
            Assert.Null(panelVentas.QuerySelector($"nav a[href='{ruta}']"));
            Assert.Equal(HttpStatusCode.Forbidden, (await ventas.GetAsync(ruta)).StatusCode);
        }
    }
}
