using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Datos;
using SBI.Infraestructura.Latgroup;

namespace SBI.Migracion.Comandos;

/// <summary>
/// conciliar (HU21 CA1): compara productos, lotes y unidades por almacén entre latgroup y inv,
/// descontando las filas rechazadas en la última carga completada, y escribe
/// docs/latgroup/conciliacion_AAAAMMDD.md (sin datos personales).
/// </summary>
internal static class ComandoConciliar
{
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-PE");

    private sealed record FilaAlmacen(string Clave, string Nombre, decimal Fuente, decimal Rechazadas, decimal Sbi)
    {
        public decimal Esperado => Fuente - Rechazadas;
        public bool Cuadra => Esperado == Sbi;
    }

    public static async Task<int> EjecutarAsync(IConfiguration configuracion, string[] opciones)
    {
        var cadenaLatgroup = OpcionesLatgroup.CadenaConexion(configuracion);
        var parametros = OpcionesLatgroup.Parametros(configuracion);
        await using var proveedor = ServiciosConsola.Crear(configuracion);
        await using var alcance = proveedor.CreateAsyncScope();
        var db = alcance.ServiceProvider.GetRequiredService<SbiDbContext>();
        await ServiciosConsola.VerificarBaseAsync(db);

        var carga = await db.Cargas.AsNoTracking()
            .Where(c => c.Estado == EstadoCarga.Completada && !c.Simulada && c.Tipo != TipoCarga.Archivo)
            .OrderByDescending(c => c.Id).FirstOrDefaultAsync();
        if (carga is null)
        {
            Console.Error.WriteLine("No hay ninguna carga completada desde latgroup para conciliar.");
            return Programa.CargaFallida;
        }

        var rechazos = await db.Rechazos.AsNoTracking()
            .Where(r => r.IdCarga == carga.Id && r.Severidad == Severidad.Rechazo)
            .Select(r => new { r.Entidad, r.ClaveOrigen }).ToListAsync();
        var productosRechazados = rechazos.Count(r => r.Entidad == "producto");
        var lotesRechazados = rechazos.Count(r => r.Entidad == "lote");
        var stockRechazado = rechazos.Where(r => r.Entidad == "stock").Select(r => r.ClaveOrigen!).ToHashSet();

        // Fuente: las mismas consultas de extracción (solo lectura).
        var consultas = ConsultasLatgroup.Cargar(Path.Combine(AppContext.BaseDirectory, "Consultas")).ToDictionary(c => c.Entidad);
        var privilegios = await new AnalizadorLatgroup(cadenaLatgroup).VerificarPrivilegiosAsync();
        if (!privilegios.EsSoloLectura)
        {
            Console.Error.WriteLine(privilegios.Mensaje);
            return Programa.ErrorConfiguracion;
        }

        long productosFuente, lotesFuente;
        var almacenes = new Dictionary<string, string>();
        var stockFuente = new List<(string Clave, string Almacen, decimal Cantidad)>();
        try
        {
            await using var mysql = new MySqlConnection(cadenaLatgroup);
            await mysql.OpenAsync();
            productosFuente = await ContarAsync(mysql, consultas["producto"].Sql, parametros);
            lotesFuente = await ContarAsync(mysql, consultas["lote"].Sql, parametros);

            await using (var comando = ConsultasLatgroup.CrearComando(mysql, consultas["almacen"].Sql, parametros))
            await using (var lector = await comando.ExecuteReaderAsync())
            {
                while (await lector.ReadAsync())
                {
                    almacenes[lector.GetString("clave_origen")] = lector.GetString("nombre");
                }
            }

            await using (var comando = ConsultasLatgroup.CrearComando(mysql, consultas["stock"].Sql, parametros))
            await using (var lector = await comando.ExecuteReaderAsync())
            {
                while (await lector.ReadAsync())
                {
                    stockFuente.Add((lector.GetString("clave_origen"), lector.GetString("clave_almacen"),
                        decimal.Parse(lector.GetString("cantidad"), CultureInfo.InvariantCulture)));
                }
            }
        }
        catch (MySqlException ex)
        {
            Console.Error.WriteLine($"No se pudo leer latgroup: {ex.Message}");
            return Programa.ErrorConfiguracion;
        }

        // SBI: registros de origen latgroup.
        var productosSbi = await db.Productos.CountAsync(p => p.Origen == OrigenDato.Latgroup);
        var lotesSbi = await db.Lotes.CountAsync(l => l.Origen == OrigenDato.Latgroup);
        var stockSbi = await db.Stocks.AsNoTracking()
            .Where(s => s.Origen == OrigenDato.Latgroup && s.Lote!.Origen == OrigenDato.Latgroup)
            .GroupBy(s => s.Almacen!.IdOrigen)
            .Select(g => new { Clave = g.Key!, Cantidad = g.Sum(s => s.Cantidad) })
            .ToDictionaryAsync(x => x.Clave, x => x.Cantidad);

        var filas = stockFuente.GroupBy(s => s.Almacen)
            .Select(g => new FilaAlmacen(g.Key, almacenes.GetValueOrDefault(g.Key, g.Key), g.Sum(s => s.Cantidad),
                g.Where(s => stockRechazado.Contains(s.Clave)).Sum(s => s.Cantidad), stockSbi.GetValueOrDefault(g.Key)))
            .Concat(stockSbi.Keys.Where(k => stockFuente.All(s => s.Almacen != k))
                .Select(k => new FilaAlmacen(k, almacenes.GetValueOrDefault(k, k), 0, 0, stockSbi[k])))
            .OrderByDescending(f => f.Fuente).ThenBy(f => f.Nombre)
            .ToList();

        var productosCuadran = productosFuente - productosRechazados == productosSbi;
        var lotesCuadran = lotesFuente - lotesRechazados == lotesSbi;
        var todoCuadra = productosCuadran && lotesCuadran && filas.All(f => f.Cuadra);

        var informe = Informe(carga.Id, carga.FechaFin ?? carga.FechaInicio, productosFuente, productosRechazados, productosSbi,
            lotesFuente, lotesRechazados, lotesSbi, filas, todoCuadra);
        var ruta = Path.Combine(ComandoAnalizar.RaizSolucion(), "docs", "latgroup", $"conciliacion_{DateTime.Now:yyyyMMdd}.md");
        Directory.CreateDirectory(Path.GetDirectoryName(ruta)!);
        await File.WriteAllTextAsync(ruta, informe, new UTF8Encoding(false));

        using var bitacora = new Bitacora("conciliar");
        bitacora.Linea($"Conciliación contra la carga {carga.Id}");
        bitacora.Linea($"Productos: fuente {productosFuente:N0} − rechazados {productosRechazados:N0} = {productosFuente - productosRechazados:N0} · SBI {productosSbi:N0} · {(productosCuadran ? "cuadra" : "NO CUADRA")}");
        bitacora.Linea($"Lotes: fuente {lotesFuente:N0} − rechazados {lotesRechazados:N0} = {lotesFuente - lotesRechazados:N0} · SBI {lotesSbi:N0} · {(lotesCuadran ? "cuadra" : "NO CUADRA")}");
        bitacora.Linea($"Unidades por almacén: {filas.Count(f => f.Cuadra)} de {filas.Count} almacenes cuadran " +
                       $"(fuente {filas.Sum(f => f.Fuente):N2}, rechazadas {filas.Sum(f => f.Rechazadas):N2}, SBI {filas.Sum(f => f.Sbi):N2})");
        bitacora.Linea(todoCuadra ? "Resultado: la conciliación cuadra." : "Resultado: hay diferencias; revisa el informe.");
        bitacora.Linea($"Informe: {ruta}");
        return todoCuadra ? Programa.Correcto : Programa.CargaFallida;
    }

    private static async Task<long> ContarAsync(MySqlConnection conexion, string sql, ParametrosExtraccion parametros)
    {
        await using var comando = ConsultasLatgroup.CrearComando(conexion, $"SELECT COUNT(*) FROM ({ConsultasLatgroup.SinComentarios(sql)}) AS q", parametros);
        return Convert.ToInt64(await comando.ExecuteScalarAsync());
    }

    private static string Informe(int idCarga, DateTime fechaCarga, long productosFuente, int productosRechazados, int productosSbi,
        long lotesFuente, int lotesRechazados, int lotesSbi, IReadOnlyList<FilaAlmacen> filas, bool todoCuadra)
    {
        string N(decimal v) => v.ToString("N2", Cultura);
        string E(long v) => v.ToString("N0", Cultura);
        var sb = new StringBuilder();
        sb.AppendLine($"# Conciliación latgroup → PharmaElite_SBI · {DateTime.Now.ToString("dd/MM/yyyy HH:mm", Cultura)}");
        sb.AppendLine();
        sb.AppendLine($"Carga conciliada: {idCarga} (completada el {fechaCarga.ToString("dd/MM/yyyy HH:mm", Cultura)}). Solo cantidades; sin datos personales ni costos.");
        sb.AppendLine("Esperado = fuente − filas rechazadas en esa carga (cada rechazo está en `etl.rechazo` con su motivo).");
        sb.AppendLine();
        sb.AppendLine($"**Resultado: {(todoCuadra ? "la conciliación cuadra" : "hay diferencias")}.**");
        sb.AppendLine();
        sb.AppendLine("| Concepto | Fuente | Rechazados | Esperado | SBI | Cuadra |");
        sb.AppendLine("|---|---:|---:|---:|---:|:-:|");
        sb.AppendLine($"| Productos | {E(productosFuente)} | {E(productosRechazados)} | {E(productosFuente - productosRechazados)} | {E(productosSbi)} | {(productosFuente - productosRechazados == productosSbi ? "Sí" : "No")} |");
        sb.AppendLine($"| Lotes | {E(lotesFuente)} | {E(lotesRechazados)} | {E(lotesFuente - lotesRechazados)} | {E(lotesSbi)} | {(lotesFuente - lotesRechazados == lotesSbi ? "Sí" : "No")} |");
        sb.AppendLine($"| Unidades en stock | {N(filas.Sum(f => f.Fuente))} | {N(filas.Sum(f => f.Rechazadas))} | {N(filas.Sum(f => f.Esperado))} | {N(filas.Sum(f => f.Sbi))} | {(filas.All(f => f.Cuadra) ? "Sí" : "No")} |");
        sb.AppendLine();
        sb.AppendLine("## Unidades por almacén");
        sb.AppendLine();
        sb.AppendLine("| Almacén | Fuente | Rechazadas | Esperado | SBI | Cuadra |");
        sb.AppendLine("|---|---:|---:|---:|---:|:-:|");
        foreach (var f in filas)
        {
            sb.AppendLine($"| {f.Nombre} | {N(f.Fuente)} | {N(f.Rechazadas)} | {N(f.Esperado)} | {N(f.Sbi)} | {(f.Cuadra ? "Sí" : "No")} |");
        }

        return sb.ToString();
    }
}
