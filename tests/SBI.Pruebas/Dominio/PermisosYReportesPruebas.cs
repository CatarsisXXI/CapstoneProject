using SBI.Dominio.Reportes;
using SBI.Dominio.Seguridad;
using static SBI.Dominio.Seguridad.Permisos;

namespace SBI.Pruebas.Dominio;

/// <summary>La matriz por defecto coincide con REQUISITOS §5.2 y el catálogo con §6.</summary>
[Trait(TiposPrueba.Clave, TiposPrueba.Unitaria)]
public class PermisosYReportesPruebas
{
    [Fact]
    public void LosCodigosDePermisoSonUnicos()
    {
        var codigos = Permisos.Todos.Select(p => p.Codigo).ToList();

        Assert.Equal(codigos.Count, codigos.Distinct().Count());
        Assert.Equal(29 + CatalogoReportes.Todos.Count, codigos.Count);
    }

    [Fact]
    public void ExistenLosSeisPerfiles()
    {
        Assert.Equal(
            [Perfiles.Administrador, Perfiles.JefeAlmacen, Perfiles.ResponsableCompras, Perfiles.ResponsableVentas,
             Perfiles.GerenteOperaciones, Perfiles.Consulta],
            Perfiles.Todos.OrderBy(p => p.Orden).Select(p => p.Nombre));
    }

    [Theory]
    [InlineData(Perfiles.Administrador, 41)]
    [InlineData(Perfiles.JefeAlmacen, 31)]
    [InlineData(Perfiles.ResponsableCompras, 13)]
    [InlineData(Perfiles.ResponsableVentas, 6)]
    [InlineData(Perfiles.GerenteOperaciones, 20)]
    [InlineData(Perfiles.Consulta, 4)]
    public void CantidadDePermisosPorDefecto(string perfil, int esperado)
    {
        Assert.Equal(esperado, Perfiles.Buscar(perfil)!.PermisosPorDefecto.Count);
    }

    [Theory]
    [InlineData(Perfiles.Administrador, StockVerCostos, true)]
    [InlineData(Perfiles.ResponsableCompras, StockVerCostos, true)]
    [InlineData(Perfiles.ResponsableVentas, StockVerCostos, false)]
    [InlineData(Perfiles.Consulta, StockVerCostos, false)]
    [InlineData(Perfiles.Consulta, ProductosEditar, false)]
    [InlineData(Perfiles.JefeAlmacen, ProductosEditar, true)]
    [InlineData(Perfiles.JefeAlmacen, UsuariosVer, false)]
    [InlineData(Perfiles.GerenteOperaciones, AuditoriaVer, true)]
    [InlineData(Perfiles.GerenteOperaciones, ProductosEditar, false)]
    [InlineData(Perfiles.JefeAlmacen, "Reportes.R07.Ver", false)]
    [InlineData(Perfiles.GerenteOperaciones, "Reportes.R07.Ver", true)]
    [InlineData(Perfiles.Administrador, "Reportes.R08.Ver", true)]
    [InlineData(Perfiles.ResponsableVentas, "Reportes.R02.Ver", false)]
    [InlineData(Perfiles.ResponsableCompras, "Reportes.R09.Ver", true)]
    [InlineData(Perfiles.ResponsableCompras, "Reportes.R11.Ver", true)]
    [InlineData(Perfiles.GerenteOperaciones, "Reportes.R10.Ver", true)]
    [InlineData(Perfiles.JefeAlmacen, "Reportes.R10.Ver", true)]
    [InlineData(Perfiles.ResponsableVentas, "Reportes.R09.Ver", false)]
    [InlineData(Perfiles.Consulta, "Reportes.R11.Ver", false)]
    [InlineData(Perfiles.Administrador, "Reportes.R12.Ver", true)]
    [InlineData(Perfiles.JefeAlmacen, "Reportes.R12.Ver", true)]
    [InlineData(Perfiles.GerenteOperaciones, "Reportes.R12.Ver", true)]
    [InlineData(Perfiles.ResponsableCompras, "Reportes.R12.Ver", false)]
    [InlineData(Perfiles.ResponsableVentas, "Reportes.R12.Ver", false)]
    [InlineData(Perfiles.Consulta, "Reportes.R12.Ver", false)]
    public void MatrizPorDefectoDeRequisitos(string perfil, string permiso, bool tiene)
    {
        Assert.Equal(tiene, Perfiles.Buscar(perfil)!.PermisosPorDefecto.Contains(permiso));
    }

    [Fact]
    public void ElAdministradorTieneLosPermisosProtegidos()
    {
        Assert.Subset(Perfiles.Buscar(Perfiles.Administrador)!.PermisosPorDefecto.ToHashSet(), ProtegidosAdministrador.ToHashSet());
    }

    [Fact]
    public void LosReportesInactivosNoSeAsignanPorDefecto()
    {
        var inactivos = CatalogoReportes.Todos.Where(r => !r.Activo).Select(r => r.Permiso).ToList();

        Assert.All(Perfiles.Todos, p => Assert.DoesNotContain(p.PermisosPorDefecto, inactivos.Contains));
    }

    [Fact]
    public void CatalogoDeReportesDeRequisitos()
    {
        var reportes = CatalogoReportes.Todos;

        Assert.Equal(12, reportes.Count);
        Assert.Equal(["R01", "R02", "R03", "R04", "R05", "R06", "R07", "R08", "R09", "R10", "R11", "R12"], reportes.Where(r => r.Activo).Select(r => r.Codigo));
        Assert.Equal(reportes.Count, reportes.Select(r => r.Ruta).Distinct().Count());
        Assert.All(reportes, r => Assert.Equal($"Reportes.{r.Codigo}.Ver", r.Permiso));
    }
}
