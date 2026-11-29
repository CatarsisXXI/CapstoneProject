using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Cargas;
using SBI.Pruebas.Infraestructura;

namespace SBI.Pruebas.Cargas;

/// <summary>Lectura de archivos .xlsx y .csv con la plantilla del Sprint 1.</summary>
[Trait(TiposPrueba.Clave, TiposPrueba.Unitaria)]
public class FuenteArchivoPruebas
{
    private const string Cabecera =
        "codigo_producto;nombre_producto;categoria;presentacion;unidad_medida;laboratorio;codigo_proveedor;proveedor;" +
        "ruc_proveedor;almacen;lote;fecha_vencimiento;stock_actual;stock_minimo;stock_maximo;costo_unitario";

    public static string Muestra(string archivo)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var ruta = Path.Combine(dir.FullName, "referencia", "sbi-python", "datos", "muestras", archivo);
            if (File.Exists(ruta))
            {
                return ruta;
            }
        }

        throw new FileNotFoundException($"No se encontró la muestra {archivo}.");
    }

    private static Task<DatosFuente> LeerCsv(string contenido, string nombre = "inventario.csv") =>
        new FuenteArchivo(Encoding.UTF8.GetBytes(contenido), nombre).LeerAsync();

    [Fact]
    public async Task LeeLaMuestraExcelDelSprint1()
    {
        var datos = await new FuenteArchivo(await File.ReadAllBytesAsync(Muestra("inventario_muestra.xlsx")), "inventario_muestra.xlsx").LeerAsync();

        var tabla = datos.Entidades["inventario"];
        Assert.True(tabla.Filas.Count > 50);
        Assert.Equal(FuenteArchivo.Columnas, tabla.Columnas);
        Assert.Equal(2, tabla.Filas[0].Fila);
        Assert.Equal("PE-0001", tabla.Filas[0].Valores[0]);
    }

    [Fact]
    public async Task CsvConPuntoYComaComillasYCabecerasConTildes()
    {
        var contenido = Cabecera.Replace("codigo_producto", "Código Producto").Replace("stock_minimo", "Stock-Mínimo") + "\r\n" +
                        "P1;\"Paracetamol; 500 mg\";Analgésicos;;UND;;;;;Central;L1;31/12/2027;10;1;20;2,5\r\n" +
                        ";;;;;;;;;;;;;;;\r\n" +
                        "P2;\"Jarabe \"\"infantil\"\"\";Jarabes;;UND;;;;;Central;L2;;5;1;20;1.5\r\n";

        var tabla = (await LeerCsv(contenido)).Entidades["inventario"];

        Assert.Equal(2, tabla.Filas.Count);
        Assert.Equal("Paracetamol; 500 mg", tabla.Filas[0].Valores[1]);
        Assert.Equal("1", tabla.Filas[0].Valores[13]);
        Assert.Equal("Jarabe \"infantil\"", tabla.Filas[1].Valores[1]);
        Assert.Equal(4, tabla.Filas[1].Fila);
    }

    [Fact]
    public async Task CsvConComaYCodificacionLatin1()
    {
        var contenido = Cabecera.Replace(';', ',') + "\nP1,Ácido fólico,Vitaminas,,UND,,,,,Central,L1,,10,1,20,2.5\n";

        var datos = await new FuenteArchivo(Encoding.Latin1.GetBytes(contenido), "inventario.csv").LeerAsync();

        Assert.Equal("Ácido fólico", datos.Entidades["inventario"].Filas[0].Valores[1]);
    }

    [Fact]
    public async Task HU13_CA2_EstructuraInvalidaIndicaLasColumnasFaltantes()
    {
        var contenido = await File.ReadAllBytesAsync(Muestra("inventario_estructura_invalida.csv"));

        var error = await Assert.ThrowsAsync<ErrorEstructuraException>(() => new FuenteArchivo(contenido, "x.csv").LeerAsync());

        Assert.StartsWith("Faltan columnas obligatorias: codigo_producto, nombre_producto", error.Message);
    }

    [Theory]
    [InlineData("inventario.pdf", "hola", "Formato no admitido. Usa un archivo .xlsx o .csv.")]
    [InlineData("inventario.xlsx", "no es un excel", "El archivo Excel está dañado o no se puede leer.")]
    [InlineData("inventario.csv", "", "El archivo está vacío.")]
    [InlineData("inventario.csv", Cabecera, "El archivo no contiene filas de datos.")]
    public async Task HU13_CA2_ArchivoQueNoSePuedeProcesar(string nombre, string contenido, string mensaje)
    {
        var error = await Assert.ThrowsAsync<ErrorEstructuraException>(() => LeerCsv(contenido, nombre));

        Assert.Equal(mensaje, error.Message);
    }

    [Theory]
    [InlineData("Código de Producto", "codigo_de_producto")]
    [InlineData("  STOCK-MÍNIMO ", "stock_minimo")]
    [InlineData("fecha  vencimiento", "fecha_vencimiento")]
    public void NormalizaLasCabecerasComoElSprint1(string cabecera, string esperado)
    {
        Assert.Equal(esperado, FuenteArchivo.NormalizarCabecera(cabecera));
    }
}

/// <summary>Importación de archivos con el mismo proceso de carga (HU13).</summary>
[Collection(ColeccionBaseDatos.Nombre)]
[Trait(TiposPrueba.Clave, TiposPrueba.Integracion)]
public class ImportacionArchivoPruebas(BaseDatosPrueba bd) : IAsyncLifetime
{
    public Task InitializeAsync() => bd.LimpiarDatosOperativosAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<ResumenCarga> ImportarAsync(string archivo)
    {
        await using var db = bd.CrearContexto();
        var fuente = new FuenteArchivo(await File.ReadAllBytesAsync(FuenteArchivoPruebas.Muestra(archivo)), archivo);
        return await new CargaServicio(db, NullLogger<CargaServicio>.Instance).EjecutarAsync(fuente, new OpcionesCarga(false, UsuarioSistema: "pruebas"));
    }

    [Fact]
    public async Task HU13_CA1_ArchivoValidoActualizaElInventario()
    {
        var r = await ImportarAsync("inventario_muestra.xlsx");

        Assert.Equal(EstadoCarga.Completada, r.Estado);
        Assert.Equal(0, r.FilasRechazadas);
        Assert.NotNull(r.IdCorte);
        await using var db = bd.CrearContexto();
        Assert.Equal(56, await db.Productos.CountAsync(p => p.Origen == OrigenDato.Archivo));
        Assert.Equal(r.FilasLeidas, await db.Stocks.CountAsync());
        Assert.Equal(2, await db.Almacenes.CountAsync());
        Assert.True(await db.Proveedores.AnyAsync(p => p.Ruc == "20512345671"));
        var carga = await db.Cargas.SingleAsync(c => c.Id == r.IdCarga);
        Assert.Equal("inventario_muestra.xlsx", carga.Origen);
        Assert.Equal(TipoCarga.Archivo, carga.Tipo);
        Assert.NotNull(carga.FechaFin);
    }

    [Fact]
    public async Task HU13_CA1_ReimportarElMismoArchivoNoDuplica()
    {
        await ImportarAsync("inventario_muestra.xlsx");
        var segunda = await ImportarAsync("inventario_muestra.xlsx");

        Assert.Equal(EstadoCarga.Completada, segunda.Estado);
        Assert.Equal(0, segunda.FilasInsertadas);
        await using var db = bd.CrearContexto();
        Assert.Equal(56, await db.Productos.CountAsync());
    }

    [Fact]
    public async Task HU13_CA2_EstructuraInvalidaNoAlteraLosDatosCargados()
    {
        var primera = await ImportarAsync("inventario_muestra.xlsx");
        await using var antes = bd.CrearContexto();
        var stockAntes = await antes.Stocks.SumAsync(s => s.Cantidad);

        var r = await ImportarAsync("inventario_estructura_invalida.csv");

        Assert.Equal(EstadoCarga.Fallida, r.Estado);
        Assert.Contains("Faltan columnas obligatorias", r.Mensaje);
        await using var db = bd.CrearContexto();
        Assert.Equal(stockAntes, await db.Stocks.SumAsync(s => s.Cantidad));
        Assert.Equal(primera.IdCorte, await db.Cortes.MaxAsync(c => (int?)c.IdCorte));
    }

    [Fact]
    public async Task HU13_FilasConErrorSeRechazanConElMotivoDelSprint1()
    {
        var r = await ImportarAsync("inventario_con_errores.xlsx");

        Assert.Equal(EstadoCarga.Completada, r.Estado);
        Assert.Equal(7, r.FilasRechazadas);
        await using var db = bd.CrearContexto();
        var motivos = string.Join(" ", await db.Rechazos.Where(x => x.IdCarga == r.IdCarga).Select(x => x.Motivo).ToListAsync());
        foreach (var esperado in new[] { "Campo obligatorio vacío", "no numérico", "negativo", "mínimo es mayor", "Fecha de vencimiento inválida", "RUC", "duplicada" })
        {
            Assert.Contains(esperado, motivos);
        }
    }

    [Fact]
    public async Task HU13_ExcesoDeRechazosAnulaLaCargaSinTocarDatos()
    {
        await ImportarAsync("inventario_muestra.xlsx");
        await using var antes = bd.CrearContexto();
        var stockAntes = await antes.Stocks.SumAsync(s => s.Cantidad);

        var r = await ImportarAsync("inventario_mayormente_invalido.xlsx");

        Assert.Equal(EstadoCarga.Fallida, r.Estado);
        Assert.Contains("datos incompletos", r.Mensaje);
        await using var db = bd.CrearContexto();
        Assert.Equal(stockAntes, await db.Stocks.SumAsync(s => s.Cantidad));
    }

    [Fact]
    public async Task HU13_ElArchivoNoModificaProductosAdministradosDesdeLatgroup()
    {
        var fuente = FuenteFalsa.Basica(1);
        fuente.QuitarFilas("producto", _ => true);
        fuente.Producto(1, codigo: "PE-0001");
        await using (var db = bd.CrearContexto())
        {
            await new CargaServicio(db, NullLogger<CargaServicio>.Instance).EjecutarAsync(fuente, new OpcionesCarga(false));
        }

        var r = await ImportarAsync("inventario_muestra.xlsx");

        await using var verificacion = bd.CrearContexto();
        Assert.Contains(await verificacion.Rechazos.Where(x => x.IdCarga == r.IdCarga).Select(x => x.Motivo).ToListAsync(),
            m => m == "El producto se administra desde latgroup; actualízalo mediante la sincronización.");
        Assert.Equal("PRODUCTO 1", await verificacion.Productos.Where(p => p.Codigo == "PE-0001").Select(p => p.Nombre).SingleAsync());
    }
}
