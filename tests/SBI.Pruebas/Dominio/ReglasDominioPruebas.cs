using SBI.Dominio.Comun;
using SBI.Dominio.Enumeraciones;
using SBI.Dominio.Reglas;

namespace SBI.Pruebas.Dominio;

[Trait(TiposPrueba.Clave, TiposPrueba.Unitaria)]
public class ReglasStockPruebas
{
    [Theory]
    [InlineData(0, 10, null, EstadoStock.SinStock)]
    [InlineData(-3, 10, null, EstadoStock.SinStock)]
    [InlineData(0, 0, null, EstadoStock.SinStock)]
    [InlineData(5, 10, 20.0, EstadoStock.BajoMinimo)]
    [InlineData(9.99, 10, 20.0, EstadoStock.BajoMinimo)]
    [InlineData(10, 10, 20.0, EstadoStock.Normal)]
    [InlineData(20, 10, 20.0, EstadoStock.Normal)]
    [InlineData(20.01, 10, 20.0, EstadoStock.Sobreinventario)]
    [InlineData(100000, 10, null, EstadoStock.Normal)]
    [InlineData(0.5, 0, null, EstadoStock.Normal)]
    [InlineData(1, 0, 0.0, EstadoStock.Sobreinventario)]
    public void EstadoDelStockSegunMinimoYMaximo(double stock, double minimo, double? maximo, EstadoStock esperado)
    {
        var estado = ReglasStock.Estado((decimal)stock, (decimal)minimo, maximo is null ? null : (decimal)maximo);

        Assert.Equal(esperado, estado);
    }

    [Fact]
    public void SinMaximoDefinidoNuncaEsSobreinventario()
    {
        Assert.NotEqual(EstadoStock.Sobreinventario, ReglasStock.Estado(decimal.MaxValue / 2, 1, null));
    }

    [Fact]
    public void ConMinimoCeroNuncaEsBajoMinimo()
    {
        foreach (var stock in new[] { 0.01m, 1m, 50m })
        {
            Assert.NotEqual(EstadoStock.BajoMinimo, ReglasStock.Estado(stock, 0, null));
        }
    }

    [Theory]
    [InlineData(4, 10, 6)]
    [InlineData(10, 10, 0)]
    [InlineData(15, 10, 0)]
    [InlineData(-2, 10, 10)]
    public void FaltanteParaLlegarAlMinimo(double stock, double minimo, double esperado)
    {
        Assert.Equal((decimal)esperado, ReglasStock.FaltanteParaMinimo((decimal)stock, (decimal)minimo));
    }

    [Theory]
    [InlineData(TipoAlmacen.Aprobados, true)]
    [InlineData(TipoAlmacen.Otro, true)]
    [InlineData(TipoAlmacen.Cuarentena, false)]
    [InlineData(TipoAlmacen.Contramuestra, false)]
    [InlineData(TipoAlmacen.Devoluciones, false)]
    [InlineData(TipoAlmacen.Bajas, false)]
    public void SoloAprobadosYOtrosCuentanComoDisponiblesPorDefecto(TipoAlmacen tipo, bool esperado)
    {
        Assert.Equal(esperado, ReglasStock.CuentaDisponiblePorDefecto(tipo));
    }
}

[Trait(TiposPrueba.Clave, TiposPrueba.Unitaria)]
public class ReglasVencimientoPruebas
{
    private static readonly DateOnly Hoy = new(2026, 10, 10);

    [Theory]
    [InlineData(-1, 90, EstadoVencimiento.Vencido)]
    [InlineData(-400, 90, EstadoVencimiento.Vencido)]
    [InlineData(0, 90, EstadoVencimiento.PorVencer)]
    [InlineData(90, 90, EstadoVencimiento.PorVencer)]
    [InlineData(91, 90, EstadoVencimiento.Vigente)]
    [InlineData(30, 30, EstadoVencimiento.PorVencer)]
    [InlineData(31, 30, EstadoVencimiento.Vigente)]
    public void EstadoDeVencimientoSegunElHorizonte(int dias, int horizonte, EstadoVencimiento esperado)
    {
        Assert.Equal(esperado, ReglasVencimiento.Estado(Hoy.AddDays(dias), Hoy, horizonte));
    }

    [Fact]
    public void LoteSinFechaDeVencimientoEsVigente()
    {
        Assert.Equal(EstadoVencimiento.Vigente, ReglasVencimiento.Estado(null, Hoy));
        Assert.False(ReglasVencimiento.EstaVencido(null, Hoy));
    }

    [Fact]
    public void LoteQueVenceHoyNoEstaVencido()
    {
        Assert.False(ReglasVencimiento.EstaVencido(Hoy, Hoy));
        Assert.True(ReglasVencimiento.EstaVencido(Hoy.AddDays(-1), Hoy));
        Assert.Equal(0, ReglasVencimiento.DiasRestantes(Hoy, Hoy));
    }

    [Fact]
    public void HorizontePorDefectoEsNoventaDias()
    {
        Assert.Equal(EstadoVencimiento.PorVencer, ReglasVencimiento.Estado(Hoy.AddDays(90), Hoy));
        Assert.Equal(EstadoVencimiento.Vigente, ReglasVencimiento.Estado(Hoy.AddDays(91), Hoy));
    }
}

[Trait(TiposPrueba.Clave, TiposPrueba.Unitaria)]
public class ExactitudPruebas
{
    [Fact]
    public void ConteoSinDiferenciasTieneExactitudCien()
    {
        Assert.Equal(100m, Exactitud.Calcular([new(10, 10), new(5, 5)]));
    }

    [Fact]
    public void ExactitudConDiferencias()
    {
        // Σ|contado − sistema| = 10 + 0 = 10; Σ contado = 90 + 50 = 140; (1 − 10/140) × 100 = 92,857…
        Assert.Equal(92.86m, Exactitud.Calcular([new(100, 90), new(50, 50)]));
    }

    [Fact]
    public void SinLineasOSinCantidadContadaNoHayDatosSuficientes()
    {
        Assert.Null(Exactitud.Calcular([]));
        Assert.Null(Exactitud.Calcular([new(10, 0), new(5, 0)]));
    }

    [Theory]
    [InlineData(95, 95, true)]
    [InlineData(94.99, 95, false)]
    public void CumpleLaMeta(double exactitud, double meta, bool esperado)
    {
        Assert.Equal(esperado, Exactitud.CumpleMeta((decimal)exactitud, (decimal)meta));
        Assert.False(Exactitud.CumpleMeta(null, (decimal)meta));
    }
}

[Trait(TiposPrueba.Clave, TiposPrueba.Unitaria)]
public class RucPruebas
{
    [Theory]
    [InlineData("20131312955")]
    [InlineData("10467793549")]
    [InlineData("20000000010")] // dígito 11 − (suma mod 11) = 10 → 0
    [InlineData("20000000061")] // dígito 11 − (suma mod 11) = 11 → 1
    public void RucValido(string ruc)
    {
        Assert.True(Ruc.EsValido(ruc));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("2013131295")]
    [InlineData("201313129551")]
    [InlineData("2013131295A")]
    [InlineData("20131312954")]
    [InlineData("30131312955")]
    public void RucInvalido(string? ruc)
    {
        Assert.False(Ruc.EsValido(ruc));
    }

    [Theory]
    [InlineData("20131312954", true)]
    [InlineData("2013131295", false)]
    [InlineData("2013131295X", false)]
    public void ReglaDeOnceDigitosDeLasCargas(string ruc, bool esperado)
    {
        Assert.Equal(esperado, Ruc.TieneOnceDigitos(ruc));
    }
}

[Trait(TiposPrueba.Clave, TiposPrueba.Unitaria)]
public class CriticidadPruebas
{
    private sealed record Alerta(string Nombre, EstadoStock Estado, decimal Stock, decimal Minimo);

    [Fact]
    public void HU02_CA2_OrdenaDelMasCriticoAlMenosCritico()
    {
        var alertas = new[]
        {
            new Alerta("Zinc", EstadoStock.BajoMinimo, 8, 10),      // cobertura 0,8
            new Alerta("Amoxicilina", EstadoStock.Normal, 50, 10),
            new Alerta("Bisoprolol", EstadoStock.BajoMinimo, 2, 10), // cobertura 0,2
            new Alerta("Ácido fólico", EstadoStock.BajoMinimo, 4, 20), // cobertura 0,2
            new Alerta("Captopril", EstadoStock.SinStock, 0, 10),
            new Alerta("Aspirina", EstadoStock.SinStock, 0, 5)
        };

        var orden = Criticidad.Ordenar(alertas, a => a.Estado, a => a.Stock, a => a.Minimo, a => a.Nombre)
            .Select(a => a.Nombre).ToList();

        Assert.Equal(["Aspirina", "Captopril", "Ácido fólico", "Bisoprolol", "Zinc", "Amoxicilina"], orden);
    }

    [Theory]
    [InlineData(5, 10, 0.5)]
    [InlineData(5, 0, 0)]
    [InlineData(-1, 10, 0)]
    public void CoberturaEsStockEntreMinimo(double stock, double minimo, double esperado)
    {
        Assert.Equal((decimal)esperado, Criticidad.Cobertura((decimal)stock, (decimal)minimo));
    }
}

[Trait(TiposPrueba.Clave, TiposPrueba.Unitaria)]
public class CodigoBdPruebas
{
    [Fact]
    public void LosCodigosDeBaseDeDatosSonLosDelModelo()
    {
        Assert.Equal("LATGROUP", CodigoBd.Codigo(OrigenDato.Latgroup));
        Assert.Equal("AJUSTE_NEGATIVO", CodigoBd.Codigo(TipoMovimiento.AjusteNegativo));
        Assert.Equal("En proceso", CodigoBd.Codigo(EstadoCarga.EnProceso));
        Assert.Equal("Bajo mínimo", CodigoBd.Codigo(EstadoStock.BajoMinimo));
        Assert.Equal("De administración", CodigoBd.Codigo(TipoReporte.DeAdministracion));
        Assert.Equal(TipoAlmacen.Cuarentena, CodigoBd.Desde<TipoAlmacen>("CUARENTENA"));
    }

    [Fact]
    public void CadaValorSeConvierteEnSuCodigoYVuelve()
    {
        VerificarIdaYVuelta<OrigenDato>();
        VerificarIdaYVuelta<EstadoLote>();
        VerificarIdaYVuelta<TipoMovimiento>();
        VerificarIdaYVuelta<TipoCarga>();
        VerificarIdaYVuelta<EstadoCarga>();
        VerificarIdaYVuelta<Severidad>();
        VerificarIdaYVuelta<EstadoConteo>();
        VerificarIdaYVuelta<TipoAlmacen>();
        VerificarIdaYVuelta<EstadoStock>();
        VerificarIdaYVuelta<EstadoVencimiento>();
        VerificarIdaYVuelta<TipoReporte>();
    }

    [Fact]
    public void UnCodigoDesconocidoSeRechaza()
    {
        Assert.Throws<ArgumentException>(() => CodigoBd.Desde<OrigenDato>("OTRO"));
    }

    private static void VerificarIdaYVuelta<T>() where T : struct, Enum
    {
        foreach (var valor in Enum.GetValues<T>())
        {
            Assert.Equal(valor, CodigoBd.Desde<T>(CodigoBd.Codigo(valor)));
        }

        Assert.Equal(Enum.GetValues<T>().Length, CodigoBd.Codigos<T>().Distinct().Count());
    }
}
