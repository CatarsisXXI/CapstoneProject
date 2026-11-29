using System.Globalization;
using MySqlConnector;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Cargas;

namespace SBI.Infraestructura.Latgroup;

/// <summary>
/// Lee latgroup con las consultas de Consultas/*.sql (solo SELECT). Antes de leer verifica que la
/// cuenta sea de solo lectura (DD15).
/// </summary>
public sealed class FuenteLatgroup(string cadenaConexion, string directorioConsultas, ParametrosExtraccion parametros, TipoCarga tipo)
    : IFuenteInventario
{
    public string Descripcion => "latgroup";

    public TipoCarga Tipo { get; } = tipo;

    public ParametrosExtraccion Parametros { get; } = parametros;

    public async Task<DatosFuente> LeerAsync(CancellationToken ct = default)
    {
        var consultas = ConsultasLatgroup.Cargar(directorioConsultas);
        try
        {
            var privilegios = await new AnalizadorLatgroup(cadenaConexion).VerificarPrivilegiosAsync(ct);
            if (!privilegios.EsSoloLectura)
            {
                throw new CuentaNoSoloLecturaException(privilegios);
            }

            await using var conexion = new MySqlConnection(cadenaConexion);
            await conexion.OpenAsync(ct);

            var datos = new DatosFuente();
            foreach (var consulta in consultas)
            {
                await using var comando = ConsultasLatgroup.CrearComando(conexion, consulta.Sql, Parametros);
                await using var lector = await comando.ExecuteReaderAsync(ct);
                var columnas = Enumerable.Range(0, lector.FieldCount).Select(lector.GetName).ToList();
                var tabla = new TablaFuente(columnas);
                var fila = 0;
                while (await lector.ReadAsync(ct))
                {
                    var valores = new string?[columnas.Count];
                    for (var i = 0; i < columnas.Count; i++)
                    {
                        valores[i] = Texto(lector.IsDBNull(i) ? null : lector.GetValue(i));
                    }

                    tabla.Agregar(++fila, valores);
                }

                datos.Entidades[consulta.Entidad] = tabla;
            }

            return datos;
        }
        catch (MySqlException ex)
        {
            throw new ErrorFuenteException($"No se pudo leer latgroup: {ex.Message}", ex);
        }
    }

    private static string? Texto(object? valor) => valor switch
    {
        null => null,
        DateTime f => f.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateOnly f => f.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        byte[] b => System.Text.Encoding.UTF8.GetString(b),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => valor.ToString()
    };
}
