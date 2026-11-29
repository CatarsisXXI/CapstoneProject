using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using SBI.Dominio.Enumeraciones;
using SBI.Pruebas.Cargas;
using SBI.Pruebas.Infraestructura;
using SBI.Web.Controllers;
using SBI.Web.Modelos;

namespace SBI.Pruebas.Web;

/// <summary>Pantalla «Cargas de datos» y R06 Historial de cargas (HU13).</summary>
[Collection(ColeccionBaseDatos.Nombre)]
[Trait(TiposPrueba.Clave, TiposPrueba.Funcional)]
public class CargasWebPruebas(BaseDatosPrueba bd) : IAsyncLifetime
{
    public async Task InitializeAsync()
    {
        await bd.LimpiarDatosOperativosAsync();
        await UsuariosPrueba.AsegurarAsync(bd);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static async Task<byte[]> MuestraAsync(string archivo) => await File.ReadAllBytesAsync(FuenteArchivoPruebas.Muestra(archivo));

    [Fact]
    public async Task HU13_CA1_AlImportarElArchivoLosTablerosMuestranLaInformacionMasReciente()
    {
        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var respuesta = await navegador.SubirArchivoAsync("/Cargas", "/Cargas/Importar", "inventario_muestra.xlsx", await MuestraAsync("inventario_muestra.xlsx"));

        Assert.Equal("/Cargas", respuesta.Ruta());
        var documento = await Navegador.DocumentoAsync(respuesta);
        Assert.Contains("Carga completada", documento.QuerySelector(".mensaje-ok")!.TextContent);
        Assert.NotNull(documento.QuerySelector("#resultado-carga"));
        var (_, panel) = await navegador.PaginaAsync("/");
        Assert.Equal("56", Navegador.ValorIndicador(panel, "I01"));
        await using var db = bd.CrearContexto();
        var carga = await db.Cargas.SingleAsync();
        Assert.Equal(TipoCarga.Archivo, carga.Tipo);
        Assert.NotNull(carga.IdUsuario);
    }

    [Fact]
    public async Task HU13_CA2_UnArchivoConFormatoIncorrectoInformaElErrorSinAlterarLosDatos()
    {
        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        await navegador.SubirArchivoAsync("/Cargas", "/Cargas/Importar", "inventario_muestra.xlsx", await MuestraAsync("inventario_muestra.xlsx"));
        await using var antes = bd.CrearContexto();
        var stockAntes = await antes.Stocks.SumAsync(s => s.Cantidad);
        var cortesAntes = await antes.Cortes.CountAsync();

        var respuesta = await navegador.SubirArchivoAsync("/Cargas", "/Cargas/Importar", "inventario_estructura_invalida.csv",
            await MuestraAsync("inventario_estructura_invalida.csv"));

        var texto = (await Navegador.DocumentoAsync(respuesta)).QuerySelector(".mensaje-error")!.TextContent;
        Assert.Contains("Faltan columnas obligatorias", texto);
        Assert.Contains("Los datos anteriores no se modificaron", texto);
        await using var db = bd.CrearContexto();
        Assert.Equal(stockAntes, await db.Stocks.SumAsync(s => s.Cantidad));
        Assert.Equal(cortesAntes, await db.Cortes.CountAsync());
    }

    [Fact]
    public async Task HU13_CA3_AlTerminarLaCargaLaFechaDeUltimaCargaSeActualiza()
    {
        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        var (_, antes) = await navegador.PaginaAsync("/");
        Assert.Contains("Aún no hay datos cargados", antes.QuerySelector("#fecha-actualizacion")!.TextContent);

        await navegador.SubirArchivoAsync("/Cargas", "/Cargas/Importar", "inventario_muestra.xlsx", await MuestraAsync("inventario_muestra.xlsx"));

        await using var db = bd.CrearContexto();
        var fin = (await db.Cargas.SingleAsync()).FechaFin;
        var (_, despues) = await navegador.PaginaAsync("/");
        Assert.Contains(Formatos.FechaHora(fin), despues.QuerySelector("#fecha-actualizacion")!.TextContent);
    }

    [Fact]
    public async Task HU13_ElExcesoDeRechazosAnulaLaCargaYSeInformaEnLaPantalla()
    {
        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var respuesta = await navegador.SubirArchivoAsync("/Cargas", "/Cargas/Importar", "inventario_mayormente_invalido.xlsx",
            await MuestraAsync("inventario_mayormente_invalido.xlsx"));

        var documento = await Navegador.DocumentoAsync(respuesta);
        Assert.Contains("datos incompletos", documento.QuerySelector(".mensaje-error")!.TextContent);
        Assert.Contains("Fallida", documento.QuerySelector("#resultado-carga")!.TextContent);
        await using var db = bd.CrearContexto();
        Assert.Equal(0, await db.Productos.CountAsync());
    }

    [Theory]
    [InlineData("inventario.pdf", "%PDF-1.4", "Formato no admitido")]
    [InlineData("inventario.xlsx", "esto no es un excel", "no es un Excel .xlsx válido")]
    public async Task HU13_ElArchivoSeVerificaPorExtensionYContenido(string nombre, string contenido, string mensaje)
    {
        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var respuesta = await navegador.SubirArchivoAsync("/Cargas", "/Cargas/Importar", nombre, Encoding.UTF8.GetBytes(contenido));

        Assert.Contains(mensaje, (await Navegador.DocumentoAsync(respuesta)).QuerySelector(".mensaje-error")!.TextContent);
        await using var db = bd.CrearContexto();
        Assert.Equal(0, await db.Cargas.CountAsync());
    }

    [Fact]
    public void UnCsvConBytesNulosNoSeAceptaComoTexto()
    {
        Assert.NotNull(CargasController.ValidarContenido("x.csv", [0x41, 0x00, 0x42]));
        Assert.Null(CargasController.ValidarContenido("x.csv", Encoding.UTF8.GetBytes("a;b\n1;2")));
    }

    [Fact]
    public async Task SeDescargaLaPlantillaDeCarga()
    {
        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var respuesta = await navegador.GetAsync("/Cargas/Plantilla");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", respuesta.Content.Headers.ContentType?.MediaType);
        var bytes = await respuesta.Content.ReadAsByteArrayAsync();
        Assert.Equal((byte)'P', bytes[0]);
    }

    [Fact]
    public async Task UnPerfilSinPermisoDeEjecutarNoPuedeImportarNiSincronizar()
    {
        using var gerencia = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Gerencia);
        var (_, pagina) = await gerencia.PaginaAsync("/Cargas");
        Assert.Null(pagina.QuerySelector("form[action='/Cargas/Importar']"));

        var token = await gerencia.TokenAsync("/Cuenta/CambiarClave");
        var sincronizar = await gerencia.EnviarAsync("/Cuenta/CambiarClave", "/Cargas/Sincronizar");

        Assert.False(string.IsNullOrEmpty(token));
        Assert.Equal(HttpStatusCode.Forbidden, sincronizar.StatusCode);
        await using var db = bd.CrearContexto();
        Assert.Equal(0, await db.Cargas.CountAsync());
    }

    [Fact]
    public async Task R06_ElHistorialMuestraLasCargasYSuDetalleConLosRechazos()
    {
        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        await navegador.SubirArchivoAsync("/Cargas", "/Cargas/Importar", "inventario_con_errores.xlsx", await MuestraAsync("inventario_con_errores.xlsx"));
        await using var db = bd.CrearContexto();
        var carga = await db.Cargas.SingleAsync();

        var (_, historial) = await navegador.PaginaAsync("/Reportes/Cargas?tipo=Archivo");
        var (_, detalle) = await navegador.PaginaAsync($"/Reportes/Cargas/{carga.Id}");
        var (_, sinResultados) = await navegador.PaginaAsync("/Reportes/Cargas?tipo=Sincronizacion");

        Assert.Single(historial.QuerySelectorAll("#tabla-cargas tbody tr td a"));
        Assert.Equal("7", Navegador.ValorIndicador(historial, "R06-3"));
        Assert.Equal(7, detalle.QuerySelectorAll("#tabla-rechazos tbody tr").Count(f => f.TextContent.Contains("Rechazo")));
        Assert.Contains("No hay cargas", sinResultados.QuerySelector("#tabla-cargas")!.TextContent);
        Navegador.VerificarOrdenIndicadores(detalle);
    }

    [Fact]
    public async Task R06_LosFiltrosPorEstadoYFechaSeAplican()
    {
        await using (var db = bd.CrearContexto())
        {
            await new SBI.Infraestructura.Cargas.CargaServicio(db, Microsoft.Extensions.Logging.Abstractions.NullLogger<SBI.Infraestructura.Cargas.CargaServicio>.Instance)
                .EjecutarAsync(FuenteFalsa.Basica(1), new SBI.Infraestructura.Cargas.OpcionesCarga(true));
        }

        using var navegador = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Gerencia);
        var hoy = DateTime.Today.ToString("yyyy-MM-dd");
        var (_, simuladas) = await navegador.PaginaAsync($"/Reportes/Cargas?estado=Simulada&desde={hoy}&hasta={hoy}");
        var (_, ayer) = await navegador.PaginaAsync($"/Reportes/Cargas?hasta={DateTime.Today.AddDays(-1):yyyy-MM-dd}");

        Assert.Single(simuladas.QuerySelectorAll("#tabla-cargas tbody tr td a"));
        Assert.Empty(ayer.QuerySelectorAll("#tabla-cargas tbody tr td a"));
    }
}
