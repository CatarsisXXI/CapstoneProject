using System.Net;
using AngleSharp.Dom;
using Microsoft.EntityFrameworkCore;
using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Mantenimiento;
using SBI.Pruebas.Infraestructura;

namespace SBI.Pruebas.Web;

/// <summary>Mantenimiento de catálogos (HU19), productos (HU17) y lotes con su stock (HU18), probado desde la web.</summary>
[Collection(ColeccionBaseDatos.Nombre)]
[Trait(TiposPrueba.Clave, TiposPrueba.Funcional)]
public class MantenimientoPruebas(BaseDatosPrueba bd) : IAsyncLifetime
{
    public Task InitializeAsync() => UsuariosPrueba.AsegurarAsync(bd);

    public Task DisposeAsync() => Task.CompletedTask;

    private static string Unico(string prefijo) => $"{prefijo}-{Guid.NewGuid():N}"[..16].ToUpperInvariant();

    private static string? ErrorDe(IDocument documento, string campo) =>
        documento.QuerySelector($"#{campo}")?.ParentElement?.QuerySelector(".campo-error")?.TextContent.Trim() is { Length: > 0 } e ? e : null;

    private static string Mensaje(IDocument documento) =>
        string.Join(" ", documento.QuerySelectorAll(".mensaje").Select(m => m.TextContent.Trim()));

    /// <summary>RUC válido con prefijo 20 y dígito verificador calculado (REQUISITOS §7.5).</summary>
    private static string RucValido()
    {
        var cuerpo = "20" + Random.Shared.Next(10_000_000, 99_999_999);
        int[] factores = [5, 4, 3, 2, 7, 6, 5, 4, 3, 2];
        var suma = factores.Select((f, i) => f * (cuerpo[i] - '0')).Sum();
        var digito = (11 - suma % 11) switch { 10 => 0, 11 => 1, var d => d };
        return cuerpo + digito;
    }

    private async Task<(Producto Producto, Almacen Almacen, Almacen Otro)> ProductoAsync(OrigenDato origen = OrigenDato.Sbi)
    {
        await using var db = bd.CrearContexto();
        var datos = new DatosPrueba(db);
        var (categoria, unidad) = await datos.CatalogosAsync();
        var producto = await datos.ProductoAsync(categoria, unidad, minimo: 10, maximo: 100);
        var almacen = await datos.AlmacenAsync();
        var otro = await datos.AlmacenAsync();
        if (origen != OrigenDato.Sbi)
        {
            producto.Origen = origen;
            producto.IdOrigen = Unico("LG");
            await db.SaveChangesAsync();
        }

        return (producto, almacen, otro);
    }

    private async Task<Lote> LoteAsync(Producto producto, Almacen almacen, decimal cantidad, OrigenDato origen = OrigenDato.Sbi)
    {
        await using var db = bd.CrearContexto();
        var lote = await new DatosPrueba(db).LoteAsync(producto, almacen, cantidad);
        lote.Origen = origen;
        lote.IdOrigen = origen == OrigenDato.Sbi ? null : Unico("LG");
        await db.SaveChangesAsync();
        await db.Stocks.Where(s => s.IdLote == lote.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Origen, origen));
        return lote;
    }

    // ================================================================== HU19 · catálogos

    [Fact]
    public async Task HU19_CA1_UnaCategoriaNuevaSeOfreceEnLosFormulariosYEnLosFiltros()
    {
        var nombre = $"Categoría {Unico("C")}";
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var formulario = await jefe.FormularioAsync("/Catalogos/Categorias/Crear");
        var respuesta = await formulario.Con("Nombre", nombre).Con("Descripcion", "Creada en la prueba").EnviarAsync();

        Assert.Equal("/Catalogos/Categorias", respuesta.Ruta());
        Assert.Contains(nombre, Mensaje(await Navegador.DocumentoAsync(respuesta)));
        var (_, nuevo) = await jefe.PaginaAsync("/Productos/Crear");
        Assert.Contains(nuevo.QuerySelectorAll("#IdCategoria option"), o => o.TextContent == nombre);
        var (_, listado) = await jefe.PaginaAsync("/Productos");
        Assert.Contains(listado.QuerySelectorAll("#categoria option"), o => o.TextContent == nombre);
        var (_, stock) = await jefe.PaginaAsync("/Reportes/Stock");
        Assert.Contains(stock.QuerySelectorAll("select[name=categoria] option"), o => o.TextContent == nombre);
    }

    [Fact]
    public async Task HU19_CA1_ElNombreDebeSerUnicoEnElCatalogo()
    {
        var nombre = $"Lab {Unico("L")}";
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        await (await jefe.FormularioAsync("/Catalogos/Laboratorios/Crear")).Con("Nombre", nombre).EnviarAsync();

        var repetido = await (await jefe.FormularioAsync("/Catalogos/Laboratorios/Crear")).Con("Nombre", nombre).EnviarAsync();

        Assert.Contains("Ya existe", ErrorDe(await Navegador.DocumentoAsync(repetido), "Nombre"));
        await using var db = bd.CrearContexto();
        Assert.Equal(1, await db.Laboratorios.CountAsync(l => l.Nombre == nombre));
    }

    [Theory]
    [InlineData("2010007097", "11 dígitos")]
    [InlineData("2010007097A", "11 dígitos")]
    [InlineData("99100070970", "no es válido")]
    public async Task HU19_CA2_UnRucIncompletoOConPrefijoODigitoInvalidoSeRechaza(string ruc, string mensaje)
    {
        var razon = $"Proveedor {Unico("R")}";
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var respuesta = await (await jefe.FormularioAsync("/Catalogos/Proveedores/Crear")).Con("Nombre", razon).Con("Ruc", ruc).EnviarAsync();

        Assert.Contains(mensaje, ErrorDe(await Navegador.DocumentoAsync(respuesta), "Ruc"));
        await using var db = bd.CrearContexto();
        Assert.False(await db.Proveedores.AnyAsync(p => p.RazonSocial == razon));
    }

    [Fact]
    public async Task HU19_CA2_UnRucConDigitoVerificadorErradoSeRechazaYElCorrectoSeAcepta()
    {
        var ruc = RucValido();
        var errado = ruc[..10] + (char)('0' + (ruc[10] - '0' + 1) % 10);
        var razon = $"Proveedor {Unico("R")}";
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var rechazo = await (await jefe.FormularioAsync("/Catalogos/Proveedores/Crear")).Con("Nombre", razon).Con("Ruc", errado).EnviarAsync();
        var acepto = await (await jefe.FormularioAsync("/Catalogos/Proveedores/Crear")).Con("Nombre", razon).Con("Ruc", ruc).EnviarAsync();

        Assert.Contains("dígito verificador", ErrorDe(await Navegador.DocumentoAsync(rechazo), "Ruc"));
        Assert.Equal("/Catalogos/Proveedores", acepto.Ruta());
        await using var db = bd.CrearContexto();
        Assert.Equal(ruc, (await db.Proveedores.SingleAsync(p => p.RazonSocial == razon)).Ruc);
    }

    [Fact]
    public async Task HU19_CA3_UnElementoEnUsoSeDesactivaDejaDeOfrecerseYSeConservaEnLosRegistros()
    {
        var (producto, _, _) = await ProductoAsync();
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var respuesta = await jefe.EnviarAsync("/Catalogos/Categorias", $"/Catalogos/Categorias/Eliminar/{producto.IdCategoria}");

        Assert.Contains("se desactivó en lugar de eliminarse", Mensaje(await Navegador.DocumentoAsync(respuesta)));
        await using var db = bd.CrearContexto();
        var categoria = await db.Categorias.SingleAsync(c => c.Id == producto.IdCategoria);
        Assert.False(categoria.Activo);
        Assert.Equal(producto.IdCategoria, (await db.Productos.SingleAsync(p => p.Id == producto.Id)).IdCategoria);
        var (_, nuevo) = await jefe.PaginaAsync("/Productos/Crear");
        Assert.DoesNotContain(nuevo.QuerySelectorAll("#IdCategoria option"), o => o.GetAttribute("value") == categoria.Id.ToString());
        var (_, edicion) = await jefe.PaginaAsync($"/Productos/Editar/{producto.Id}");
        var actual = edicion.QuerySelector($"#IdCategoria option[value='{categoria.Id}']");
        Assert.NotNull(actual);
        Assert.True(actual.HasAttribute("selected"));
        Assert.Contains("(inactivo)", actual.TextContent);
        var (_, detalle) = await jefe.PaginaAsync($"/Productos/Detalle/{producto.Id}");
        Assert.Contains(categoria.Nombre, detalle.QuerySelector("#datos-producto")!.TextContent);
    }

    [Fact]
    public async Task HU19_UnElementoSinUsoSeEliminaYUnoInactivoSePuedeReactivar()
    {
        int idLibre, idUsado;
        await using (var db = bd.CrearContexto())
        {
            var libre = new UnidadMedida { Codigo = Unico("U")[..10], Nombre = "Unidad libre" };
            var (_, usada) = await new DatosPrueba(db).CatalogosAsync();
            db.Add(libre);
            await db.SaveChangesAsync();
            await new DatosPrueba(db).ProductoAsync((await db.Categorias.FirstAsync()), usada);
            usada.Activo = false;
            await db.SaveChangesAsync();
            (idLibre, idUsado) = (libre.Id, usada.Id);
        }

        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        var eliminar = await jefe.EnviarAsync("/Catalogos/Unidades", $"/Catalogos/Unidades/Eliminar/{idLibre}");
        var reactivar = await jefe.EnviarAsync("/Catalogos/Unidades", $"/Catalogos/Unidades/Reactivar/{idUsado}");

        Assert.Contains("Se eliminó", Mensaje(await Navegador.DocumentoAsync(eliminar)));
        Assert.Contains("se reactivó", Mensaje(await Navegador.DocumentoAsync(reactivar)));
        await using var verificacion = bd.CrearContexto();
        Assert.False(await verificacion.UnidadesMedida.AnyAsync(u => u.Id == idLibre));
        Assert.True((await verificacion.UnidadesMedida.SingleAsync(u => u.Id == idUsado)).Activo);
    }

    [Fact]
    public async Task HU19_UnAlmacenDeLatgroupMuestraElAvisoDeOrigenYConservaQueNoCuentaComoDisponible()
    {
        int id;
        await using (var db = bd.CrearContexto())
        {
            var almacen = await new DatosPrueba(db).AlmacenAsync(TipoAlmacen.Cuarentena);
            almacen.Origen = OrigenDato.Latgroup;
            almacen.IdOrigen = Unico("LG");
            await db.SaveChangesAsync();
            id = almacen.Id;
        }

        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        var formulario = await jefe.FormularioAsync($"/Catalogos/Almacenes/Editar/{id}");
        var (_, pagina) = await jefe.PaginaAsync($"/Catalogos/Almacenes/Editar/{id}");
        await formulario.Con("Nombre", $"Cuarentena {Unico("Q")}").EnviarAsync();

        Assert.NotNull(pagina.QuerySelector("#aviso-origen"));
        Assert.Equal("false", formulario.Valor("CuentaDisponible"));
        await using var verificacion = bd.CrearContexto();
        var guardado = await verificacion.Almacenes.SingleAsync(a => a.Id == id);
        Assert.False(guardado.CuentaDisponible);
        Assert.StartsWith("Cuarentena", guardado.Nombre);
    }

    // ================================================================== HU17 · productos

    private static Formulario ProductoNuevo(Formulario f, string codigo, int idCategoria, int idUnidad) =>
        f.Con("Codigo", codigo).Con("Nombre", $"Producto {codigo}").Con("IdCategoria", idCategoria.ToString()).Con("IdUnidadMedida", idUnidad.ToString())
            .Con("StockMinimo", "5").Con("StockMaximo", "50").Con("Presentacion", "Caja x 10");

    [Fact]
    public async Task HU17_CA1_UnProductoNuevoApareceEnElListadoYEnElReporteDeStock()
    {
        var (base_, _, _) = await ProductoAsync();
        var codigo = Unico("PN");
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var respuesta = await ProductoNuevo(await jefe.FormularioAsync("/Productos/Crear"), codigo, base_.IdCategoria, base_.IdUnidadMedida).EnviarAsync();

        Assert.StartsWith("/Productos/Detalle/", respuesta.Ruta());
        var (_, listado) = await jefe.PaginaAsync($"/Productos?q={codigo}");
        Assert.NotNull(listado.QuerySelector($"#tabla-productos tr[data-codigo='{codigo}']"));
        var (_, stock) = await jefe.PaginaAsync($"/Reportes/Stock?q={codigo}");
        Assert.NotNull(stock.QuerySelector($"tr[data-producto='{codigo}']"));
        await using var db = bd.CrearContexto();
        var guardado = await db.Productos.SingleAsync(p => p.Codigo == codigo);
        Assert.Equal(OrigenDato.Sbi, guardado.Origen);
        Assert.Equal(5, guardado.StockMinimo);
        Assert.Equal(50, guardado.StockMaximo);
    }

    [Fact]
    public async Task HU17_CA2_UnCodigoRepetidoMuestraElErrorJuntoAlCampoYNoGuarda()
    {
        var (existente, _, _) = await ProductoAsync();
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var respuesta = await ProductoNuevo(await jefe.FormularioAsync("/Productos/Crear"), existente.Codigo, existente.IdCategoria, existente.IdUnidadMedida)
            .Con("Nombre", "Otro nombre").EnviarAsync();

        var documento = await Navegador.DocumentoAsync(respuesta);
        Assert.Equal("/Productos/Crear", respuesta.Ruta());
        Assert.Contains("Ya existe un producto con el código", ErrorDe(documento, "Codigo"));
        Assert.Contains("input-validation-error", documento.QuerySelector("#Codigo")!.ClassName);
        await using var db = bd.CrearContexto();
        Assert.Equal(1, await db.Productos.CountAsync(p => p.Codigo == existente.Codigo));
    }

    [Fact]
    public async Task HU17_CA2_UnMinimoMayorQueElMaximoMuestraElErrorJuntoAlCampoYNoGuarda()
    {
        var (producto, _, _) = await ProductoAsync();
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var respuesta = await (await jefe.FormularioAsync($"/Productos/Editar/{producto.Id}")).Con("StockMinimo", "80").Con("StockMaximo", "20").EnviarAsync();

        var documento = await Navegador.DocumentoAsync(respuesta);
        Assert.Contains("no puede ser menor que el mínimo", ErrorDe(documento, "StockMaximo"));
        Assert.Equal("80", documento.QuerySelector("#StockMinimo")!.GetAttribute("value"));
        await using var db = bd.CrearContexto();
        var guardado = await db.Productos.SingleAsync(p => p.Id == producto.Id);
        Assert.Equal(10, guardado.StockMinimo);
        Assert.Equal(100, guardado.StockMaximo);
    }

    [Fact]
    public async Task HU17_CA2_UnValorNoNumericoSeRechazaJuntoAlCampo()
    {
        var (producto, _, _) = await ProductoAsync();
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var respuesta = await (await jefe.FormularioAsync($"/Productos/Editar/{producto.Id}")).Con("StockMinimo", "diez").EnviarAsync();

        var documento = await Navegador.DocumentoAsync(respuesta);
        Assert.Contains("no es válido", ErrorDe(documento, "StockMinimo"));
        Assert.Equal("diez", documento.QuerySelector("#StockMinimo")!.GetAttribute("value"));
    }

    [Fact]
    public async Task HU17_CA3_UnProductoConLotesSeDesactivaEnLugarDeBorrarseYSeExplicaElMotivo()
    {
        var (producto, almacen, _) = await ProductoAsync();
        await LoteAsync(producto, almacen, 12);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var respuesta = await jefe.EnviarAsync($"/Productos/Detalle/{producto.Id}", $"/Productos/Eliminar/{producto.Id}");

        var mensaje = Mensaje(await Navegador.DocumentoAsync(respuesta));
        Assert.Contains("1 lote(s)", mensaje);
        Assert.Contains("se desactivó en lugar de eliminarse", mensaje);
        await using var db = bd.CrearContexto();
        Assert.False((await db.Productos.SingleAsync(p => p.Id == producto.Id)).Activo);
        var (_, activos) = await jefe.PaginaAsync($"/Productos?q={producto.Codigo}");
        Assert.Null(activos.QuerySelector($"tr[data-codigo='{producto.Codigo}']"));
        var (_, inactivos) = await jefe.PaginaAsync($"/Productos?q={producto.Codigo}&estado=inactivos");
        Assert.NotNull(inactivos.QuerySelector($"tr[data-codigo='{producto.Codigo}']"));

        await jefe.EnviarAsync($"/Productos/Detalle/{producto.Id}", $"/Productos/Reactivar/{producto.Id}");
        await using var verificacion = bd.CrearContexto();
        Assert.True((await verificacion.Productos.SingleAsync(p => p.Id == producto.Id)).Activo);
    }

    [Fact]
    public async Task HU17_CA3_UnProductoSinDependenciasSeEliminaFisicamente()
    {
        var (producto, _, _) = await ProductoAsync();
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var respuesta = await jefe.EnviarAsync($"/Productos/Detalle/{producto.Id}", $"/Productos/Eliminar/{producto.Id}");

        Assert.Equal("/Productos", respuesta.Ruta());
        Assert.Contains("Se eliminó el producto", Mensaje(await Navegador.DocumentoAsync(respuesta)));
        await using var db = bd.CrearContexto();
        Assert.False(await db.Productos.AnyAsync(p => p.Id == producto.Id));
        Assert.True(await db.Auditorias.AnyAsync(a => a.Entidad == "producto" && a.IdRegistro == producto.Id.ToString() && a.Accion == AccionAuditoria.Eliminar));
    }

    [Fact]
    public async Task HU17_CA4_LaModificacionRegistraQuienCuandoYQueValoresCambiaron()
    {
        var (producto, _, _) = await ProductoAsync();
        var inicio = DateTime.Now.AddSeconds(-1);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        await (await jefe.FormularioAsync($"/Productos/Editar/{producto.Id}")).Con("StockMinimo", "25").Con("Presentacion", "Frasco 120 ml").EnviarAsync();

        await using var db = bd.CrearContexto();
        var auditoria = await db.Auditorias.Where(a => a.Entidad == "producto" && a.IdRegistro == producto.Id.ToString() && a.Accion == AccionAuditoria.Modificar)
            .OrderByDescending(a => a.Id).FirstAsync();
        Assert.Equal(UsuariosPrueba.JefeAlmacen, auditoria.NombreUsuario);
        Assert.True(auditoria.FechaHora >= inicio);
        Assert.Contains("\"StockMinimo\":10", auditoria.ValoresAnteriores);
        Assert.Contains("\"StockMinimo\":25", auditoria.ValoresNuevos);
        Assert.Contains("Frasco 120 ml", auditoria.ValoresNuevos);
        using var gerencia = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Gerencia);
        var (_, detalle) = await gerencia.PaginaAsync($"/Productos/Detalle/{producto.Id}");
        Assert.Contains("Frasco 120 ml", detalle.QuerySelector("#historial-auditoria")!.TextContent);
        Assert.Contains(UsuariosPrueba.JefeAlmacen, detalle.QuerySelector("#historial-auditoria")!.TextContent);
    }

    [Theory]
    [InlineData(UsuariosPrueba.Ventas, "/Productos/Editar/{id}")]
    [InlineData(UsuariosPrueba.Ventas, "/Productos/Crear")]
    [InlineData(UsuariosPrueba.Compras, "/Productos/Editar/{id}")]
    [InlineData(UsuariosPrueba.Gerencia, "/Productos/Editar/{id}")]
    [InlineData(UsuariosPrueba.Consulta, "/Productos")]
    [InlineData(UsuariosPrueba.Consulta, "/Productos/Detalle/{id}")]
    [InlineData(UsuariosPrueba.Ventas, "/Lotes/Detalle/{lote}")]
    [InlineData(UsuariosPrueba.Compras, "/Lotes/Crear?producto={id}")]
    [InlineData(UsuariosPrueba.Gerencia, "/Lotes/Ajustar/{lote}")]
    [InlineData(UsuariosPrueba.Ventas, "/Catalogos/Categorias")]
    [InlineData(UsuariosPrueba.Compras, "/Catalogos/Proveedores/Crear")]
    [InlineData(UsuariosPrueba.Gerencia, "/Catalogos/Almacenes/Editar/{almacen}")]
    public async Task HU17_CA5_UnPerfilSinPermisoRecibe403AunqueEscribaLaDireccion(string usuario, string plantilla)
    {
        var (producto, almacen, _) = await ProductoAsync();
        var lote = await LoteAsync(producto, almacen, 5);
        using var navegador = await Navegador.ConSesionAsync(bd, usuario);

        var url = plantilla.Replace("{id}", producto.Id.ToString()).Replace("{lote}", lote.Id.ToString()).Replace("{almacen}", almacen.Id.ToString());
        var respuesta = await navegador.GetAsync(url);

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }

    [Fact]
    public async Task HU17_CA5_UnPerfilDeConsultaNoPuedeEnviarCambiosAunqueTengaElFormulario()
    {
        var (producto, _, _) = await ProductoAsync();
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        var formulario = await jefe.FormularioAsync($"/Productos/Editar/{producto.Id}");
        using var ventas = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Ventas);

        var editar = await ventas.EnviarListaAsync("/Productos", $"/Productos/Editar/{producto.Id}",
            [new("Codigo", producto.Codigo), new("Nombre", "Cambiado por ventas"), new("IdCategoria", producto.IdCategoria.ToString()),
             new("IdUnidadMedida", producto.IdUnidadMedida.ToString()), new("StockMinimo", "1"), new("Version", formulario.Valor("Version")!)]);
        var eliminar = await ventas.EnviarAsync("/Productos", $"/Productos/Eliminar/{producto.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, editar.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, eliminar.StatusCode);
        var (_, detalle) = await ventas.PaginaAsync($"/Productos/Detalle/{producto.Id}");
        Assert.Null(detalle.QuerySelector("#editar-producto"));
        Assert.Null(detalle.QuerySelector("#tabla-lotes"));
        await using var db = bd.CrearContexto();
        Assert.Equal(producto.Nombre, (await db.Productos.SingleAsync(p => p.Id == producto.Id)).Nombre);
    }

    [Fact]
    public async Task HU17_EditarUnProductoDeLatgroupLoMarcaComoModificadoSalvoQueSoloCambienMinimoYMaximo()
    {
        var (producto, _, _) = await ProductoAsync(OrigenDato.Latgroup);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        var (_, edicion) = await jefe.PaginaAsync($"/Productos/Editar/{producto.Id}");
        Assert.NotNull(edicion.QuerySelector("#aviso-origen"));

        await (await jefe.FormularioAsync($"/Productos/Editar/{producto.Id}")).Con("StockMinimo", "15").Con("StockMaximo", "150").EnviarAsync();
        await using (var db = bd.CrearContexto())
        {
            var soloUmbrales = await db.Productos.SingleAsync(p => p.Id == producto.Id);
            Assert.False(soloUmbrales.ModificadoEnSbi);
            Assert.Equal(15, soloUmbrales.StockMinimo);
        }

        var respuesta = await (await jefe.FormularioAsync($"/Productos/Editar/{producto.Id}")).Con("Nombre", "Nombre corregido en el SBI").EnviarAsync();

        Assert.Contains("ya no sobrescribirá", Mensaje(await Navegador.DocumentoAsync(respuesta)));
        await using var verificacion = bd.CrearContexto();
        var guardado = await verificacion.Productos.SingleAsync(p => p.Id == producto.Id);
        Assert.True(guardado.ModificadoEnSbi);
        Assert.Equal(OrigenDato.Latgroup, guardado.Origen);
    }

    [Fact]
    public async Task HU17_ConcurrenciaOptimista_SiOtroUsuarioModificoElProductoSeInformaYNoSeSobrescribe()
    {
        var (producto, _, _) = await ProductoAsync();
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        using var admin = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Administrador);
        var primero = await jefe.FormularioAsync($"/Productos/Editar/{producto.Id}");
        var segundo = await admin.FormularioAsync($"/Productos/Editar/{producto.Id}");

        await segundo.Con("Nombre", "Versión del administrador").EnviarAsync();
        var respuesta = await primero.Con("Nombre", "Versión del jefe").EnviarAsync();

        Assert.Contains("Otro usuario modificó este registro", Mensaje(await Navegador.DocumentoAsync(respuesta)));
        await using var db = bd.CrearContexto();
        Assert.Equal("Versión del administrador", (await db.Productos.SingleAsync(p => p.Id == producto.Id)).Nombre);
    }

    // ================================================================== HU18 · lotes y stock

    [Fact]
    public async Task HU18_CA1_UnLoteConStockInicialPorAlmacenRecalculaElStockDelProducto()
    {
        var (producto, almacen, otro) = await ProductoAsync();
        await LoteAsync(producto, almacen, 4);
        var numero = Unico("LN");
        var proveedor = new Proveedor { RazonSocial = $"Proveedor {numero}", Ruc = RucValido() };
        await using (var db0 = bd.CrearContexto())
        {
            db0.Add(proveedor);
            await db0.SaveChangesAsync();
        }

        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var respuesta = await (await jefe.FormularioAsync($"/Lotes/Crear?producto={producto.Id}"))
            .Con("NumeroLote", numero).Con("IdProveedor", proveedor.Id.ToString()).Con("FechaFabricacion", "2026-01-15").Con("FechaVencimiento", "2028-01-15").Con("CostoUnitario", "3.75")
            .Con(LoteServicio.CampoStock(almacen.Id), "30").Con(LoteServicio.CampoStock(otro.Id), "16").EnviarAsync();

        Assert.StartsWith("/Lotes/Detalle/", respuesta.Ruta());
        Assert.Equal("46", (await Navegador.DocumentoAsync(respuesta)).QuerySelector("#stock-lote-total")!.TextContent.Trim());
        await using var db = bd.CrearContexto();
        var lote = await db.Lotes.Include(l => l.Stocks).SingleAsync(l => l.IdProducto == producto.Id && l.NumeroLote == numero);
        Assert.Equal(OrigenDato.Sbi, lote.Origen);
        Assert.Equal(3.75m, lote.CostoUnitario);
        Assert.Equal(proveedor.Id, lote.IdProveedor);
        Assert.Equal(2, lote.Stocks.Count);
        Assert.Equal(2, await db.Movimientos.CountAsync(m => m.IdLote == lote.Id && m.Tipo == TipoMovimiento.Ingreso && m.IdUsuario != null));
        Assert.Equal(50, (await db.StockProductos.SingleAsync(s => s.IdProducto == producto.Id)).StockTotal);
    }

    [Theory]
    [InlineData("2027-05-01", "2026-05-01", "10", "FechaVencimiento", "anterior a la de fabricación")]
    [InlineData("2026-01-01", "2028-01-01", "-3", "stock", "negativo")]
    public async Task HU18_CA2_FechasInvalidasOStockNegativoNoSeGuardan(string fabricacion, string vencimiento, string stock, string campo, string mensaje)
    {
        var (producto, almacen, _) = await ProductoAsync();
        var numero = Unico("LX");
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var respuesta = await (await jefe.FormularioAsync($"/Lotes/Crear?producto={producto.Id}"))
            .Con("NumeroLote", numero).Con("FechaFabricacion", fabricacion).Con("FechaVencimiento", vencimiento)
            .Con(LoteServicio.CampoStock(almacen.Id), stock).EnviarAsync();

        var documento = await Navegador.DocumentoAsync(respuesta);
        Assert.Contains(mensaje, ErrorDe(documento, campo == "stock" ? $"stock-{almacen.Id}" : campo));
        await using var db = bd.CrearContexto();
        Assert.False(await db.Lotes.AnyAsync(l => l.NumeroLote == numero));
    }

    [Fact]
    public async Task HU18_CA2_ElNumeroDeLoteEsUnicoParaElProducto()
    {
        var (producto, almacen, _) = await ProductoAsync();
        var existente = await LoteAsync(producto, almacen, 1);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var respuesta = await (await jefe.FormularioAsync($"/Lotes/Crear?producto={producto.Id}")).Con("NumeroLote", existente.NumeroLote).EnviarAsync();

        Assert.Contains("ya tiene un lote", ErrorDe(await Navegador.DocumentoAsync(respuesta), "NumeroLote"));
    }

    [Fact]
    public async Task HU18_CA3_ElAjusteExigeMotivoYQuedaRegistradoComoMovimiento()
    {
        var (producto, almacen, _) = await ProductoAsync();
        var lote = await LoteAsync(producto, almacen, 20);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        var pagina = $"/Lotes/Ajustar/{lote.Id}?almacen={almacen.Id}";

        var sinMotivo = await (await jefe.FormularioAsync(pagina)).Con("CantidadNueva", "18").Con("Motivo", "rotura").EnviarAsync();
        var conMotivo = await (await jefe.FormularioAsync(pagina)).Con("CantidadNueva", "18").Con("Motivo", "Rotura de dos unidades en el traslado").EnviarAsync();

        Assert.Contains("al menos 10 caracteres", ErrorDe(await Navegador.DocumentoAsync(sinMotivo), "Motivo"));
        Assert.Contains("20 → 18", Mensaje(await Navegador.DocumentoAsync(conMotivo)).Replace(",00", string.Empty).Replace(".00", string.Empty));
        await using var db = bd.CrearContexto();
        Assert.Equal(18, (await db.Stocks.SingleAsync(s => s.IdLote == lote.Id && s.IdAlmacen == almacen.Id)).Cantidad);
        var movimiento = await db.Movimientos.SingleAsync(m => m.IdLote == lote.Id);
        Assert.Equal(TipoMovimiento.AjusteNegativo, movimiento.Tipo);
        Assert.Equal(2, movimiento.Cantidad);
        Assert.Equal(20, movimiento.StockAnterior);
        Assert.Equal(18, movimiento.StockNuevo);
        Assert.Equal("Rotura de dos unidades en el traslado", movimiento.Motivo);
        Assert.NotNull(movimiento.IdUsuario);
    }

    [Fact]
    public async Task HU18_CA3_UnAjusteEnOtroAlmacenCreaElStockConAjustePositivo()
    {
        var (producto, almacen, otro) = await ProductoAsync();
        var lote = await LoteAsync(producto, almacen, 20);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        await (await jefe.FormularioAsync($"/Lotes/Ajustar/{lote.Id}")).Con("IdAlmacen", otro.Id.ToString()).Con("CantidadNueva", "7")
            .Con("Motivo", "Traslado recibido sin guía registrada").EnviarAsync();

        await using var db = bd.CrearContexto();
        Assert.Equal(7, (await db.Stocks.SingleAsync(s => s.IdLote == lote.Id && s.IdAlmacen == otro.Id)).Cantidad);
        Assert.Equal(TipoMovimiento.AjustePositivo, (await db.Movimientos.SingleAsync(m => m.IdLote == lote.Id)).Tipo);
    }

    [Fact]
    public async Task HU18_CA4_UnLoteDeLatgroupNoSeAjustaYSeIndicaQueSeActualizaDesdeLaFuente()
    {
        var (producto, almacen, _) = await ProductoAsync(OrigenDato.Latgroup);
        var lote = await LoteAsync(producto, almacen, 20, OrigenDato.Latgroup);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var (abrir, detalle) = await jefe.PaginaAsync($"/Lotes/Ajustar/{lote.Id}?almacen={almacen.Id}");
        var forzado = await jefe.EnviarListaAsync($"/Lotes/Detalle/{lote.Id}", $"/Lotes/Ajustar/{lote.Id}",
            [new("IdAlmacen", almacen.Id.ToString()), new("CantidadNueva", "5"), new("Motivo", "Intento de ajuste manual")]);

        Assert.Equal($"/Lotes/Detalle/{lote.Id}", abrir.Ruta());
        Assert.Contains("se actualiza desde la fuente", Mensaje(detalle));
        Assert.Contains("conteo físico", Mensaje(detalle));
        Assert.Null(detalle.QuerySelector("#ajustar-otro"));
        Assert.Contains("conteo físico", Mensaje(await Navegador.DocumentoAsync(forzado)));
        await using var db = bd.CrearContexto();
        Assert.Equal(20, (await db.Stocks.SingleAsync(s => s.IdLote == lote.Id)).Cantidad);
        Assert.False(await db.Movimientos.AnyAsync(m => m.IdLote == lote.Id));
    }

    [Fact]
    public async Task HU18_CA5_UnLoteAnuladoDejaDeSumarseYSeConservaEnElHistorial()
    {
        var (producto, almacen, _) = await ProductoAsync();
        await LoteAsync(producto, almacen, 8);
        var anulado = await LoteAsync(producto, almacen, 30);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        var sinMotivo = await jefe.EnviarAsync($"/Lotes/Detalle/{anulado.Id}", $"/Lotes/Anular/{anulado.Id}", new Dictionary<string, string> { ["motivo"] = "mal" });
        var conMotivo = await jefe.EnviarAsync($"/Lotes/Detalle/{anulado.Id}", $"/Lotes/Anular/{anulado.Id}",
            new Dictionary<string, string> { ["motivo"] = "Lote retirado por alerta sanitaria" });

        Assert.Contains("al menos 10 caracteres", Mensaje(await Navegador.DocumentoAsync(sinMotivo)));
        var documento = await Navegador.DocumentoAsync(conMotivo);
        Assert.Contains("ya no se suma", Mensaje(documento));
        Assert.Contains("Lote retirado por alerta sanitaria", documento.QuerySelector("#aviso-anulado")!.TextContent);
        await using var db = bd.CrearContexto();
        var lote = await db.Lotes.SingleAsync(l => l.Id == anulado.Id);
        Assert.Equal(EstadoLote.Anulado, lote.Estado);
        Assert.Equal(8, (await db.StockProductos.SingleAsync(s => s.IdProducto == producto.Id)).StockTotal);
        Assert.True(await db.Stocks.AnyAsync(s => s.IdLote == anulado.Id && s.Cantidad == 30));
        var (_, detalle) = await jefe.PaginaAsync($"/Productos/Detalle/{producto.Id}");
        Assert.NotNull(detalle.QuerySelector($"#tabla-lotes tr[data-lote='{anulado.NumeroLote}']"));
        Assert.Equal("8", detalle.QuerySelector("#stock-total")!.TextContent.Trim());
    }

    [Fact]
    public async Task HU18_EliminarUnLoteConMovimientosLoAnulaYUnoSinDependenciasSeBorra()
    {
        var (producto, almacen, _) = await ProductoAsync();
        var conHistorial = await LoteAsync(producto, almacen, 10);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        await (await jefe.FormularioAsync($"/Lotes/Ajustar/{conHistorial.Id}?almacen={almacen.Id}")).Con("CantidadNueva", "9")
            .Con("Motivo", "Unidad dañada en la recepción").EnviarAsync();
        var vacio = await (await jefe.FormularioAsync($"/Lotes/Crear?producto={producto.Id}")).Con("NumeroLote", Unico("LV")).EnviarAsync();
        var idVacio = int.Parse(vacio.Ruta().Split('/')[^1]);

        var anular = await jefe.EnviarAsync($"/Lotes/Detalle/{conHistorial.Id}", $"/Lotes/Eliminar/{conHistorial.Id}");
        var borrar = await jefe.EnviarAsync($"/Lotes/Detalle/{idVacio}", $"/Lotes/Eliminar/{idVacio}");

        Assert.Contains("se anuló en lugar de eliminarse", Mensaje(await Navegador.DocumentoAsync(anular)));
        Assert.Equal($"/Productos/Detalle/{producto.Id}", borrar.Ruta());
        await using var db = bd.CrearContexto();
        Assert.Equal(EstadoLote.Anulado, (await db.Lotes.SingleAsync(l => l.Id == conHistorial.Id)).Estado);
        Assert.False(await db.Lotes.AnyAsync(l => l.Id == idVacio));
    }

    [Fact]
    public async Task HU18_ConcurrenciaOptimista_UnAjusteConElStockDesactualizadoSeRechaza()
    {
        var (producto, almacen, _) = await ProductoAsync();
        var lote = await LoteAsync(producto, almacen, 20);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);
        using var admin = await Navegador.ConSesionAsync(bd, UsuariosPrueba.Administrador);
        var pagina = $"/Lotes/Ajustar/{lote.Id}?almacen={almacen.Id}";
        var primero = await jefe.FormularioAsync(pagina);
        var segundo = await admin.FormularioAsync(pagina);

        await segundo.Con("CantidadNueva", "15").Con("Motivo", "Conteo del administrador").EnviarAsync();
        var respuesta = await primero.Con("CantidadNueva", "12").Con("Motivo", "Conteo del jefe de almacén").EnviarAsync();

        Assert.Contains("Otro usuario modificó este registro", Mensaje(await Navegador.DocumentoAsync(respuesta)));
        await using var db = bd.CrearContexto();
        Assert.Equal(15, (await db.Stocks.SingleAsync(s => s.IdLote == lote.Id)).Cantidad);
        Assert.Equal(1, await db.Movimientos.CountAsync(m => m.IdLote == lote.Id));
    }

    [Fact]
    public async Task HU18_EditarUnLoteDeLatgroupLoMarcaComoModificado()
    {
        var (producto, almacen, _) = await ProductoAsync(OrigenDato.Latgroup);
        var lote = await LoteAsync(producto, almacen, 20, OrigenDato.Latgroup);
        using var jefe = await Navegador.ConSesionAsync(bd, UsuariosPrueba.JefeAlmacen);

        await (await jefe.FormularioAsync($"/Lotes/Editar/{lote.Id}")).Con("FechaVencimiento", "2029-12-31").EnviarAsync();

        await using var db = bd.CrearContexto();
        var guardado = await db.Lotes.SingleAsync(l => l.Id == lote.Id);
        Assert.True(guardado.ModificadoEnSbi);
        Assert.Equal(new DateOnly(2029, 12, 31), guardado.FechaVencimiento);
        Assert.True(await db.Auditorias.AnyAsync(a => a.Entidad == "lote" && a.IdRegistro == lote.Id.ToString() && a.Accion == AccionAuditoria.Modificar));
    }
}
