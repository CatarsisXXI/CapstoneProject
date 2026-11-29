using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SBI.Infraestructura.Datos;

namespace SBI.Pruebas.Infraestructura;

/// <summary>Consultas SQL directas dentro de la transacción en curso del contexto.</summary>
internal static class ConsultaSql
{
    public static async Task<List<Dictionary<string, object?>>> FilasAsync(SbiDbContext db, string sql, params (string Nombre, object? Valor)[] parametros)
    {
        var conexion = db.Database.GetDbConnection();
        if (conexion.State != System.Data.ConnectionState.Open)
        {
            await db.Database.OpenConnectionAsync();
        }

        await using var comando = conexion.CreateCommand();
        comando.CommandText = sql;
        comando.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
        foreach (var (nombre, valor) in parametros)
        {
            var parametro = comando.CreateParameter();
            parametro.ParameterName = nombre;
            parametro.Value = valor ?? DBNull.Value;
            comando.Parameters.Add(parametro);
        }

        await using DbDataReader lector = await comando.ExecuteReaderAsync();
        var filas = new List<Dictionary<string, object?>>();
        while (await lector.ReadAsync())
        {
            var fila = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < lector.FieldCount; i++)
            {
                fila[lector.GetName(i)] = lector.IsDBNull(i) ? null : lector.GetValue(i);
            }

            filas.Add(fila);
        }

        return filas;
    }

    public static async Task<T?> EscalarAsync<T>(SbiDbContext db, string sql, params (string Nombre, object? Valor)[] parametros)
    {
        var filas = await FilasAsync(db, sql, parametros);
        var valor = filas.Count == 0 ? null : filas[0].Values.FirstOrDefault();
        return valor is null ? default : (T)Convert.ChangeType(valor, Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T));
    }
}
