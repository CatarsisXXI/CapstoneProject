using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using SBI.Pruebas.Infraestructura;
using SBI.Pruebas.Web;
using Xunit.Abstractions;

namespace SBI.Pruebas.Rendimiento;

/// <summary>
/// Prueba de estrés (no funcional): la concurrencia sube por etapas, de 10 a 25 y a 50 usuarios consultando a la vez el
/// panel y los reportes, más allá de la carga esperada, para ver cómo crecen los tiempos y comprobar que la aplicación
/// sigue respondiendo todas las solicitudes sin errores. Los tiempos dependen del equipo, por eso se informan y no se
/// exigen; el límite de 10 s de RNF05 lo verifica la prueba de carga con la concurrencia esperada (10 usuarios).
/// Los 50 usuarios virtuales comparten 10 sesiones iniciadas, como varias pestañas de un mismo equipo.
/// </summary>
[Collection(ColeccionBaseDatos.Nombre)]
[Trait(TiposPrueba.Clave, TiposPrueba.Estres)]
public class EstresPruebas(BaseDatosPrueba bd, ITestOutputHelper salida) : IAsyncLifetime
{
    private static readonly int[] Etapas = [10, 25, 50];
    private const int SolicitudesPorUsuario = 10;
    private const int Sesiones = 10;

    public async Task InitializeAsync()
    {
        await bd.LimpiarDatosOperativosAsync();
        await UsuariosPrueba.AsegurarAsync(bd);
        await InventarioCarga.SembrarAsync(bd);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private sealed record Etapa(int Usuarios, int Solicitudes, int Errores, double PromedioMs, long P95Ms, long MaximoMs, double PorSegundo);

    [Fact]
    public async Task LaConcurrenciaSubeDe10A50UsuariosYLaAplicacionRespondeTodoSinErroresEnCadaEtapa()
    {
        var navegadores = new List<Navegador>();
        try
        {
            for (var i = 0; i < Sesiones; i++)
            {
                navegadores.Add(await Navegador.ConSesionAsync(bd, UsuariosPrueba.Compras));
            }

            // Calentamiento: la primera carga de cada pantalla compila vistas y planes de consulta; no se mide.
            foreach (var ruta in InventarioCarga.Rutas)
            {
                using var respuesta = await navegadores[0].GetAsync(ruta);
                await respuesta.Content.ReadAsByteArrayAsync();
            }

            var etapas = new List<Etapa>();
            foreach (var usuarios in Etapas)
            {
                var mediciones = new ConcurrentBag<(long Ms, HttpStatusCode Codigo)>();
                var total = Stopwatch.StartNew();
                await Task.WhenAll(Enumerable.Range(0, usuarios).Select(async usuario =>
                {
                    var navegador = navegadores[usuario % Sesiones];
                    for (var k = 0; k < SolicitudesPorUsuario; k++)
                    {
                        var ruta = InventarioCarga.Rutas[(usuario + k) % InventarioCarga.Rutas.Length];
                        var reloj = Stopwatch.StartNew();
                        using var respuesta = await navegador.GetAsync(ruta);
                        await respuesta.Content.ReadAsByteArrayAsync();
                        mediciones.Add((reloj.ElapsedMilliseconds, respuesta.StatusCode));
                    }
                }));
                total.Stop();

                var tiempos = mediciones.Select(m => m.Ms).Order().ToList();
                etapas.Add(new Etapa(usuarios, mediciones.Count, mediciones.Count(m => m.Codigo != HttpStatusCode.OK), tiempos.Average(),
                    InventarioCarga.Percentil(tiempos, 0.95), tiempos[^1], mediciones.Count * 1000.0 / Math.Max(1, total.ElapsedMilliseconds)));
            }

            salida.WriteLine($"Prueba de estrés · etapas de {string.Join(", ", Etapas)} usuarios concurrentes × {SolicitudesPorUsuario} solicitudes");
            salida.WriteLine($"Inventario: {InventarioCarga.Descripcion}");
            salida.WriteLine("");
            salida.WriteLine("| Usuarios | Solicitudes | Errores | Promedio (ms) | p95 (ms) | Máximo (ms) | Solicitudes/s |");
            salida.WriteLine("|---|---|---|---|---|---|---|");
            foreach (var e in etapas)
            {
                salida.WriteLine($"| {e.Usuarios} | {e.Solicitudes} | {e.Errores} | {e.PromedioMs:N0} | {e.P95Ms} | {e.MaximoMs} | {e.PorSegundo:N1} |");
            }

            Assert.All(etapas, e => Assert.Equal(e.Usuarios * SolicitudesPorUsuario, e.Solicitudes));
            Assert.All(etapas, e => Assert.True(e.Errores == 0, $"Con {e.Usuarios} usuarios hubo {e.Errores} respuestas con error."));
        }
        finally
        {
            navegadores.ForEach(n => n.Dispose());
        }
    }
}
