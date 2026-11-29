namespace SBI.Pruebas;

/// <summary>
/// Tipo de cada clase de prueba, como rasgo de xUnit, para ejecutarlas por separado:
/// <c>dotnet test --filter "Tipo=Unitaria"</c>. Las pruebas de aceptación son las funcionales cuyo nombre
/// empieza con el código del criterio (<c>HU02_CA1_…</c>): <c>dotnet test --filter "FullyQualifiedName~_CA"</c>.
/// </summary>
public static class TiposPrueba
{
    public const string Clave = "Tipo";

    /// <summary>Reglas y componentes aislados, sin base de datos ni servidor web.</summary>
    public const string Unitaria = "Unitaria";

    /// <summary>Componentes junto con SQL Server (base PharmaElite_SBI_Test): migraciones, restricciones, procedimientos y cargas.</summary>
    public const string Integracion = "Integracion";

    /// <summary>Pantallas de la aplicación web de punta a punta: criterios de aceptación de cada historia.</summary>
    public const string Funcional = "Funcional";

    /// <summary>No funcional: permisos por perfil, cabeceras de seguridad, bloqueo de cuenta e indicadores arriba (RNF11).</summary>
    public const string Seguridad = "Seguridad";

    /// <summary>No funcional: usuarios concurrentes y tiempos de respuesta (RNF05).</summary>
    public const string Carga = "Carga";

    /// <summary>No funcional: la concurrencia sube por etapas (10, 25 y 50 usuarios); todas las solicitudes deben responder sin errores.</summary>
    public const string Estres = "Estres";

    /// <summary>Funcionales en un navegador real (Microsoft Edge controlado con Selenium WebDriver) sobre la aplicación en Kestrel.</summary>
    public const string Selenium = "Selenium";
}

/// <summary>Toda clase de prueba declara su tipo, para que la ejecución por tipo no deje pruebas fuera.</summary>
[Trait(TiposPrueba.Clave, TiposPrueba.Unitaria)]
public class OrganizacionPruebas
{
    [Fact]
    public void CadaClaseDePruebaDeclaraSuTipo()
    {
        var validos = new[]
        {
            TiposPrueba.Unitaria, TiposPrueba.Integracion, TiposPrueba.Funcional, TiposPrueba.Seguridad, TiposPrueba.Carga,
            TiposPrueba.Estres, TiposPrueba.Selenium
        };
        var clases = typeof(TiposPrueba).Assembly.GetTypes()
            .Where(t => t.GetMethods().Any(m => m.GetCustomAttributes(typeof(FactAttribute), true).Length > 0))
            .ToList();

        var sinTipo = clases.Where(t => !t.GetCustomAttributesData().Any(a =>
                a.AttributeType == typeof(TraitAttribute) && (string?)a.ConstructorArguments[0].Value == TiposPrueba.Clave
                && validos.Contains((string?)a.ConstructorArguments[1].Value)))
            .Select(t => t.Name).ToList();

        Assert.True(clases.Count > 25);
        Assert.True(sinTipo.Count == 0, "Clases de prueba sin tipo: " + string.Join(", ", sinTipo));
    }
}
