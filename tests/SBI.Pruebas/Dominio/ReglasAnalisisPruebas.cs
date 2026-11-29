using SBI.Dominio.Enumeraciones;
using SBI.Dominio.Reglas;

namespace SBI.Pruebas.Dominio;

/// <summary>Reglas del Sprint 3: consumo y rotación (HU04), sobreinventario (HU05) y sugerencia de reposición (HU06).</summary>
[Trait(TiposPrueba.Clave, TiposPrueba.Unitaria)]
public class ReglasRotacionPruebas
{
    [Theory]
    [InlineData(TipoMovimiento.Salida, "MSV", 7, 7)]
    [InlineData(TipoMovimiento.Ingreso, "MDC", 2, -2)]
    [InlineData(TipoMovimiento.Salida, "NS", 50, 0)]
    [InlineData(TipoMovimiento.Ingreso, "NIN", 50, 0)]
    [InlineData(TipoMovimiento.Ingreso, "MCO", 100, 0)]
    [InlineData(TipoMovimiento.AjusteNegativo, null, 3, 0)]
    [InlineData(TipoMovimiento.Sincronizacion, null, 9, 0)]
    [InlineData(TipoMovimiento.Salida, null, 4, 0)]
    public void SoloLasVentasYLasDevolucionesDeClientesSonConsumo(TipoMovimiento tipo, string? documento, int cantidad, int esperado)
    {
        Assert.Equal(esperado, ReglasRotacion.AporteAlConsumo(tipo, documento, cantidad));
    }

    [Theory]
    [InlineData(900, 90, 10)]
    [InlineData(45, 90, 0.5)]
    [InlineData(0, 90, 0)]
    [InlineData(-5, 90, 0)]
    [InlineData(100, 0, 0)]
    public void ConsumoPromedioDiarioEsElConsumoEntreLosDias(double consumo, int dias, double esperado)
    {
        Assert.Equal((decimal)esperado, ReglasRotacion.ConsumoPromedioDiario((decimal)consumo, dias));
    }

    [Fact]
    public void DiasDeInventarioEsElStockEntreElConsumoDiario()
    {
        Assert.Equal(30m, ReglasRotacion.DiasInventario(300, 10));
        Assert.Equal(0m, ReglasRotacion.DiasInventario(0, 10));
        Assert.Equal(0m, ReglasRotacion.DiasInventario(-2, 10));
        Assert.Null(ReglasRotacion.DiasInventario(300, 0));
    }

    [Fact]
    public void ElIndiceDeRotacionEsElConsumoEntreElStock()
    {
        Assert.Equal(3m, ReglasRotacion.Indice(900, 300));
        Assert.Equal(0m, ReglasRotacion.Indice(0, 300));
        Assert.Null(ReglasRotacion.Indice(900, 0));
    }

    [Theory]
    [InlineData(10, 0.0, ClaseRotacion.Alta)]
    [InlineData(10, 30.0, ClaseRotacion.Alta)]
    [InlineData(10, 30.01, ClaseRotacion.Media)]
    [InlineData(10, 90.0, ClaseRotacion.Media)]
    [InlineData(10, 90.01, ClaseRotacion.Baja)]
    [InlineData(10, 1000.0, ClaseRotacion.Baja)]
    [InlineData(0, null, ClaseRotacion.SinMovimiento)]
    public void ClaseSegunLosDiasDeInventarioConLosUmbralesPorDefecto(double consumoDiario, double? dias, ClaseRotacion esperada)
    {
        Assert.Equal(esperada, ReglasRotacion.Clasificar((decimal)consumoDiario, dias is null ? null : (decimal)dias));
    }

    [Fact]
    public void EnElLimiteExactoLaDivisionPeriodicaNoCambiaLaClase()
    {
        // 300 vendidos en 90 días (3,333… diarios) y 100 en stock: exactamente 30 días, rotación alta.
        var diario = ReglasRotacion.ConsumoPromedioDiario(300, 90);

        Assert.Equal(30m, ReglasRotacion.DiasInventario(100, diario));
        Assert.Equal(ClaseRotacion.Alta, ReglasRotacion.Clasificar(diario, ReglasRotacion.DiasInventario(100, diario)));
    }

    [Fact]
    public void LosUmbralesDeLaClaseSonParametros()
    {
        Assert.Equal(ClaseRotacion.Alta, ReglasRotacion.Clasificar(1, 45, diasAlta: 60, diasBaja: 120));
        Assert.Equal(ClaseRotacion.Baja, ReglasRotacion.Clasificar(1, 45, diasAlta: 10, diasBaja: 20));
    }
}

[Trait(TiposPrueba.Clave, TiposPrueba.Unitaria)]
public class ReglasSobreinventarioPruebas
{
    [Fact]
    public void SobreElMaximoElExcesoEsLoQuePasaDelMaximo()
    {
        var r = ReglasSobreinventario.Evaluar(150, 100, consumoDiario: 10);

        Assert.Equal(new Sobreinventario(MotivoSobreinventario.SobreMaximo, 50), r);
    }

    [Fact]
    public void ConStockYSinVentasTodoElStockEsExceso()
    {
        Assert.Equal(new Sobreinventario(MotivoSobreinventario.SinVentas, 40), ReglasSobreinventario.Evaluar(40, null, 0));
    }

    [Fact]
    public void ConCoberturaMayorALosDiasConfiguradosElExcesoEsLoQuePasaDeEsaCobertura()
    {
        // 1 unidad diaria × 180 días = 180; el stock de 250 deja 70 de exceso.
        Assert.Equal(new Sobreinventario(MotivoSobreinventario.CoberturaExcesiva, 70), ReglasSobreinventario.Evaluar(250, null, 1));
        Assert.Null(ReglasSobreinventario.Evaluar(180, null, 1));
        Assert.Equal(new Sobreinventario(MotivoSobreinventario.CoberturaExcesiva, 190), ReglasSobreinventario.Evaluar(250, null, 1, diasCoberturaExceso: 60));
    }

    [Theory]
    [InlineData(0, null, 0)]
    [InlineData(-3, 10.0, 0)]
    [InlineData(100, 100.0, 1)]
    [InlineData(50, null, 1)]
    public void SinExcesoNoHaySobreinventario(double stock, double? maximo, double consumoDiario)
    {
        Assert.Null(ReglasSobreinventario.Evaluar((decimal)stock, maximo is null ? null : (decimal)maximo, (decimal)consumoDiario));
    }

    [Fact]
    public void ConStockParaExactamenteLosDiasConfiguradosNoHayExceso()
    {
        // 50 vendidos en 90 días y 100 en stock: exactamente 180 días; «más de 180» no se cumple.
        Assert.Null(ReglasSobreinventario.Evaluar(100, null, ReglasRotacion.ConsumoPromedioDiario(50, 90)));
        Assert.Null(ReglasSobreinventario.Evaluar(100, null, ReglasRotacion.ConsumoPromedioDiario(1000, 1800)));
    }

    [Fact]
    public void ElMaximoTienePrioridadSobreLosOtrosMotivos()
    {
        Assert.Equal(MotivoSobreinventario.SobreMaximo, ReglasSobreinventario.Evaluar(500, 100, 0)!.Motivo);
    }
}

[Trait(TiposPrueba.Clave, TiposPrueba.Unitaria)]
public class ReglasReposicionPruebas
{
    [Fact]
    public void LaCantidadCubreElMinimoMasLosDiasDeConsumoDescontandoElStock()
    {
        // Objetivo = 20 + 2,5 × 30 = 95; con 15 disponibles faltan 80.
        Assert.Equal(95m, ReglasReposicion.StockObjetivo(20, null, 2.5m));
        Assert.Equal(80m, ReglasReposicion.CantidadSugerida(15, 20, null, 2.5m));
    }

    [Fact]
    public void SeRedondeaAlEnteroSuperior()
    {
        // Objetivo = 0 + 0,35 × 30 = 10,5; con 4 disponibles faltan 6,5 → 7.
        Assert.Equal(7m, ReglasReposicion.CantidadSugerida(4, 0, null, 0.35m));
    }

    [Fact]
    public void UnConsumoDiarioPeriodicoNoAgregaUnaUnidadDeMas()
    {
        // 10 500 vendidos en 90 días: 116,666… diarios × 30 = 3 500 exactos, no 3 501 (caso real de R11).
        var diario = ReglasRotacion.ConsumoPromedioDiario(10500, 90);

        Assert.Equal(3500m, ReglasReposicion.StockObjetivo(0, null, diario));
        Assert.Equal(3500m, ReglasReposicion.CantidadSugerida(0, 0, null, diario));
    }

    [Fact]
    public void NuncaSuperaElMaximo()
    {
        // Objetivo = 10 + 5 × 30 = 160, limitado al máximo de 100; con 40 disponibles se sugieren 60.
        Assert.Equal(100m, ReglasReposicion.StockObjetivo(10, 100, 5));
        Assert.Equal(60m, ReglasReposicion.CantidadSugerida(40, 10, 100, 5));
        // El redondeo hacia arriba tampoco lo supera: 99,5 disponibles con máximo 100 → 0.
        Assert.Equal(0m, ReglasReposicion.CantidadSugerida(99.5m, 10, 100, 5));
    }

    [Theory]
    [InlineData(100, 20, 2)]
    [InlineData(80, 20, 2)]
    [InlineData(0, 0, 0)]
    [InlineData(5, 0, 0)]
    public void SiElStockCubreLaNecesidadNoSeSugiereNada(double stock, double minimo, double consumoDiario)
    {
        Assert.Equal(0m, ReglasReposicion.CantidadSugerida((decimal)stock, (decimal)minimo, null, (decimal)consumoDiario));
    }

    [Fact]
    public void SinConsumoSeReponeHastaElMinimoYConStockNegativoSeTomaComoCero()
    {
        Assert.Equal(12m, ReglasReposicion.CantidadSugerida(0, 12, null, 0));
        Assert.Equal(12m, ReglasReposicion.CantidadSugerida(-3, 12, null, 0));
    }

    [Fact]
    public void LosDiasDeCoberturaSonUnParametro()
    {
        Assert.Equal(10m + 2 * 15, ReglasReposicion.CantidadSugerida(0, 10, null, 2, diasCobertura: 15));
    }
}
