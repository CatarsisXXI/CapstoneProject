using System.Data.Common;
using MySqlConnector;

namespace SBI.Infraestructura.Latgroup;

/// <summary>Se lanza cuando la cuenta de latgroup puede escribir (DD15).</summary>
public sealed class CuentaNoSoloLecturaException(ResultadoPrivilegios resultado) : Exception(resultado.Mensaje)
{
    public ResultadoPrivilegios Resultado { get; } = resultado;
}

/// <summary>
/// Lee la estructura de latgroup desde INFORMATION_SCHEMA. Solo ejecuta SELECT y SHOW; antes de
/// cualquier otra consulta verifica que la cuenta sea de solo lectura.
/// </summary>
public sealed class AnalizadorLatgroup(string cadenaConexion)
{
    public async Task<ResultadoPrivilegios> VerificarPrivilegiosAsync(CancellationToken ct = default)
    {
        await using var conexion = await AbrirAsync(ct);
        return await VerificarPrivilegiosAsync(conexion, ct);
    }

    public async Task<InventarioEsquema> AnalizarAsync(CancellationToken ct = default)
    {
        await using var conexion = await AbrirAsync(ct);

        var privilegios = await VerificarPrivilegiosAsync(conexion, ct);
        if (!privilegios.EsSoloLectura)
        {
            throw new CuentaNoSoloLecturaException(privilegios);
        }

        var basesDatos = conexion.Database;
        var (version, cuenta) = await LeerUnaFilaAsync(conexion, "SELECT VERSION(), CURRENT_USER()", ct,
            l => (l.GetString(0), l.GetString(1)));
        var (charset, collation) = await LeerUnaFilaAsync(conexion,
            "SELECT DEFAULT_CHARACTER_SET_NAME, DEFAULT_COLLATION_NAME FROM INFORMATION_SCHEMA.SCHEMATA WHERE SCHEMA_NAME = @esquema",
            ct, l => (l.GetString(0), l.GetString(1)));

        var columnas = await LeerColumnasAsync(conexion, ct);
        var primarias = await LeerClavesPrimariasAsync(conexion, ct);
        var foraneas = await LeerClavesForaneasAsync(conexion, ct);
        var indices = await LeerIndicesAsync(conexion, ct);

        var tablas = new List<TablaEsquema>();
        const string sqlTablas = """
            SELECT TABLE_NAME, TABLE_TYPE, ENGINE, IFNULL(TABLE_ROWS, 0), TABLE_COLLATION, TABLE_COMMENT
            FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = @esquema ORDER BY TABLE_NAME
            """;
        var filasTablas = await LeerListaAsync(conexion, sqlTablas, ct, l => (
            Nombre: l.GetString(0), Tipo: l.GetString(1), Motor: TextoNulo(l, 2), Filas: Convert.ToInt64(l.GetValue(3)),
            Collation: TextoNulo(l, 4), Comentario: TextoNulo(l, 5)));

        foreach (var t in filasTablas)
        {
            var columnasTabla = columnas.GetValueOrDefault(t.Nombre) ?? [];
            var clase = ClasificadorTablas.Clasificar(t.Nombre, columnasTabla.Select(c => c.Nombre));
            var esTabla = t.Tipo == "BASE TABLE";
            var candidata = esTabla && ClasificadorTablas.EsCandidata(clase);
            long? exactas = esTabla && ClasificadorTablas.SeCuentaExacto(clase) ? await ContarAsync(conexion, t.Nombre, ct) : null;

            tablas.Add(new TablaEsquema(
                t.Nombre, t.Tipo, t.Motor, t.Filas, exactas, t.Collation,
                string.IsNullOrWhiteSpace(t.Comentario) ? null : t.Comentario,
                ClasificadorTablas.Nombre(clase), candidata,
                columnasTabla,
                primarias.GetValueOrDefault(t.Nombre) ?? [],
                foraneas.GetValueOrDefault(t.Nombre) ?? [],
                indices.GetValueOrDefault(t.Nombre) ?? []));
        }

        var vistas = await LeerListaAsync(conexion,
            "SELECT TABLE_NAME FROM INFORMATION_SCHEMA.VIEWS WHERE TABLE_SCHEMA = @esquema ORDER BY TABLE_NAME",
            ct, l => l.GetString(0));
        var rutinas = await LeerListaAsync(conexion,
            "SELECT ROUTINE_NAME, ROUTINE_TYPE FROM INFORMATION_SCHEMA.ROUTINES WHERE ROUTINE_SCHEMA = @esquema ORDER BY ROUTINE_NAME",
            ct, l => new RutinaEsquema(l.GetString(0), l.GetString(1)));
        var disparadores = await LeerListaAsync(conexion,
            "SELECT TRIGGER_NAME, EVENT_OBJECT_TABLE, ACTION_TIMING, EVENT_MANIPULATION FROM INFORMATION_SCHEMA.TRIGGERS WHERE TRIGGER_SCHEMA = @esquema ORDER BY TRIGGER_NAME",
            ct, l => new DisparadorEsquema(l.GetString(0), l.GetString(1), l.GetString(2), l.GetString(3)));

        return new InventarioEsquema(DateTime.Now, version, basesDatos, charset, collation, cuenta,
            privilegios.Grants, tablas, vistas, rutinas, disparadores);
    }

    private async Task<MySqlConnection> AbrirAsync(CancellationToken ct)
    {
        var conexion = new MySqlConnection(cadenaConexion);
        await conexion.OpenAsync(ct);
        return conexion;
    }

    private static async Task<ResultadoPrivilegios> VerificarPrivilegiosAsync(MySqlConnection conexion, CancellationToken ct)
    {
        var grants = await LeerListaAsync(conexion, "SHOW GRANTS FOR CURRENT_USER()", ct, l => l.GetString(0));
        return VerificadorPrivilegios.Evaluar(grants);
    }

    private static async Task<long> ContarAsync(MySqlConnection conexion, string tabla, CancellationToken ct)
    {
        // El nombre proviene de INFORMATION_SCHEMA; se escapa igualmente el acento grave.
        var sql = $"SELECT COUNT(*) FROM `{tabla.Replace("`", "``")}`";
        return await LeerUnaFilaAsync(conexion, sql, ct, l => Convert.ToInt64(l.GetValue(0)));
    }

    private static async Task<Dictionary<string, IReadOnlyList<ColumnaEsquema>>> LeerColumnasAsync(MySqlConnection conexion, CancellationToken ct)
    {
        const string sql = """
            SELECT TABLE_NAME, ORDINAL_POSITION, COLUMN_NAME, COLUMN_TYPE, IS_NULLABLE, COLUMN_KEY,
                   COLUMN_DEFAULT, EXTRA, COLUMN_COMMENT
            FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = @esquema
            ORDER BY TABLE_NAME, ORDINAL_POSITION
            """;
        var filas = await LeerListaAsync(conexion, sql, ct, l => (Tabla: l.GetString(0), Columna: new ColumnaEsquema(
            Convert.ToInt32(l.GetValue(1)), l.GetString(2), l.GetString(3), l.GetString(4) == "YES",
            TextoVacioNulo(l, 5), TextoNulo(l, 6), TextoVacioNulo(l, 7), TextoVacioNulo(l, 8))));
        return filas.GroupBy(f => f.Tabla, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<ColumnaEsquema>)g.Select(f => f.Columna).ToList(), StringComparer.OrdinalIgnoreCase);
    }

    private static async Task<Dictionary<string, IReadOnlyList<string>>> LeerClavesPrimariasAsync(MySqlConnection conexion, CancellationToken ct)
    {
        const string sql = """
            SELECT TABLE_NAME, COLUMN_NAME FROM INFORMATION_SCHEMA.KEY_COLUMN_USAGE
            WHERE TABLE_SCHEMA = @esquema AND CONSTRAINT_NAME = 'PRIMARY'
            ORDER BY TABLE_NAME, ORDINAL_POSITION
            """;
        var filas = await LeerListaAsync(conexion, sql, ct, l => (Tabla: l.GetString(0), Columna: l.GetString(1)));
        return filas.GroupBy(f => f.Tabla, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Select(f => f.Columna).ToList(), StringComparer.OrdinalIgnoreCase);
    }

    private static async Task<Dictionary<string, IReadOnlyList<ClaveForanea>>> LeerClavesForaneasAsync(MySqlConnection conexion, CancellationToken ct)
    {
        const string sql = """
            SELECT TABLE_NAME, CONSTRAINT_NAME, COLUMN_NAME, REFERENCED_TABLE_NAME, REFERENCED_COLUMN_NAME
            FROM INFORMATION_SCHEMA.KEY_COLUMN_USAGE
            WHERE TABLE_SCHEMA = @esquema AND REFERENCED_TABLE_NAME IS NOT NULL
            ORDER BY TABLE_NAME, CONSTRAINT_NAME, ORDINAL_POSITION
            """;
        var filas = await LeerListaAsync(conexion, sql, ct, l => (Tabla: l.GetString(0),
            Clave: new ClaveForanea(l.GetString(1), l.GetString(2), l.GetString(3), l.GetString(4))));
        return filas.GroupBy(f => f.Tabla, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<ClaveForanea>)g.Select(f => f.Clave).ToList(), StringComparer.OrdinalIgnoreCase);
    }

    private static async Task<Dictionary<string, IReadOnlyList<IndiceEsquema>>> LeerIndicesAsync(MySqlConnection conexion, CancellationToken ct)
    {
        const string sql = """
            SELECT TABLE_NAME, INDEX_NAME, NON_UNIQUE, COLUMN_NAME
            FROM INFORMATION_SCHEMA.STATISTICS WHERE TABLE_SCHEMA = @esquema
            ORDER BY TABLE_NAME, INDEX_NAME, SEQ_IN_INDEX
            """;
        var filas = await LeerListaAsync(conexion, sql, ct, l => (Tabla: l.GetString(0), Indice: l.GetString(1),
            Unico: Convert.ToInt32(l.GetValue(2)) == 0, Columna: TextoNulo(l, 3) ?? "(expresión)"));
        return filas.GroupBy(f => f.Tabla, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<IndiceEsquema>)g.GroupBy(f => f.Indice)
                .Select(i => new IndiceEsquema(i.Key, i.First().Unico, i.Select(f => f.Columna).ToList())).ToList(),
                StringComparer.OrdinalIgnoreCase);
    }

    private static async Task<List<T>> LeerListaAsync<T>(MySqlConnection conexion, string sql, CancellationToken ct, Func<DbDataReader, T> mapear)
    {
        await using var comando = CrearComando(conexion, sql);
        await using var lector = await comando.ExecuteReaderAsync(ct);
        var resultado = new List<T>();
        while (await lector.ReadAsync(ct))
        {
            resultado.Add(mapear(lector));
        }

        return resultado;
    }

    private static async Task<T> LeerUnaFilaAsync<T>(MySqlConnection conexion, string sql, CancellationToken ct, Func<DbDataReader, T> mapear)
    {
        var lista = await LeerListaAsync(conexion, sql, ct, mapear);
        return lista.Count > 0 ? lista[0] : throw new InvalidOperationException($"La consulta no devolvió filas: {sql}");
    }

    private static MySqlCommand CrearComando(MySqlConnection conexion, string sql)
    {
        var comando = new MySqlCommand(sql, conexion) { CommandTimeout = 120 };
        if (sql.Contains("@esquema", StringComparison.Ordinal))
        {
            comando.Parameters.AddWithValue("@esquema", conexion.Database);
        }

        return comando;
    }

    private static string? TextoNulo(DbDataReader lector, int i) => lector.IsDBNull(i) ? null : Convert.ToString(lector.GetValue(i));

    private static string? TextoVacioNulo(DbDataReader lector, int i)
    {
        var texto = TextoNulo(lector, i);
        return string.IsNullOrWhiteSpace(texto) ? null : texto;
    }
}
