using SBI.Infraestructura.Latgroup;

namespace SBI.Pruebas.Latgroup;

[Trait(TiposPrueba.Clave, TiposPrueba.Unitaria)]
public class ClasificadorTablasPruebas
{
    [Theory]
    [InlineData("productos", ClaseTabla.Producto)]
    [InlineData("lotes", ClaseTabla.Lote)]
    [InlineData("karprxla", ClaseTabla.Stock)]
    [InlineData("almacen", ClaseTabla.Almacen)]
    [InlineData("laboratorio", ClaseTabla.Catalogo)]
    [InlineData("movidxl", ClaseTabla.Movimiento)]
    [InlineData("personas", ClaseTabla.Sensible)]
    [InlineData("vcliente", ClaseTabla.Sensible)]
    [InlineData("usuarios", ClaseTabla.Sensible)]
    [InlineData("pacienteseguro", ClaseTabla.Sensible)]
    [InlineData("kardexv", ClaseTabla.Sensible)]
    [InlineData("listapreciopro", ClaseTabla.VentasYFinanzas)]
    [InlineData("distrito", ClaseTabla.Otra)]
    public void ClasificaLasTablasDeLatgroup(string tabla, ClaseTabla esperada)
    {
        Assert.Equal(esperada, ClasificadorTablas.Clasificar(tabla));
    }

    [Theory]
    [InlineData("stock_por_sede", ClaseTabla.Stock)]
    [InlineData("detalle_lote_compra", ClaseTabla.Lote)]
    [InlineData("empleado_area", ClaseTabla.Sensible)]
    public void ClasificaTablasNuevasPorNombre(string tabla, ClaseTabla esperada)
    {
        Assert.Equal(esperada, ClasificadorTablas.Clasificar(tabla));
    }

    [Fact]
    public void TablaConColumnasDePersonaEsSensible()
    {
        Assert.Equal(ClaseTabla.Sensible, ClasificadorTablas.Clasificar("vecabfa", ["idcompania", "idpersona", "total"]));
        Assert.Equal(ClaseTabla.VentasYFinanzas, ClasificadorTablas.Clasificar("vecabfa", ["idcompania", "total"]));
    }
}
