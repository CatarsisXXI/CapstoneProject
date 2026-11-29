using System.Net;
using SBI.Pruebas.Infraestructura;

namespace SBI.Pruebas.Humo;

[Trait(TiposPrueba.Clave, TiposPrueba.Unitaria)]
public class PruebasHumo
{
    [Fact]
    public void Humo_LaSolucionCompilaYEjecutaPruebas()
    {
        Assert.Equal(4, 2 + 2);
    }
}

[Collection(ColeccionBaseDatos.Nombre)]
[Trait(TiposPrueba.Clave, TiposPrueba.Integracion)]
public class PruebasHumoWeb(BaseDatosPrueba bd)
{
    [Fact]
    public async Task Humo_SaludDevuelve200()
    {
        using var cliente = bd.Fabrica.CreateClient();

        var respuesta = await cliente.GetAsync("/salud");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("Saludable", await respuesta.Content.ReadAsStringAsync());
    }
}
