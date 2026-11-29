using System.Text;

namespace SBI.Migracion.Comandos;

/// <summary>Escribe cada línea en la consola y en logs/&lt;comando&gt;_AAAAMMDD_HHMMSS.log (excluida de Git).</summary>
internal sealed class Bitacora : IDisposable
{
    private readonly StreamWriter archivo;

    public Bitacora(string comando)
    {
        var carpeta = Path.Combine(ComandoAnalizar.RaizSolucion(), "logs");
        Directory.CreateDirectory(carpeta);
        Ruta = Path.Combine(carpeta, $"{comando}_{DateTime.Now:yyyyMMdd_HHmmss}.log");
        archivo = new StreamWriter(Ruta, append: false, new UTF8Encoding(false)) { AutoFlush = true };
    }

    public string Ruta { get; }

    public void Linea(string texto = "")
    {
        Console.WriteLine(texto);
        archivo.WriteLine($"{DateTime.Now:HH:mm:ss} {texto}");
    }

    public void Error(string texto)
    {
        Console.Error.WriteLine(texto);
        archivo.WriteLine($"{DateTime.Now:HH:mm:ss} ERROR {texto}");
    }

    public void Dispose() => archivo.Dispose();
}
