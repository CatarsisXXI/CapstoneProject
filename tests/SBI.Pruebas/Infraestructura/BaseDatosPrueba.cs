using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SBI.Infraestructura.Datos;

namespace SBI.Pruebas.Infraestructura;

/// <summary>
/// Base PharmaElite_SBI_Test: las pruebas la crean desde cero con las migraciones, arrancan la
/// aplicación (que siembra los datos iniciales) y la eliminan al terminar. El servidor se puede
/// cambiar con la variable de entorno SBI_PRUEBAS_SERVIDOR.
/// </summary>
public sealed class BaseDatosPrueba : IAsyncLifetime
{
    public const string NombreBase = "PharmaElite_SBI_Test";

    public static string Servidor =>
        Environment.GetEnvironmentVariable("SBI_PRUEBAS_SERVIDOR") is { Length: > 0 } s ? s : @"DESKTOP-F1JOSS0\SQLEXPRESS";

    public string CadenaConexion { get; } =
        $"Server={Servidor};Database={NombreBase};Trusted_Connection=True;TrustServerCertificate=True";

    /// <summary>Clave de prueba generada en cada ejecución; cumple la política de contraseñas.</summary>
    public string ClaveAdministrador { get; } = $"Prueba-{Guid.NewGuid():N}"[..18] + "aA1!";

    private FabricaSbi? fabrica;

    public FabricaSbi Fabrica => fabrica ?? throw new InvalidOperationException("La base de pruebas no se inicializó.");

    public SbiDbContext CrearContexto() =>
        new(new DbContextOptionsBuilder<SbiDbContext>().UseSqlServer(CadenaConexion).Options);

    /// <summary>
    /// Deja vacíos los datos operativos (inv, etl y los cortes de dw) para que cada prueba de carga
    /// empiece desde cero. Conserva perfiles, usuarios, parámetros, reportes y calendario.
    /// </summary>
    public async Task LimpiarDatosOperativosAsync()
    {
        await using var db = CrearContexto();
        await db.Database.ExecuteSqlRawAsync("""
            DISABLE TRIGGER ALL ON inv.conteo_detalle;
            DISABLE TRIGGER ALL ON inv.conteo;
            DELETE FROM dw.hecho_inventario; DELETE FROM dw.hecho_conteo; DELETE FROM dw.corte;
            DELETE FROM dw.dim_producto; DELETE FROM dw.dim_almacen; DELETE FROM dw.dim_proveedor;
            DELETE FROM inv.movimiento; DELETE FROM inv.conteo_detalle; DELETE FROM inv.conteo;
            DELETE FROM inv.stock; DELETE FROM inv.lote; DELETE FROM inv.producto;
            DELETE FROM inv.categoria; DELETE FROM inv.laboratorio; DELETE FROM inv.unidad_medida;
            DELETE FROM inv.proveedor; DELETE FROM inv.almacen;
            DELETE FROM etl.diferencia; DELETE FROM etl.rechazo;
            DELETE FROM etl.stg_inventario; DELETE FROM etl.stg_categoria; DELETE FROM etl.stg_laboratorio;
            DELETE FROM etl.stg_unidad_medida; DELETE FROM etl.stg_proveedor; DELETE FROM etl.stg_almacen;
            DELETE FROM etl.stg_producto; DELETE FROM etl.stg_lote; DELETE FROM etl.stg_stock; DELETE FROM etl.stg_movimiento;
            DELETE FROM etl.carga;
            ENABLE TRIGGER ALL ON inv.conteo;
            ENABLE TRIGGER ALL ON inv.conteo_detalle;
            """);
    }

    public async Task InitializeAsync()
    {
        await using (var db = CrearContexto())
        {
            await db.Database.EnsureDeletedAsync();
            await db.Database.MigrateAsync();
        }

        fabrica = new FabricaSbi(this);
        using var cliente = fabrica.CreateClient();
    }

    public async Task DisposeAsync()
    {
        if (fabrica is not null)
        {
            await fabrica.DisposeAsync();
        }

        SqlConnection.ClearAllPools();
        await using var db = CrearContexto();
        await db.Database.EnsureDeletedAsync();
    }
}

/// <summary>
/// Aplicación web apuntando a la base de pruebas. <paramref name="ajustes"/> se aplican como ajustes del host, que
/// Program.cs ya ve al crear el builder (por ejemplo, Seguridad:CookieSegura).
/// </summary>
public sealed class FabricaSbi(BaseDatosPrueba baseDatos, IReadOnlyDictionary<string, string>? ajustes = null) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        foreach (var (clave, valor) in ajustes ?? new Dictionary<string, string>())
        {
            builder.UseSetting(clave, valor);
        }

        builder.ConfigureAppConfiguration((_, configuracion) => configuracion.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Sbi"] = baseDatos.CadenaConexion,
            [InicializadorDatos.ClaveSemilla] = baseDatos.ClaveAdministrador,
            ["BaseDatos:AplicarMigracionesAlIniciar"] = "true",
            ["Seguridad:InicioSesionPorMinuto"] = "100000"
        }));
    }
}

[CollectionDefinition(Nombre)]
public sealed class ColeccionBaseDatos : ICollectionFixture<BaseDatosPrueba>
{
    public const string Nombre = "BaseDatos";
}
