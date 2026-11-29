using System.Text.RegularExpressions;
using SBI.Infraestructura.Latgroup;

namespace SBI.Pruebas.Latgroup;

/// <summary>Las consultas de extracción solo leen y no trasladan datos excluidos (HU21 CA5).</summary>
[Trait(TiposPrueba.Clave, TiposPrueba.Unitaria)]
public partial class ConsultasExtraccionPruebas
{
    /// <summary>Columnas y tablas que nunca se extraen: precios de venta, datos personales y de contacto, usuarios.</summary>
    private static readonly string[] Excluidas =
    [
        "pventa", "precio_minimo", "listaprecio", "listapreciopro", "listapreciocli", "apellidos", "nombres",
        "tcelular", "tcasa", "toficina", "telefonos", "email", "correo", "contacto", "montolineacredito",
        "idvendedor", "usuarios", "usuario_crea", "usuario_modifica", "clave", "password", "vcliente",
        "vecabfa", "vedetfa", "pedicab", "felectronica", "persdire", "idpersona_cliente"
    ];

    public static TheoryData<string> Archivos()
    {
        var datos = new TheoryData<string>();
        foreach (var archivo in Directory.GetFiles(DirectorioConsultas(), "*.sql").OrderBy(a => a))
        {
            datos.Add(Path.GetFileName(archivo));
        }

        return datos;
    }

    [Fact]
    public void HU21_CA5_ExistenLasConsultasDeCadaEntidad()
    {
        var entidades = ConsultasLatgroup.Cargar(DirectorioConsultas()).Select(c => c.Entidad).ToList();

        Assert.Equal(
            ["categoria", "laboratorio", "unidad_medida", "proveedor", "almacen", "producto", "lote", "stock", "movimiento"],
            entidades);
    }

    [Theory]
    [MemberData(nameof(Archivos))]
    public void HU21_CA5_ConsultaSoloLee(string archivo)
    {
        var sql = ConsultasLatgroup.SinComentarios(File.ReadAllText(Path.Combine(DirectorioConsultas(), archivo)));

        Assert.StartsWith("SELECT", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotMatch(Escritura(), sql);
        Assert.DoesNotContain(";", sql);
    }

    [Theory]
    [MemberData(nameof(Archivos))]
    public void HU21_CA5_ConsultaNoContieneColumnasExcluidas(string archivo)
    {
        var sql = ConsultasLatgroup.SinComentarios(File.ReadAllText(Path.Combine(DirectorioConsultas(), archivo)));

        foreach (var excluida in Excluidas)
        {
            Assert.False(Regex.IsMatch(sql, $@"\b{Regex.Escape(excluida)}\b", RegexOptions.IgnoreCase),
                $"{archivo} contiene la columna o tabla excluida «{excluida}».");
        }
    }

    [Fact]
    public void HU21_CA5_EntidadSeDeduceDelNombreDelArchivo()
    {
        Assert.Equal("unidad_medida", ConsultasLatgroup.EntidadDesdeArchivo("03_unidad_medida.sql"));
    }

    private static string DirectorioConsultas() => Path.Combine(AppContext.BaseDirectory, "Consultas");

    [GeneratedRegex(@"\b(INSERT|UPDATE|DELETE|REPLACE|MERGE|CREATE|ALTER|DROP|TRUNCATE|RENAME|GRANT|REVOKE|LOCK|UNLOCK|CALL|HANDLER|LOAD|SET|DO|INTO)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Escritura();
}
