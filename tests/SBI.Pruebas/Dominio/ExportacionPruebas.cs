using ClosedXML.Excel;
using SBI.Infraestructura.Consultas;
using SBI.Infraestructura.Exportacion;
using SBI.Web.Modelos;
using SBI.Web.Servicios;

namespace SBI.Pruebas.Dominio;

/// <summary>Exportación a Excel (HU12, DD51): el archivo, las columnas de cada reporte y los costos según el permiso.</summary>
[Trait(TiposPrueba.Clave, TiposPrueba.Unitaria)]
public class ExportacionPruebas
{
    private static ReporteExportacion Ejemplo() => new(
        "R99 · Reporte de prueba",
        ["Pharma Elite S.A.C.", "Filtros: sin filtros"],
        [new IndicadorExportacion("Productos", "2", "con stock")],
        [new ColumnaExportacion("Código"), new ColumnaExportacion("Cantidad"), new ColumnaExportacion("Vence"), new ColumnaExportacion("Valor", "\"S/\" #,##0.00")],
        [["A-1", 12m, new DateOnly(2027, 3, 31), 18.5m], ["B-2", 3.25m, null, 4m]]);

    [Fact]
    public void ElArchivoTieneTituloEncabezadoIndicadoresYLaTablaConSusTipos()
    {
        using var libro = new XLWorkbook(new MemoryStream(ExportadorExcel.Generar(Ejemplo())));
        var hoja = libro.Worksheet(1);

        Assert.Equal("R99 · Reporte de prueba", hoja.Cell(1, 1).GetString());
        Assert.Equal("Filtros: sin filtros", hoja.Cell(3, 1).GetString());
        var indicador = hoja.CellsUsed().Single(c => c.GetString() == "Productos");
        Assert.Equal("2", indicador.CellRight().GetString());
        var cabecera = hoja.CellsUsed().Single(c => c.GetString() == "Código");
        Assert.Equal(["Código", "Cantidad", "Vence", "Valor"], Enumerable.Range(0, 4).Select(i => cabecera.CellRight(i).GetString()));
        var fila = cabecera.CellBelow();
        Assert.Equal("A-1", fila.GetString());
        Assert.Equal(12m, fila.CellRight(1).GetValue<decimal>());
        Assert.Equal(new DateTime(2027, 3, 31), fila.CellRight(2).GetDateTime());
        Assert.Equal(18.5m, fila.CellRight(3).GetValue<decimal>());
        Assert.True(fila.CellBelow().CellRight(2).IsEmpty());
        Assert.NotNull(hoja.AutoFilter);
    }

    private static StockProductoFila Producto(string codigo) => new()
    {
        Codigo = codigo, Nombre = $"Producto {codigo}", Categoria = "Analgésicos", UnidadMedida = "UND", StockTotal = 10, StockDisponible = 8,
        StockMinimo = 5, Estado = "Normal", Lotes = 1, ValorDisponible = 12
    };

    [Fact]
    public void SinPermisoDeCostosLasColumnasEnSolesNoSeExportan()
    {
        var (sin, filasSin) = ExportacionReportes.Stock([Producto("X")], verCostos: false);
        var (con, filasCon) = ExportacionReportes.Stock([Producto("X")], verCostos: true);

        Assert.DoesNotContain(sin, c => c.Titulo.Contains("Valor", StringComparison.Ordinal));
        Assert.Contains(con, c => c.Titulo == "Valor disponible");
        Assert.Equal(sin.Count, filasSin[0].Count);
        Assert.Equal(con.Count, filasCon[0].Count);
        Assert.Equal(12m, filasCon[0][^1]);
    }

    [Fact]
    public void ElNombreDelArchivoNoTieneTildesNiEspacios()
    {
        Assert.Equal("R02_bajo-minimo-y-sin-stock_20261128-0930.xlsx",
            ExportacionReportes.NombreArchivo("R02", "Bajo mínimo y sin stock", new DateTime(2026, 11, 28, 9, 30, 0)));
    }

    [Fact]
    public void LosFiltrosSeDescribenConLosNombresDeLosCatalogos()
    {
        var opciones = new OpcionesFiltro([new Opcion(1, "Analgésicos")], [new Opcion(2, "Droguería Sur")], [], [new Opcion(3, "Principal")]);

        Assert.Equal("Categoría: Analgésicos · Almacén: Principal · Texto: «para»",
            ExportacionReportes.Filtros(opciones, 1, almacen: 3, otros: [null, "Texto: «para»"]));
        Assert.Equal("sin filtros (todos los productos)", ExportacionReportes.Filtros(opciones));
    }

    [Fact]
    public void LosIndicadoresDeLaPantallaPasanAlArchivo()
    {
        var indicadores = ExportacionReportes.Indicadores([new Indicador("R01-1", "Productos", "151", Detalle: "con los filtros")]);

        Assert.Equal([new IndicadorExportacion("Productos", "151", "con los filtros")], indicadores);
        Assert.True(ExportacionReportes.EsExcel("XLSX"));
        Assert.False(ExportacionReportes.EsExcel("pdf"));
    }
}
