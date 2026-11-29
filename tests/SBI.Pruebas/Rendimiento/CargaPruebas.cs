using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using Microsoft.EntityFrameworkCore;
using SBI.Pruebas.Infraestructura;
using SBI.Pruebas.Web;
using Xunit.Abstractions;

namespace SBI.Pruebas.Rendimiento;

/// <summary>
/// Prueba de carga (no funcional, RNF05): varios usuarios consultan a la vez el panel y los reportes sobre un
/// inventario del tamaño del migrado de latgroup. Cada respuesta debe llegar en menos de 10 segundos, sin errores,
/// y cada consulta queda registrada en rpt.consulta. Los tiempos se publican en la salida de la prueba.
/// </summary>
[Collection(ColeccionBaseDatos.Nombre)]
[Trait(TiposPrueba.Clave, TiposPrueba.Carga)]
public class CargaPruebas(BaseDatosPrueba bd, ITestOutputHelper salida) : IAsyncLifetime
{
    private const int UsuariosConcurrentes = 10;
    private const int SolicitudesPorUsuario = 20;
    private const int LimiteMs = 10_000;

    private static string[] Rutas => InventarioCarga.Rutas;

    public async Task InitializeAsync()
    {
        await bd.LimpiarDatosOperativosAsync();
        await UsuariosPrueba.AsegurarAsync(bd);
        await InventarioCarga.SembrarAsync(bd);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private static long Percentil(IReadOnlyList<long> ordenados, double p) => InventarioCarga.Percentil(ordenados, p);

    [Fact]
    public async Task DiezUsuariosConcurrentesConsultanElPanelYLosReportesYCadaRespuestaTardaMenosDe10Segundos()
    {
        var navegadores = new List<Navegador>();
        try
        {
            for (var i = 0; i < UsuariosConcurrentes; i++)
            {
                navegadores.Add(await Navegador.ConSesionAsync(bd, UsuariosPrueba.Compras));
            }

            // Calentamiento: la primera carga de cada pantalla compila vistas y planes de consulta; no se mide.
            foreach (var ruta in Rutas)
            {
                using var respuesta = await navegadores[0].GetAsync(ruta);
                await respuesta.Content.ReadAsByteArrayAsync();
            }

            // rpt.consulta guarda la hora en segundos enteros (datetime2(0)): en lugar de filtrar por la hora de inicio,
            // se cuentan los registros antes y después de la medición.
            int registrosAntes;
            await using (var antes = bd.CrearContexto())
            {
                registrosAntes = await antes.ConsultasReporte.CountAsync();
            }

            var mediciones = new ConcurrentBag<(string Ruta, long Ms, HttpStatusCode Codigo)>();
            var total = Stopwatch.StartNew();
            await Task.WhenAll(navegadores.Select(async (navegador, usuario) =>
            {
                for (var k = 0; k < SolicitudesPorUsuario; k++)
                {
                    var ruta = Rutas[(usuario + k) % Rutas.Length];
                    var reloj = Stopwatch.StartNew();
                    using var respuesta = await navegador.GetAsync(ruta);
                    await respuesta.Content.ReadAsByteArrayAsync();
                    mediciones.Add((ruta, reloj.ElapsedMilliseconds, respuesta.StatusCode));
                }
            }));
            total.Stop();

            var todas = mediciones.Select(m => m.Ms).Order().ToList();
            var errores = mediciones.Count(m => m.Codigo != HttpStatusCode.OK);
            salida.WriteLine($"Prueba de carga · {UsuariosConcurrentes} usuarios concurrentes × {SolicitudesPorUsuario} solicitudes = {mediciones.Count} solicitudes");
            salida.WriteLine($"Inventario: {InventarioCarga.Descripcion}");
            salida.WriteLine($"Duración total: {total.ElapsedMilliseconds} ms · rendimiento: {mediciones.Count * 1000.0 / Math.Max(1, total.ElapsedMilliseconds):N1} solicitudes/s · errores: {errores}");
            salida.WriteLine($"Tiempo por solicitud: promedio {todas.Average():N0} ms · mediana {Percentil(todas, 0.5)} ms · p95 {Percentil(todas, 0.95)} ms · máximo {todas[^1]} ms");
            salida.WriteLine("");
            salida.WriteLine("| Pantalla | Solicitudes | Promedio (ms) | p95 (ms) | Máximo (ms) |");
            salida.WriteLine("|---|---|---|---|---|");
            foreach (var grupo in mediciones.GroupBy(m => m.Ruta).OrderBy(g => Array.IndexOf(Rutas, g.Key)))
            {
                var tiempos = grupo.Select(m => m.Ms).Order().ToList();
                salida.WriteLine($"| {grupo.Key} | {tiempos.Count} | {tiempos.Average():N0} | {Percentil(tiempos, 0.95)} | {tiempos[^1]} |");
            }

            Assert.Equal(UsuariosConcurrentes * SolicitudesPorUsuario, mediciones.Count);
            Assert.Equal(0, errores);
            Assert.True(todas[^1] < LimiteMs, $"La respuesta más lenta tardó {todas[^1]} ms (RNF05: menos de {LimiteMs} ms).");

            // Cada consulta del panel y de los reportes queda registrada con su duración (evidencia del indicador de la tesis).
            await using var db = bd.CrearContexto();
            var registradas = await db.ConsultasReporte.CountAsync() - registrosAntes;
            Assert.True(registradas >= mediciones.Count, $"Se registraron {registradas} de {mediciones.Count} consultas en rpt.consulta.");
        }
        finally
        {
            navegadores.ForEach(n => n.Dispose());
        }
    }
}
