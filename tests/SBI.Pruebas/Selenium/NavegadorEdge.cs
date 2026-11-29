using OpenQA.Selenium;
using OpenQA.Selenium.Edge;
using Xunit.Abstractions;

namespace SBI.Pruebas.Selenium;

/// <summary>
/// Microsoft Edge controlado con Selenium WebDriver: escribe en los campos, pulsa botones y lee lo que muestra la
/// página, como lo haría una persona. Selenium Manager descarga el controlador de Edge la primera vez.
/// Por defecto el navegador no se ve (modo headless). Para verlo trabajar, por ejemplo en una demostración:
/// <c>$env:SBI_SELENIUM_VISIBLE = "1"</c> (y, opcional, <c>$env:SBI_SELENIUM_PAUSA_MS = "800"</c> para ir más lento).
/// </summary>
internal sealed class NavegadorEdge : IDisposable
{
    private static readonly bool Visible = Environment.GetEnvironmentVariable("SBI_SELENIUM_VISIBLE") == "1";
    private static readonly int PausaMs = int.TryParse(Environment.GetEnvironmentVariable("SBI_SELENIUM_PAUSA_MS"), out var ms) ? ms : Visible ? 600 : 0;

    private readonly Uri direccion;
    private readonly ITestOutputHelper salida;

    public NavegadorEdge(Uri direccion, ITestOutputHelper salida)
    {
        this.direccion = direccion;
        this.salida = salida;
        var opciones = new EdgeOptions();
        opciones.AddArgument("--window-size=1366,900");
        opciones.AddArgument("--lang=es-PE");
        opciones.AddArgument("--inprivate");
        if (!Visible)
        {
            opciones.AddArgument("--headless=new");
        }

        Driver = new EdgeDriver(opciones);
        Driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(5);
        if (Visible)
        {
            Driver.Manage().Window.Maximize();
        }

        salida.WriteLine(Visible
            ? $"[Selenium] Microsoft Edge visible, con {PausaMs} ms de pausa entre pasos"
            : "[Selenium] Microsoft Edge sin ventana (headless). Para verlo, en la misma ventana de PowerShell: $env:SBI_SELENIUM_VISIBLE = \"1\"");
    }

    public IWebDriver Driver { get; }

    /// <summary>Ruta de la página actual, sin el servidor (por ejemplo, /Productos/Crear).</summary>
    public string Ruta => new Uri(Driver.Url).AbsolutePath;

    public void Abrir(string ruta)
    {
        Paso($"Abre {ruta}");
        Driver.Navigate().GoToUrl(new Uri(direccion, ruta));
        Pausa();
    }

    public void Escribir(string id, string texto)
    {
        Paso($"Escribe «{texto}» en #{id}");
        var campo = Driver.FindElement(By.Id(id));
        campo.Clear();
        campo.SendKeys(texto);
        Pausa();
    }

    /// <summary>Elige en una lista desplegable la opción con el valor indicado (el identificador del registro).</summary>
    public void Elegir(string id, int valor)
    {
        var opcion = Driver.FindElement(By.CssSelector($"#{id} option[value='{valor}']"));
        Paso($"Elige «{opcion.Text.Trim()}» en #{id}");
        opcion.Click();
        Pausa();
    }

    /// <summary>Escribe en un campo y pulsa Enter, como en el buscador de la barra superior.</summary>
    public void EscribirYEnviar(string id, string texto)
    {
        Escribir(id, texto);
        Paso("Pulsa Enter");
        var anterior = Driver.FindElement(By.TagName("html"));
        Driver.FindElement(By.Id(id)).SendKeys(Keys.Enter);
        EsperarQue(() => EsObsoleto(anterior), "la página de resultados");
        Pausa();
    }

    /// <summary>Pulsa un botón o enlace por su texto visible y espera a que cargue la página siguiente.</summary>
    public void Pulsar(string texto)
    {
        Paso($"Pulsa «{texto}»");
        var anterior = Driver.FindElement(By.TagName("html"));
        Driver.FindElements(By.XPath($"//button[normalize-space()='{texto}'] | //a[normalize-space()='{texto}']")).First(e => e.Displayed).Click();
        EsperarQue(() => EsObsoleto(anterior), $"la página siguiente a «{texto}»");
        Pausa();
    }

    public void IniciarSesion(string usuario, string clave)
    {
        Abrir("/Cuenta/IniciarSesion");
        Escribir("Usuario", usuario);
        Paso("Escribe la contraseña en #Clave");
        Driver.FindElement(By.Id("Clave")).SendKeys(clave);
        Pulsar("Ingresar");
    }

    public string Texto(string selectorCss) => Driver.FindElement(By.CssSelector(selectorCss)).Text.Trim();

    /// <summary>Mensaje de error que la página muestra junto al campo indicado.</summary>
    public string ErrorDe(string id) =>
        Driver.FindElement(By.Id(id)).FindElement(By.XPath("following-sibling::span[contains(@class,'campo-error')]")).Text.Trim();

    /// <summary>Guarda una captura de la pantalla actual en la carpeta de salida de las pruebas (capturas-selenium).</summary>
    public void Capturar(string nombre)
    {
        var carpeta = Path.Combine(AppContext.BaseDirectory, "capturas-selenium");
        Directory.CreateDirectory(carpeta);
        ((ITakesScreenshot)Driver).GetScreenshot().SaveAsFile(Path.Combine(carpeta, nombre + ".png"));
    }

    public void Dispose() => Driver.Quit();

    private void Paso(string descripcion) => salida.WriteLine($"[Selenium] {descripcion}");

    private static void Pausa()
    {
        if (PausaMs > 0)
        {
            Thread.Sleep(PausaMs);
        }
    }

    private static bool EsObsoleto(IWebElement elemento)
    {
        try
        {
            _ = elemento.Enabled;
            return false;
        }
        catch (StaleElementReferenceException)
        {
            return true;
        }
    }

    private static void EsperarQue(Func<bool> condicion, string que)
    {
        var limite = DateTime.UtcNow.AddSeconds(15);
        while (!condicion())
        {
            if (DateTime.UtcNow > limite)
            {
                throw new TimeoutException($"No se cargó {que} en 15 segundos.");
            }

            Thread.Sleep(100);
        }
    }
}
