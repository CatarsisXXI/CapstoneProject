using System.Net;
using AngleSharp;
using AngleSharp.Dom;
using Microsoft.AspNetCore.Mvc.Testing;
using SBI.Pruebas.Infraestructura;

namespace SBI.Pruebas.Web;

/// <summary>Cliente HTTPS de prueba con cookies: inicia sesión con el formulario real y lee el HTML con AngleSharp.</summary>
internal sealed class Navegador : IDisposable
{
    private readonly HttpClient cliente;

    public Navegador(BaseDatosPrueba bd, bool seguirRedirecciones = true)
    {
        cliente = bd.Fabrica.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = seguirRedirecciones,
            HandleCookies = true
        });
    }

    public static async Task<Navegador> ConSesionAsync(BaseDatosPrueba bd, string usuario, string? clave = null)
    {
        var navegador = new Navegador(bd);
        var respuesta = await navegador.IniciarSesionAsync(usuario, clave ?? UsuariosPrueba.Clave);
        if (respuesta.RequestMessage?.RequestUri?.AbsolutePath.StartsWith("/Cuenta/IniciarSesion", StringComparison.Ordinal) == true)
        {
            throw new InvalidOperationException($"No se pudo iniciar sesión con {usuario}.");
        }

        return navegador;
    }

    public Task<HttpResponseMessage> GetAsync(string url) => cliente.GetAsync(url);

    public async Task<(HttpResponseMessage Respuesta, IDocument Documento)> PaginaAsync(string url)
    {
        var respuesta = await cliente.GetAsync(url);
        return (respuesta, await DocumentoAsync(respuesta));
    }

    public async Task<HttpResponseMessage> IniciarSesionAsync(string usuario, string clave)
    {
        var token = await TokenAsync("/Cuenta/IniciarSesion");
        return await cliente.PostAsync("/Cuenta/IniciarSesion", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Usuario"] = usuario,
            ["Clave"] = clave,
            ["__RequestVerificationToken"] = token
        }));
    }

    /// <summary>Envía un formulario con el token antifalsificación tomado de la página indicada.</summary>
    public async Task<HttpResponseMessage> EnviarAsync(string paginaFormulario, string accion, IDictionary<string, string>? campos = null)
    {
        var datos = new Dictionary<string, string>(campos ?? new Dictionary<string, string>())
        {
            ["__RequestVerificationToken"] = await TokenAsync(paginaFormulario)
        };
        return await cliente.PostAsync(accion, new FormUrlEncodedContent(datos));
    }

    /// <summary>Envía un formulario con campos repetidos (casillas de la matriz de permisos).</summary>
    public async Task<HttpResponseMessage> EnviarListaAsync(string paginaFormulario, string accion, IEnumerable<KeyValuePair<string, string>> campos)
    {
        var datos = campos.Append(new KeyValuePair<string, string>("__RequestVerificationToken", await TokenAsync(paginaFormulario)));
        return await cliente.PostAsync(accion, new FormUrlEncodedContent(datos));
    }

    public async Task<HttpResponseMessage> SubirArchivoAsync(string paginaFormulario, string accion, string nombreArchivo, byte[] contenido)
    {
        using var formulario = new MultipartFormDataContent
        {
            { new StringContent(await TokenAsync(paginaFormulario)), "__RequestVerificationToken" },
            { new ByteArrayContent(contenido), "archivo", nombreArchivo }
        };
        return await cliente.PostAsync(accion, formulario);
    }

    /// <summary>Lee un formulario de la página con los valores que enviaría el navegador (campos ocultos incluidos).</summary>
    public async Task<Formulario> FormularioAsync(string pagina, string selector = "form[novalidate]")
    {
        var (respuesta, documento) = await PaginaAsync(pagina);
        var formulario = documento.QuerySelector(selector)
                         ?? throw new InvalidOperationException($"La página {pagina} ({(int)respuesta.StatusCode}) no tiene el formulario «{selector}».");
        var campos = new List<KeyValuePair<string, string>>();
        foreach (var elemento in formulario.QuerySelectorAll("input[name], select[name], textarea[name]"))
        {
            var nombre = elemento.GetAttribute("name")!;
            switch (elemento)
            {
                case AngleSharp.Html.Dom.IHtmlInputElement { Type: "checkbox" or "radio" } casilla:
                    if (casilla.IsChecked)
                    {
                        campos.Add(new(nombre, casilla.Value));
                    }

                    break;
                case AngleSharp.Html.Dom.IHtmlInputElement { Type: "submit" or "button" }:
                    break;
                case AngleSharp.Html.Dom.IHtmlSelectElement lista:
                    campos.Add(new(nombre, lista.SelectedOptions.FirstOrDefault()?.Value ?? lista.Options.FirstOrDefault()?.Value ?? string.Empty));
                    break;
                case AngleSharp.Html.Dom.IHtmlTextAreaElement texto:
                    campos.Add(new(nombre, texto.Value));
                    break;
                default:
                    campos.Add(new(nombre, elemento.GetAttribute("value") ?? string.Empty));
                    break;
            }
        }

        return new Formulario(cliente, formulario.GetAttribute("action") ?? pagina, campos);
    }

    public Task<HttpResponseMessage> PostSinTokenAsync(string accion) =>
        cliente.PostAsync(accion, new FormUrlEncodedContent(new Dictionary<string, string>()));

    public async Task<string> TokenAsync(string pagina)
    {
        var (_, documento) = await PaginaAsync(pagina);
        return documento.QuerySelector("input[name=__RequestVerificationToken]")?.GetAttribute("value")
               ?? throw new InvalidOperationException($"La página {pagina} no tiene token antifalsificación.");
    }

    public static async Task<IDocument> DocumentoAsync(HttpResponseMessage respuesta)
    {
        var html = await respuesta.Content.ReadAsStringAsync();
        var contexto = BrowsingContext.New(Configuration.Default);
        return await contexto.OpenAsync(r => r.Content(html));
    }

    /// <summary>RNF11: #indicadores aparece antes que #filtros y que #contenido.</summary>
    public static void VerificarOrdenIndicadores(IDocument documento)
    {
        var elementos = documento.All.ToList();
        var indicadores = elementos.FindIndex(e => e.Id == "indicadores");
        var filtros = elementos.FindIndex(e => e.Id == "filtros");
        var contenido = elementos.FindIndex(e => e.Id == "contenido");
        var encabezado = elementos.FindIndex(e => e.Id == "encabezado");
        Assert.True(indicadores >= 0, "La página no tiene #indicadores.");
        Assert.True(filtros >= 0, "La página no tiene #filtros.");
        Assert.True(contenido >= 0, "La página no tiene #contenido.");
        Assert.True(encabezado < indicadores && indicadores < filtros && filtros < contenido,
            $"Orden incorrecto: encabezado {encabezado}, indicadores {indicadores}, filtros {filtros}, contenido {contenido}.");
    }

    public static string? ValorIndicador(IDocument documento, string codigo) =>
        documento.QuerySelector($"[data-indicador='{codigo}'] .indicador-valor")?.TextContent.Trim();

    public void Dispose() => cliente.Dispose();
}

/// <summary>Formulario leído de una página: se cambian campos y se envía como lo haría el navegador.</summary>
internal sealed class Formulario(HttpClient cliente, string accion, List<KeyValuePair<string, string>> campos)
{
    public string Accion => accion;

    public string? Valor(string nombre) => campos.FirstOrDefault(c => c.Key == nombre).Value;

    /// <summary>Reemplaza todos los valores del campo (una casilla y su oculto «false» quedan en un solo valor).</summary>
    public Formulario Con(string nombre, string valor)
    {
        campos.RemoveAll(c => c.Key == nombre);
        campos.Add(new(nombre, valor));
        return this;
    }

    public Task<HttpResponseMessage> EnviarAsync() => cliente.PostAsync(accion, new FormUrlEncodedContent(campos));
}

internal static class ExtensionesRespuesta
{
    public static string Ruta(this HttpResponseMessage respuesta) => respuesta.RequestMessage?.RequestUri?.AbsolutePath ?? string.Empty;

    public static bool EsRedireccionA(this HttpResponseMessage respuesta, string ruta) =>
        respuesta.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.Found &&
        respuesta.Headers.Location?.OriginalString.StartsWith(ruta, StringComparison.OrdinalIgnoreCase) == true;
}
