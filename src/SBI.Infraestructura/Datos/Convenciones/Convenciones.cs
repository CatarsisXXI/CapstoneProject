using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SBI.Dominio.Comun;

namespace SBI.Infraestructura.Datos.Convenciones;

/// <summary>Guarda una enumeración con su código de base de datos (<see cref="CodigoBdAttribute"/>).</summary>
public sealed class ConvertidorCodigo<T>() : ValueConverter<T, string>(v => CodigoBd.Codigo(v), s => CodigoBd.Desde<T>(s))
    where T : struct, Enum;

/// <summary>
/// Convención de nombres físicos (MODELO_DATOS): columnas, claves, índices y restricciones en
/// snake_case. Los nombres de tabla y esquema se fijan en cada configuración.
/// </summary>
public static class ConvencionNombres
{
    public static string ASnakeCase(string nombre)
    {
        var sb = new StringBuilder(nombre.Length + 8);
        for (var i = 0; i < nombre.Length; i++)
        {
            var c = nombre[i];
            if (char.IsUpper(c))
            {
                var anteriorMinuscula = i > 0 && (char.IsLower(nombre[i - 1]) || char.IsDigit(nombre[i - 1]));
                var siguienteMinuscula = i + 1 < nombre.Length && char.IsLower(nombre[i + 1]) && i > 0 && char.IsUpper(nombre[i - 1]);
                if (anteriorMinuscula || siguienteMinuscula)
                {
                    sb.Append('_');
                }

                sb.Append(char.ToLowerInvariant(c));
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.ToString();
    }

    public static void Aplicar(ModelBuilder modelBuilder)
    {
        foreach (var entidad in modelBuilder.Model.GetEntityTypes())
        {
            var tabla = entidad.GetTableName() ?? ASnakeCase(entidad.ClrType.Name);
            var objeto = StoreObjectIdentifier.Table(tabla, entidad.GetSchema());

            foreach (var propiedad in entidad.GetProperties())
            {
                if (propiedad.GetColumnName() == propiedad.Name)
                {
                    propiedad.SetColumnName(ASnakeCase(propiedad.Name));
                }
            }

            foreach (var clave in entidad.GetKeys())
            {
                clave.SetName(clave.IsPrimaryKey() ? $"pk_{tabla}" : $"ak_{tabla}_{Columnas(clave.Properties, objeto)}");
            }

            foreach (var fk in entidad.GetForeignKeys())
            {
                var principal = fk.PrincipalEntityType.GetTableName() ?? fk.PrincipalEntityType.ClrType.Name;
                fk.SetConstraintName($"fk_{tabla}_{principal}_{Columnas(fk.Properties, objeto)}");
            }

            foreach (var indice in entidad.GetIndexes())
            {
                indice.SetDatabaseName($"{(indice.IsUnique ? "ux" : "ix")}_{tabla}_{Columnas(indice.Properties, objeto)}");
            }
        }
    }

    private static string Columnas(IEnumerable<IReadOnlyProperty> propiedades, StoreObjectIdentifier objeto) =>
        string.Join("_", propiedades.Select(p => p.GetColumnName(objeto) ?? ASnakeCase(p.Name)));
}
