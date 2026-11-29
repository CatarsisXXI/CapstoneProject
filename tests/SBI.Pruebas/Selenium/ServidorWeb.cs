using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using SBI.Pruebas.Infraestructura;

namespace SBI.Pruebas.Selenium;

/// <summary>
/// La aplicación servida por Kestrel en un puerto libre de la máquina, y no en memoria, para que un navegador real la
/// abra. Usa la base de pruebas PharmaElite_SBI_Test. Escucha por HTTP local, por eso las cookies no exigen HTTPS.
/// </summary>
internal sealed class ServidorWeb : IAsyncDisposable
{
    private readonly FabricaSbi fabrica;

    public ServidorWeb(BaseDatosPrueba bd)
    {
        fabrica = new FabricaSbi(bd, new Dictionary<string, string> { ["Seguridad:CookieSegura"] = "false" });
        fabrica.UseKestrel(0);
        fabrica.StartServer();
        var direcciones = fabrica.Services.GetRequiredService<IServer>().Features.GetRequiredFeature<IServerAddressesFeature>();
        Direccion = new Uri(direcciones.Addresses.First());
    }

    /// <summary>Dirección real del servidor, por ejemplo http://127.0.0.1:52817.</summary>
    public Uri Direccion { get; }

    public ValueTask DisposeAsync() => fabrica.DisposeAsync();
}
