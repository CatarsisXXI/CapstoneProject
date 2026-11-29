using Microsoft.EntityFrameworkCore;
using OpenQA.Selenium;
using SBI.Dominio.Enumeraciones;
using SBI.Pruebas.Infraestructura;
using SBI.Pruebas.Web;
using Xunit.Abstractions;

namespace SBI.Pruebas.Selenium;

/// <summary>
/// Pruebas funcionales automatizadas en un navegador real: Selenium WebDriver controla Microsoft Edge sobre la
/// aplicación servida por Kestrel, escribe en los formularios, pulsa los botones y lee lo que muestra cada página.
/// Cada prueba deja una captura en la carpeta capturas-selenium de la salida de las pruebas.
/// </summary>
[Collection(ColeccionBaseDatos.Nombre)]
[Trait(TiposPrueba.Clave, TiposPrueba.Selenium)]
public class SeleniumPruebas(BaseDatosPrueba bd, ITestOutputHelper salida) : IAsyncLifetime
{
    private ServidorWeb? servidor;
    private NavegadorEdge? edge;

    private NavegadorEdge Edge => edge ?? throw new InvalidOperationException("El navegador no se inició.");

    public async Task InitializeAsync()
    {
        await UsuariosPrueba.AsegurarAsync(bd);
        servidor = new ServidorWeb(bd);
        edge = new NavegadorEdge(servidor.Direccion, salida);
        salida.WriteLine($"[Selenium] Aplicación en {servidor.Direccion}");
    }

    public async Task DisposeAsync()
    {
        edge?.Dispose();
        if (servidor is not null)
        {
            await servidor.DisposeAsync();
        }
    }

    private static string Unico(string prefijo) => $"{prefijo}-{Guid.NewGuid():N}"[..16].ToUpperInvariant();

    [Fact]
    public async Task HU17_CA2_EnElNavegadorUnCodigoRepetidoMuestraElErrorJuntoAlCampoYNoGuarda()
    {
        // Preparar: en la base ya existe un producto, con su categoría y su unidad de medida.
        int idCategoria, idUnidad;
        string codigoExistente;
        await using (var db = bd.CrearContexto())
        {
            var datos = new DatosPrueba(db);
            var (categoria, unidad) = await datos.CatalogosAsync();
            var existente = await datos.ProductoAsync(categoria, unidad, minimo: 5, maximo: 50);
            (idCategoria, idUnidad, codigoExistente) = (categoria.Id, unidad.Id, existente.Codigo);
        }

        // Actuar: el Jefe de Almacén inicia sesión y registra otro producto con el mismo código, desde el formulario.
        Edge.IniciarSesion(UsuariosPrueba.JefeAlmacen, UsuariosPrueba.Clave);
        Edge.Abrir("/Productos/Crear");
        Edge.Escribir("Codigo", codigoExistente);
        Edge.Escribir("Nombre", "Producto con código repetido");
        Edge.Elegir("IdCategoria", idCategoria);
        Edge.Elegir("IdUnidadMedida", idUnidad);
        Edge.Escribir("StockMinimo", "5");
        Edge.Pulsar("Guardar");
        Edge.Capturar(nameof(HU17_CA2_EnElNavegadorUnCodigoRepetidoMuestraElErrorJuntoAlCampoYNoGuarda));

        // Verificar: sigue en el formulario, el error aparece junto al campo Código y en la base hay un solo producto con ese código.
        Assert.Equal("/Productos/Crear", Edge.Ruta);
        Assert.Contains("Ya existe un producto con el código", Edge.ErrorDe("Codigo"));
        Assert.Contains("input-validation-error", Edge.Driver.FindElement(By.Id("Codigo")).GetDomAttribute("class"));
        await using var verificacion = bd.CrearContexto();
        Assert.Equal(1, await verificacion.Productos.CountAsync(p => p.Codigo == codigoExistente));
    }

    [Fact]
    public async Task HU16_CA1_EnElNavegadorLaSolicitudDeAccesoQuedaPendienteYNoPuedeIngresar()
    {
        var usuario = Unico("sel").ToLowerInvariant();
        const string clave = "Selenium-2026!";

        Edge.Abrir("/Cuenta/IniciarSesion");
        Edge.Pulsar("Solicitar acceso");
        Edge.Escribir("Usuario", usuario);
        Edge.Escribir("NombreCompleto", "Ana Torres (Selenium)");
        Edge.Escribir("Correo", $"{usuario}@ejemplo.com");
        Edge.Escribir("Area", "Almacén");
        Edge.Escribir("Cargo", "Asistente de almacén");
        Edge.Escribir("Motivo", "Consultar el stock");
        Edge.Escribir("Clave", clave);
        Edge.Escribir("Confirmacion", clave);
        Edge.Pulsar("Enviar solicitud");
        Edge.Capturar(nameof(HU16_CA1_EnElNavegadorLaSolicitudDeAccesoQuedaPendienteYNoPuedeIngresar));

        Assert.Equal("/Cuenta/SolicitudEnviada", Edge.Ruta);
        Assert.Equal("Tu solicitud está pendiente", Edge.Texto("h1"));
        await using (var db = bd.CrearContexto())
        {
            Assert.Equal(EstadoUsuario.Pendiente, (await db.Users.SingleAsync(u => u.UserName == usuario)).Estado);
        }

        Edge.IniciarSesion(usuario, clave);
        Assert.Equal("/Cuenta/NoHabilitada", Edge.Ruta);
        Assert.Contains("no está habilitada", Edge.Texto("body"));
    }

    [Fact]
    public void HU20_CA2_EnElNavegadorUnPerfilSinPermisoQueEscribeLaDireccionVeAccesoDenegado()
    {
        Edge.IniciarSesion(UsuariosPrueba.Consulta, UsuariosPrueba.Clave);
        Assert.DoesNotContain("Vencimientos", Edge.Texto("nav"));

        Edge.Abrir("/Reportes/Vencimientos");
        Edge.Capturar(nameof(HU20_CA2_EnElNavegadorUnPerfilSinPermisoQueEscribeLaDireccionVeAccesoDenegado));

        Assert.Equal("Acceso denegado", Edge.Texto("h1"));
    }

    [Fact]
    public void RNF11_EnElNavegadorLosIndicadoresDelPanelSeDibujanEncimaDelContenido()
    {
        Edge.IniciarSesion(UsuariosPrueba.JefeAlmacen, UsuariosPrueba.Clave);
        Edge.Capturar(nameof(RNF11_EnElNavegadorLosIndicadoresDelPanelSeDibujanEncimaDelContenido));

        Assert.Equal("/", Edge.Ruta);
        var indicadores = Edge.Driver.FindElement(By.Id("indicadores"));
        var contenido = Edge.Driver.FindElement(By.Id("contenido"));
        Assert.True(indicadores.Displayed);
        Assert.True(indicadores.Location.Y < contenido.Location.Y,
            $"Los indicadores (y = {indicadores.Location.Y}) deben verse antes que el contenido (y = {contenido.Location.Y}).");
    }

    [Fact]
    public async Task HU07_CA1_EnElNavegadorElBuscadorDeLaBarraSuperiorEncuentraElProductoAunqueSeEscribaSinTildes()
    {
        var nombre = $"Colágeno {Unico("SEL")}";
        await using (var db = bd.CrearContexto())
        {
            var datos = new DatosPrueba(db);
            var (categoria, unidad) = await datos.CatalogosAsync();
            var producto = await datos.ProductoAsync(categoria, unidad);
            producto.Nombre = nombre;
            await db.SaveChangesAsync();
            await datos.LoteAsync(producto, await datos.AlmacenAsync(), 40);
        }

        Edge.IniciarSesion(UsuariosPrueba.Ventas, UsuariosPrueba.Clave);
        Edge.EscribirYEnviar("buscador-superior-q", nombre.Replace("á", "a", StringComparison.Ordinal));
        Edge.Capturar(nameof(HU07_CA1_EnElNavegadorElBuscadorDeLaBarraSuperiorEncuentraElProductoAunqueSeEscribaSinTildes));

        Assert.Equal("/Reportes/Disponibilidad", Edge.Ruta);
        Assert.Contains(nombre, Edge.Texto("#tabla-disponibilidad"));
    }
}
