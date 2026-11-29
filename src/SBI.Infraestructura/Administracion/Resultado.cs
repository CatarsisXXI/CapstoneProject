namespace SBI.Infraestructura.Administracion;

/// <summary>
/// Resultado de una operación de mantenimiento: éxito con mensaje, o errores por campo para mostrarlos
/// junto al campo correspondiente (HU17 CA2). La clave vacía es un error general.
/// </summary>
public sealed class Resultado
{
    private readonly Dictionary<string, List<string>> errores = new(StringComparer.Ordinal);

    public bool Exito => errores.Count == 0;
    public string? Mensaje { get; private set; }
    public int? Id { get; private set; }
    public IReadOnlyDictionary<string, List<string>> Errores => errores;

    public static Resultado Correcto(string mensaje, int? id = null) => new() { Mensaje = mensaje, Id = id };

    public static Resultado Error(string mensaje, string campo = "") => new Resultado().Agregar(campo, mensaje);

    public Resultado Agregar(string campo, string mensaje)
    {
        if (!errores.TryGetValue(campo, out var lista))
        {
            lista = [];
            errores[campo] = lista;
        }

        lista.Add(mensaje);
        return this;
    }

    public string Resumen => Exito ? Mensaje ?? string.Empty : string.Join(" ", errores.Values.SelectMany(e => e));
}
