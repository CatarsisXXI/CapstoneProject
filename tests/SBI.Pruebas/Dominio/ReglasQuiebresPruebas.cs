using SBI.Dominio.Enumeraciones;
using SBI.Dominio.Reglas;

namespace SBI.Pruebas.Dominio;

/// <summary>Regla del Sprint 4: quiebres de stock y disponibilidad (HU08, REQUISITOS §7.12, DD50).</summary>
[Trait(TiposPrueba.Clave, TiposPrueba.Unitaria)]
public class ReglasQuiebresPruebas
{
    [Fact]
    public void UnQuiebreEsElDiaEnQueElStockLlegaACeroDespuesDeHaberTenidoUnidades()
    {
        // Posición 0: día anterior al periodo. Quiebres en las posiciones 2 y 5; días sin stock: 2, 3 y 5.
        var r = ReglasQuiebres.Analizar([5, 5, 0, 0, 3, 0]);

        Assert.Equal(2, r.Quiebres);
        Assert.Equal(3, r.DiasSinStock);
        Assert.True(r.TuvoStock);
        Assert.Equal([2, 5], r.DiasDeQuiebre);
    }

    [Fact]
    public void SiElStockYaEraCeroAlEmpezarElPeriodoNoEsUnQuiebreNuevo()
    {
        var r = ReglasQuiebres.Analizar([0, 0, 5, 5, 0]);

        Assert.Equal(1, r.Quiebres);
        Assert.Equal([4], r.DiasDeQuiebre);
        Assert.Equal(2, r.DiasSinStock);   // posiciones 1 y 4
    }

    [Fact]
    public void ConStockSoloElDiaAnteriorAlPeriodoElPrimerDiaEsQuiebre()
    {
        var r = ReglasQuiebres.Analizar([4, 0, 0]);

        Assert.Equal(1, r.Quiebres);
        Assert.Equal(2, r.DiasSinStock);
        Assert.Equal([1], r.DiasDeQuiebre);
    }

    [Fact]
    public void UnProductoQueNuncaTuvoStockNoSumaQuiebresNiDiasSinStock()
    {
        var r = ReglasQuiebres.Analizar([0, 0, 0, 0]);

        Assert.Equal(0, r.Quiebres);
        Assert.Equal(0, r.DiasSinStock);
        Assert.False(r.TuvoStock);
    }

    [Fact]
    public void ElStockNegativoCuentaComoSinStockYSinDatosNoHayQuiebres()
    {
        Assert.Equal(1, ReglasQuiebres.Analizar([3, -2]).Quiebres);
        Assert.Equal(0, ReglasQuiebres.Analizar([]).Quiebres);
        Assert.Equal(0, ReglasQuiebres.Analizar([7]).Quiebres);
        Assert.Equal(0, ReglasQuiebres.Analizar([7, 7, 7]).DiasSinStock);
    }

    [Theory]
    [InlineData(60, 2, 90, 66.67)]
    [InlineData(0, 3, 30, 100.0)]
    [InlineData(90, 1, 90, 0.0)]
    [InlineData(500, 1, 90, 0.0)]
    public void DisponibilidadEsLaParteDeLosDiasConStock(int diasSinStock, int productos, int dias, double esperada)
    {
        Assert.Equal((decimal)esperada, ReglasQuiebres.Disponibilidad(diasSinStock, productos, dias));
    }

    [Fact]
    public void SinProductosEvaluadosNoHayDisponibilidad()
    {
        Assert.Null(ReglasQuiebres.Disponibilidad(0, 0, 90));
        Assert.Null(ReglasQuiebres.Disponibilidad(0, 5, 0));
    }

    [Theory]
    [InlineData(TipoMovimiento.Ingreso, 10, 10)]
    [InlineData(TipoMovimiento.AjustePositivo, 4, 4)]
    [InlineData(TipoMovimiento.Salida, 7, -7)]
    [InlineData(TipoMovimiento.AjusteNegativo, 2, -2)]
    [InlineData(TipoMovimiento.Sincronizacion, 50, 0)]
    public void ElEfectoDeCadaMovimientoEnElStock(TipoMovimiento tipo, int cantidad, int esperado)
    {
        Assert.Equal(esperado, ReglasQuiebres.Efecto(tipo, cantidad));
    }
}
