namespace SBI.Infraestructura.Latgroup;

/// <summary>Inventario del esquema de latgroup obtenido de INFORMATION_SCHEMA (sin datos de negocio).</summary>
public sealed record InventarioEsquema(
    DateTime FechaAnalisis,
    string VersionMySql,
    string Base,
    string JuegoCaracteres,
    string Collation,
    string Cuenta,
    IReadOnlyList<string> Grants,
    IReadOnlyList<TablaEsquema> Tablas,
    IReadOnlyList<string> Vistas,
    IReadOnlyList<RutinaEsquema> Rutinas,
    IReadOnlyList<DisparadorEsquema> Disparadores);

public sealed record TablaEsquema(
    string Nombre,
    string Tipo,
    string? Motor,
    long FilasEstimadas,
    long? FilasExactas,
    string? Collation,
    string? Comentario,
    string Clasificacion,
    bool Candidata,
    IReadOnlyList<ColumnaEsquema> Columnas,
    IReadOnlyList<string> ClavePrimaria,
    IReadOnlyList<ClaveForanea> ClavesForaneas,
    IReadOnlyList<IndiceEsquema> Indices);

public sealed record ColumnaEsquema(
    int Posicion,
    string Nombre,
    string Tipo,
    bool Nulo,
    string? Clave,
    string? ValorPorDefecto,
    string? Extra,
    string? Comentario);

public sealed record ClaveForanea(string Nombre, string Columna, string TablaReferenciada, string ColumnaReferenciada);

public sealed record IndiceEsquema(string Nombre, bool Unico, IReadOnlyList<string> Columnas);

public sealed record RutinaEsquema(string Nombre, string Tipo);

public sealed record DisparadorEsquema(string Nombre, string Tabla, string Momento, string Evento);
