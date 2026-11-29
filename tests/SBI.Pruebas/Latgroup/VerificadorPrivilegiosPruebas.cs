using SBI.Infraestructura.Latgroup;

namespace SBI.Pruebas.Latgroup;

[Trait(TiposPrueba.Clave, TiposPrueba.Unitaria)]
public class VerificadorPrivilegiosPruebas
{
    [Fact]
    public void HU21_CA5_CuentaConSelectYShowViewEsSoloLectura()
    {
        var resultado = VerificadorPrivilegios.Evaluar(
        [
            "GRANT USAGE ON *.* TO `sbi_lectura`@`localhost`",
            "GRANT SELECT, SHOW VIEW ON `latgroup`.* TO `sbi_lectura`@`localhost`"
        ]);

        Assert.True(resultado.EsSoloLectura);
        Assert.Empty(resultado.PrivilegiosNoPermitidos);
    }

    [Fact]
    public void HU21_CA5_CuentaConInsertSeRechaza()
    {
        var resultado = VerificadorPrivilegios.Evaluar(
        [
            "GRANT USAGE ON *.* TO `app`@`localhost`",
            "GRANT SELECT, INSERT ON `latgroup`.* TO `app`@`localhost`"
        ]);

        Assert.False(resultado.EsSoloLectura);
        Assert.Contains("INSERT", resultado.PrivilegiosNoPermitidos);
        Assert.Contains("sbi_lectura", resultado.Mensaje);
    }

    [Theory]
    [InlineData("GRANT ALL PRIVILEGES ON *.* TO `root`@`localhost` WITH GRANT OPTION")]
    [InlineData("GRANT SELECT, INSERT, UPDATE, DELETE, CREATE, DROP ON *.* TO `root`@`localhost`")]
    [InlineData("GRANT UPDATE (stock) ON `latgroup`.`karprxla` TO `x`@`%`")]
    [InlineData("GRANT EXECUTE ON `latgroup`.* TO `x`@`%`")]
    [InlineData("GRANT LOCK TABLES ON `latgroup`.* TO `x`@`%`")]
    [InlineData("GRANT PROXY ON ``@`` TO `root`@`localhost` WITH GRANT OPTION")]
    [InlineData("GRANT `rol_escritura`@`%` TO `x`@`%`")]
    public void HU21_CA5_CuentaConPrivilegiosDeEscrituraOrolSeRechaza(string grant)
    {
        var resultado = VerificadorPrivilegios.Evaluar(["GRANT USAGE ON *.* TO `x`@`%`", grant]);

        Assert.False(resultado.EsSoloLectura);
    }

    [Fact]
    public void HU21_CA5_SelectPorColumnasEsSoloLectura()
    {
        var resultado = VerificadorPrivilegios.Evaluar(["GRANT SELECT (codigo, descripcion) ON `latgroup`.`productos` TO `x`@`%`"]);

        Assert.True(resultado.EsSoloLectura);
    }

    [Fact]
    public void HU21_CA5_SinGrantsNoSeConsideraSoloLectura()
    {
        Assert.False(VerificadorPrivilegios.Evaluar([]).EsSoloLectura);
    }
}
