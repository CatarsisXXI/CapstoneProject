using System.Collections.Concurrent;
using System.Reflection;

namespace SBI.Dominio.Comun;

/// <summary>Código con el que se guarda un valor de enumeración en la base (por ejemplo, «LATGROUP»).</summary>
[AttributeUsage(AttributeTargets.Field)]
public sealed class CodigoBdAttribute(string codigo, string? texto = null) : Attribute
{
    public string Codigo { get; } = codigo;

    /// <summary>Texto para la interfaz; si falta, se usa el código.</summary>
    public string Texto { get; } = texto ?? codigo;
}

/// <summary>Conversión entre enumeraciones y sus códigos de base de datos.</summary>
public static class CodigoBd
{
    private static readonly ConcurrentDictionary<Type, (Dictionary<Enum, (string Codigo, string Texto)> PorValor, Dictionary<string, Enum> PorCodigo)> Cache = new();

    public static string Codigo<T>(T valor) where T : struct, Enum => Mapa(typeof(T)).PorValor[valor].Codigo;

    public static string Texto<T>(T valor) where T : struct, Enum => Mapa(typeof(T)).PorValor[valor].Texto;

    public static T Desde<T>(string codigo) where T : struct, Enum =>
        Mapa(typeof(T)).PorCodigo.TryGetValue(codigo, out var valor)
            ? (T)valor
            : throw new ArgumentException($"Código «{codigo}» no válido para {typeof(T).Name}.", nameof(codigo));

    public static IReadOnlyList<string> Codigos<T>() where T : struct, Enum =>
        Mapa(typeof(T)).PorValor.Values.Select(v => v.Codigo).ToList();

    private static (Dictionary<Enum, (string Codigo, string Texto)> PorValor, Dictionary<string, Enum> PorCodigo) Mapa(Type tipo) =>
        Cache.GetOrAdd(tipo, t =>
        {
            var porValor = new Dictionary<Enum, (string, string)>();
            var porCodigo = new Dictionary<string, Enum>(StringComparer.OrdinalIgnoreCase);
            foreach (var campo in t.GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                var valor = (Enum)campo.GetValue(null)!;
                var atributo = campo.GetCustomAttribute<CodigoBdAttribute>();
                var codigo = atributo?.Codigo ?? campo.Name;
                porValor[valor] = (codigo, atributo?.Texto ?? codigo);
                porCodigo[codigo] = valor;
            }

            return (porValor, porCodigo);
        });
}
