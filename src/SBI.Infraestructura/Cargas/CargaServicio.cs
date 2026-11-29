using System.Data;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SBI.Dominio.Comun;
using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Datos;
using SBI.Infraestructura.Latgroup;

namespace SBI.Infraestructura.Cargas;

/// <summary>Quién ejecuta la carga y si es simulada.</summary>
public sealed record OpcionesCarga(bool Simular, int? IdUsuario = null, string? UsuarioSistema = null);

/// <summary>Filas leídas, rechazadas, insertadas y actualizadas de una entidad.</summary>
public sealed record ResumenEntidad(string Entidad, int Leidas, int Rechazadas, int Insertadas, int Actualizadas);

/// <summary>Cantidad de rechazos o advertencias con el mismo motivo (los valores entre «» se agrupan).</summary>
public sealed record ResumenMotivo(string Entidad, Severidad Severidad, string Motivo, int Cantidad);

/// <summary>Resultado de una carga, para la consola y la pantalla «Cargas de datos».</summary>
public sealed record ResumenCarga(
    int IdCarga,
    TipoCarga Tipo,
    EstadoCarga Estado,
    bool Simulada,
    string? Mensaje,
    int FilasLeidas,
    int FilasRechazadas,
    int Advertencias,
    decimal PorcentajeRechazo,
    int FilasInsertadas,
    int FilasActualizadas,
    int Diferencias,
    int? IdCorte,
    IReadOnlyList<ResumenEntidad> Entidades,
    IReadOnlyList<ResumenMotivo> Motivos);

/// <summary>
/// Proceso único de carga (HU13, HU21): etl.carga → staging con SqlBulkCopy en lotes de 5 000 filas →
/// etl.usp_validar_carga → (etl.usp_distribuir_archivo) → etl.usp_aplicar_carga → dw.usp_generar_corte.
/// </summary>
public sealed partial class CargaServicio(SbiDbContext db, ILogger<CargaServicio> log)
{
    public const int TamanoLote = 5000;
    private const int TiempoEspera = 900;

    /// <summary>Entidad de la fuente → tabla de staging, en el orden en que se cargan.</summary>
    public static readonly IReadOnlyDictionary<string, string> TablasStaging = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["inventario"] = "etl.stg_inventario",
        ["categoria"] = "etl.stg_categoria",
        ["laboratorio"] = "etl.stg_laboratorio",
        ["unidad_medida"] = "etl.stg_unidad_medida",
        ["proveedor"] = "etl.stg_proveedor",
        ["almacen"] = "etl.stg_almacen",
        ["producto"] = "etl.stg_producto",
        ["lote"] = "etl.stg_lote",
        ["stock"] = "etl.stg_stock",
        ["movimiento"] = "etl.stg_movimiento"
    };

    public async Task<ResumenCarga> EjecutarAsync(IFuenteInventario fuente, OpcionesCarga opciones, CancellationToken ct = default)
    {
        var carga = new Carga
        {
            Tipo = fuente.Tipo,
            Origen = fuente.Descripcion.Length > 255 ? fuente.Descripcion[..255] : fuente.Descripcion,
            Simulada = opciones.Simular,
            FechaInicio = DateTime.Now,
            IdUsuario = opciones.IdUsuario,
            UsuarioSistema = opciones.UsuarioSistema,
            Estado = EstadoCarga.EnProceso
        };
        db.Cargas.Add(carga);
        await db.SaveChangesAsync(ct);
        log.LogInformation("Carga {IdCarga} iniciada: {Tipo} desde {Origen}", carga.Id, carga.Tipo, carga.Origen);

        DatosFuente datos;
        try
        {
            datos = await fuente.LeerAsync(ct);
        }
        catch (ErrorEstructuraException ex)
        {
            await MarcarFallidaAsync(carga.Id, ex.Message, ct);
            return await ResumirAsync(carga.Id, [], null, ct);
        }
        catch (Exception ex) when (ex is ErrorFuenteException or CuentaNoSoloLecturaException)
        {
            await MarcarFallidaAsync(carga.Id, ex.Message, ct);
            throw;
        }

        var desconocidas = datos.Entidades.Keys.Where(e => !TablasStaging.ContainsKey(e)).ToList();
        if (desconocidas.Count > 0)
        {
            await MarcarFallidaAsync(carga.Id, "La fuente devolvió entidades desconocidas: " + string.Join(", ", desconocidas) + ".", ct);
            return await ResumirAsync(carga.Id, [], null, ct);
        }

        var porEntidad = new List<(string Entidad, int Insertadas, int Actualizadas)>();
        int? idCorte = null;
        var conexion = (SqlConnection)db.Database.GetDbConnection();
        await db.Database.OpenConnectionAsync(ct);
        try
        {
            foreach (var (entidad, tabla) in TablasStaging)
            {
                if (datos.Entidades.TryGetValue(entidad, out var filas))
                {
                    await CopiarAStagingAsync(conexion, carga.Id, tabla, filas, ct);
                }
            }

            await EjecutarProcedimientoAsync(conexion, "etl.usp_validar_carga", carga.Id, null, ct);
            if (fuente.Tipo == TipoCarga.Archivo)
            {
                await EjecutarProcedimientoAsync(conexion, "etl.usp_distribuir_archivo", carga.Id, null, ct);
            }

            var estado = await AplicarAsync(conexion, carga.Id, opciones.Simular, porEntidad, ct);
            if (estado == EstadoCarga.Completada)
            {
                idCorte = await GenerarCorteAsync(conexion, carga.Id, opciones.UsuarioSistema, ct);
            }

            await LimpiarStagingAnteriorAsync(conexion, carga.Id, ct);
        }
        catch (SqlException ex)
        {
            log.LogError(ex, "Error en la carga {IdCarga}", carga.Id);
            await MarcarFallidaAsync(carga.Id, $"Error al procesar la carga; los datos anteriores quedan intactos. {ex.Message}", ct);
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }

        return await ResumirAsync(carga.Id, porEntidad, idCorte, ct);
    }

    private static async Task CopiarAStagingAsync(SqlConnection conexion, int idCarga, string tabla, TablaFuente filas, CancellationToken ct)
    {
        using var datos = new DataTable();
        datos.Columns.Add("id_carga", typeof(int));
        datos.Columns.Add("fila", typeof(int));
        foreach (var columna in filas.Columnas)
        {
            datos.Columns.Add(columna, typeof(string));
        }

        foreach (var (fila, valores) in filas.Filas)
        {
            var registro = datos.NewRow();
            registro[0] = idCarga;
            registro[1] = fila;
            for (var i = 0; i < valores.Length; i++)
            {
                registro[i + 2] = (object?)valores[i] ?? DBNull.Value;
            }

            datos.Rows.Add(registro);
        }

        using var copia = new SqlBulkCopy(conexion)
        {
            DestinationTableName = tabla,
            BatchSize = TamanoLote,
            BulkCopyTimeout = TiempoEspera
        };
        foreach (DataColumn columna in datos.Columns)
        {
            copia.ColumnMappings.Add(columna.ColumnName, columna.ColumnName);
        }

        await copia.WriteToServerAsync(datos, ct);
    }

    private static async Task EjecutarProcedimientoAsync(SqlConnection conexion, string procedimiento, int idCarga, bool? simular, CancellationToken ct)
    {
        await using var comando = Comando(conexion, procedimiento, idCarga, simular);
        await using var lector = await comando.ExecuteReaderAsync(ct);
        while (await lector.NextResultAsync(ct))
        {
        }
    }

    private static async Task<EstadoCarga> AplicarAsync(SqlConnection conexion, int idCarga, bool simular,
        List<(string, int, int)> porEntidad, CancellationToken ct)
    {
        await using var comando = Comando(conexion, "etl.usp_aplicar_carga", idCarga, simular);
        await using var lector = await comando.ExecuteReaderAsync(ct);
        var estado = EstadoCarga.Fallida;
        if (await lector.ReadAsync(ct))
        {
            estado = CodigoBd.Desde<EstadoCarga>(lector.GetString(0));
        }

        if (await lector.NextResultAsync(ct))
        {
            while (await lector.ReadAsync(ct))
            {
                porEntidad.Add((lector.GetString(0), lector.GetInt32(1), lector.GetInt32(2)));
            }
        }

        return estado;
    }

    private static async Task<int?> GenerarCorteAsync(SqlConnection conexion, int idCarga, string? usuario, CancellationToken ct)
    {
        await using var comando = new SqlCommand("dw.usp_generar_corte", conexion) { CommandType = CommandType.StoredProcedure, CommandTimeout = TiempoEspera };
        comando.Parameters.AddWithValue("@id_carga", idCarga);
        comando.Parameters.AddWithValue("@origen", "Carga");
        comando.Parameters.AddWithValue("@usuario", (object?)usuario ?? DBNull.Value);
        var resultado = await comando.ExecuteScalarAsync(ct);
        return resultado is null or DBNull ? null : Convert.ToInt32(resultado);
    }

    /// <summary>Se conserva solo el staging de la última carga (como en el Sprint 1); rechazos y diferencias se guardan siempre.</summary>
    private static async Task LimpiarStagingAnteriorAsync(SqlConnection conexion, int idCarga, CancellationToken ct)
    {
        foreach (var tabla in TablasStaging.Values)
        {
            await using var comando = new SqlCommand($"DELETE FROM {tabla} WHERE id_carga < @id_carga", conexion) { CommandTimeout = TiempoEspera };
            comando.Parameters.AddWithValue("@id_carga", idCarga);
            await comando.ExecuteNonQueryAsync(ct);
        }
    }

    private static SqlCommand Comando(SqlConnection conexion, string procedimiento, int idCarga, bool? simular)
    {
        var comando = new SqlCommand(procedimiento, conexion) { CommandType = CommandType.StoredProcedure, CommandTimeout = TiempoEspera };
        comando.Parameters.AddWithValue("@id_carga", idCarga);
        if (simular is { } s)
        {
            comando.Parameters.AddWithValue("@simular", s);
        }

        return comando;
    }

    private async Task MarcarFallidaAsync(int idCarga, string mensaje, CancellationToken ct)
    {
        var texto = mensaje.Length > 1000 ? mensaje[..1000] : mensaje;
        await db.Cargas.Where(c => c.Id == idCarga)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Estado, EstadoCarga.Fallida)
                .SetProperty(c => c.FechaFin, DateTime.Now)
                .SetProperty(c => c.Mensaje, texto), ct);
        log.LogWarning("Carga {IdCarga} fallida: {Mensaje}", idCarga, texto);
    }

    public async Task<ResumenCarga> ResumirAsync(int idCarga, IReadOnlyList<(string Entidad, int Insertadas, int Actualizadas)> porEntidad,
        int? idCorte, CancellationToken ct = default)
    {
        var carga = await db.Cargas.AsNoTracking().SingleAsync(c => c.Id == idCarga, ct);
        var rechazos = await db.Rechazos.AsNoTracking().Where(r => r.IdCarga == idCarga)
            .Select(r => new { r.Entidad, r.Severidad, r.Motivo }).ToListAsync(ct);
        var diferencias = await db.Diferencias.CountAsync(d => d.IdCarga == idCarga, ct);
        idCorte ??= await db.Cortes.Where(c => c.IdCarga == idCarga).Select(c => (int?)c.IdCorte).FirstOrDefaultAsync(ct);

        var leidas = await ContarStagingAsync(idCarga, ct);
        var entidades = TablasStaging.Keys
            .Where(e => leidas.ContainsKey(e) || porEntidad.Any(p => p.Entidad == e))
            .Select(e =>
            {
                var aplicado = porEntidad.FirstOrDefault(p => p.Entidad == e);
                return new ResumenEntidad(e, leidas.GetValueOrDefault(e),
                    rechazos.Count(r => r.Entidad == e && r.Severidad == Severidad.Rechazo), aplicado.Insertadas, aplicado.Actualizadas);
            })
            .ToList();

        var motivos = rechazos
            .GroupBy(r => (r.Entidad, r.Severidad, Motivo: ValorEntreComillas().Replace(r.Motivo, "«…»")))
            .Select(g => new ResumenMotivo(g.Key.Entidad, g.Key.Severidad, g.Key.Motivo, g.Count()))
            .OrderBy(m => m.Severidad).ThenByDescending(m => m.Cantidad)
            .ToList();

        return new ResumenCarga(carga.Id, carga.Tipo, carga.Estado, carga.Simulada, carga.Mensaje, carga.FilasLeidas, carga.FilasRechazadas,
            carga.Advertencias, carga.PorcentajeRechazo, carga.FilasInsertadas, carga.FilasActualizadas, diferencias, idCorte, entidades, motivos);
    }

    private async Task<Dictionary<string, int>> ContarStagingAsync(int idCarga, CancellationToken ct)
    {
        var resultado = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var conexion = db.Database.GetDbConnection();
        var abierta = conexion.State == ConnectionState.Open;
        if (!abierta)
        {
            await db.Database.OpenConnectionAsync(ct);
        }

        try
        {
            foreach (var (entidad, tabla) in TablasStaging)
            {
                await using var comando = conexion.CreateCommand();
                comando.CommandText = $"SELECT COUNT(*) FROM {tabla} WHERE id_carga = @id_carga";
                var parametro = comando.CreateParameter();
                parametro.ParameterName = "@id_carga";
                parametro.Value = idCarga;
                comando.Parameters.Add(parametro);
                var total = Convert.ToInt32(await comando.ExecuteScalarAsync(ct));
                if (total > 0)
                {
                    resultado[entidad] = total;
                }
            }
        }
        finally
        {
            if (!abierta)
            {
                await db.Database.CloseConnectionAsync();
            }
        }

        return resultado;
    }

    [GeneratedRegex("«[^»]*»")]
    private static partial Regex ValorEntreComillas();
}
