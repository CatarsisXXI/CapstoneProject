using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SBI.Dominio.Comun;
using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Dominio.Parametros;
using SBI.Dominio.Reglas;
using SBI.Dominio.Seguridad;
using SBI.Infraestructura.Datos;
using SBI.Infraestructura.Identidad;

namespace SBI.Pruebas.Infraestructura;

[Collection(ColeccionBaseDatos.Nombre)]
[Trait(TiposPrueba.Clave, TiposPrueba.Integracion)]
public class MigracionesPruebas(BaseDatosPrueba bd)
{
    [Fact]
    public async Task LasMigracionesEstanAplicadasEnLaBaseDePruebas()
    {
        await using var db = bd.CrearContexto();

        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.Contains(await db.Database.GetAppliedMigrationsAsync(), m => m.EndsWith("_Inicial", StringComparison.Ordinal));
    }

    [Fact]
    public async Task LaBaseUsaLaCollationSinMayusculasNiTildes()
    {
        await using var db = bd.CrearContexto();

        Assert.Equal(SbiDbContext.Collation, await ConsultaSql.EscalarAsync<string>(db, "SELECT CAST(DATABASEPROPERTYEX(DB_NAME(), 'Collation') AS nvarchar(128))"));
    }

    [Fact]
    public async Task ExistenLosCincoEsquemasYLosObjetosProgramables()
    {
        await using var db = bd.CrearContexto();

        var esquemas = await ConsultaSql.FilasAsync(db, "SELECT name FROM sys.schemas WHERE name IN ('seg', 'inv', 'etl', 'dw', 'rpt')");
        Assert.Equal(5, esquemas.Count);

        foreach (var (_, nombre) in ScriptsSql.Objetos)
        {
            Assert.NotNull(await ConsultaSql.EscalarAsync<int?>(db, "SELECT OBJECT_ID(@nombre)", ("@nombre", nombre)));
        }
    }

    [Fact]
    public async Task LasTablasUsanSnakeCaseSingularEnSuEsquema()
    {
        await using var db = bd.CrearContexto();

        var tablas = (await ConsultaSql.FilasAsync(db,
            "SELECT s.name + '.' + t.name AS tabla FROM sys.tables t JOIN sys.schemas s ON s.schema_id = t.schema_id WHERE s.name <> 'dbo'"))
            .Select(f => (string)f["tabla"]!).ToList();

        Assert.Contains("inv.producto", tablas);
        Assert.Contains("inv.conteo_detalle", tablas);
        Assert.Contains("seg.usuario", tablas);
        Assert.Contains("seg.rol_claim", tablas);
        Assert.Contains("etl.stg_inventario", tablas);
        Assert.Contains("dw.hecho_inventario", tablas);
        Assert.Contains("rpt.reporte", tablas);
        Assert.All(tablas, t => Assert.Equal(t.ToLowerInvariant(), t));
    }

    [Fact]
    public async Task ElCalendarioCubreDel2024Al2028()
    {
        await using var db = bd.CrearContexto();

        Assert.Equal(1827, await db.DimTiempo.CountAsync());
        var dia = await db.DimTiempo.SingleAsync(d => d.IdFecha == 20261010);
        Assert.Equal("Sábado", dia.NombreDia);
        Assert.Equal("Octubre", dia.NombreMes);
        Assert.True(dia.EsFinDeSemana);
        Assert.Equal(6, dia.DiaSemana);
    }

    [Fact]
    public void LaMigracionInicialEjecutaTodosLosScripts()
    {
        Assert.Equal(
            ["010_inv_vistas.sql", "020_etl_funciones.sql", "021_etl_validar_carga.sql", "022_etl_distribuir_archivo.sql",
             "023_etl_aplicar_carga.sql", "030_dw_procedimientos.sql", "040_dw_vistas.sql", "050_dw_dim_tiempo.sql", "060_inv_disparadores.sql"],
            ScriptsSql.Archivos());
        Assert.All(ScriptsSql.Archivos(), a => Assert.NotEmpty(ScriptsSql.Lotes(a)));
    }
}

[Collection(ColeccionBaseDatos.Nombre)]
[Trait(TiposPrueba.Clave, TiposPrueba.Integracion)]
public class InicializadorDatosPruebas(BaseDatosPrueba bd)
{
    [Fact]
    public async Task SiembraPerfilesConSuMatrizPorDefecto()
    {
        await using var db = bd.CrearContexto();

        foreach (var perfil in Perfiles.Todos)
        {
            var rol = await db.Roles.SingleAsync(r => r.Name == perfil.Nombre);
            var permisos = await db.RoleClaims.Where(c => c.RoleId == rol.Id && c.ClaimType == Permisos.TipoClaim)
                .Select(c => c.ClaimValue!).ToListAsync();

            Assert.True(rol.EsSistema);
            Assert.Equal(perfil.PermisosPorDefecto.Order(), permisos.Order());
        }
    }

    [Fact]
    public async Task SiembraParametrosReportesYAdministrador()
    {
        await using var db = bd.CrearContexto();

        Assert.Equal(ParametrosSistema.Todos.Select(p => p.Clave).Order(), (await db.Parametros.Select(p => p.Clave).ToListAsync()).Order());
        Assert.Equal("90", (await db.Parametros.SingleAsync(p => p.Clave == ParametrosSistema.DiasAlertaVencimiento)).Valor);
        Assert.Equal(12, await db.Reportes.CountAsync());
        Assert.Equal(12, await db.Reportes.CountAsync(r => r.Activo));

        var admin = await db.Users.SingleAsync(u => u.UserName == InicializadorDatos.UsuarioAdministrador);
        Assert.Equal(EstadoUsuario.Activo, admin.Estado);
        Assert.True(admin.DebeCambiarClave);
        Assert.NotNull(admin.PasswordHash);
    }

    [Fact]
    public async Task EsIdempotenteYNoPisaLosCambiosDelAdministrador()
    {
        await using var alcance = bd.Fabrica.Services.CreateAsyncScope();
        var db = alcance.ServiceProvider.GetRequiredService<SbiDbContext>();
        var inicializador = alcance.ServiceProvider.GetRequiredService<InicializadorDatos>();
        var consulta = await db.Roles.SingleAsync(r => r.Name == Perfiles.Consulta);
        var quitado = await db.RoleClaims.SingleAsync(c => c.RoleId == consulta.Id && c.ClaimValue == Permisos.VerReporte("R04"));

        await using var transaccion = await db.Database.BeginTransactionAsync();
        db.RoleClaims.Remove(quitado);
        await db.SaveChangesAsync();
        var antes = await db.RoleClaims.CountAsync();

        await inicializador.EjecutarAsync();
        await inicializador.EjecutarAsync();

        Assert.Equal(antes, await db.RoleClaims.CountAsync());
        Assert.False(await db.RoleClaims.AnyAsync(c => c.RoleId == consulta.Id && c.ClaimValue == Permisos.VerReporte("R04")));
        Assert.Equal(6, await db.Roles.CountAsync());
        Assert.Equal(1, await db.Users.CountAsync(u => u.UserName == InicializadorDatos.UsuarioAdministrador));
        Assert.Equal(ParametrosSistema.Todos.Count, await db.Parametros.CountAsync());
        Assert.Equal(12, await db.Reportes.CountAsync());
    }

    [Fact]
    public async Task AlActivarseUnReporteSuPermisoSeAgregaUnaSolaVezALosPerfilesQueLoTienenPorDefecto()
    {
        // Simula una base creada antes del Sprint 3: R09 a R11 inactivos y sin permisos asignados.
        await using var alcance = bd.Fabrica.Services.CreateAsyncScope();
        var db = alcance.ServiceProvider.GetRequiredService<SbiDbContext>();
        var inicializador = alcance.ServiceProvider.GetRequiredService<InicializadorDatos>();
        string[] sprint3 = [Permisos.VerReporte("R09"), Permisos.VerReporte("R10"), Permisos.VerReporte("R11")];
        await using var transaccion = await db.Database.BeginTransactionAsync();
        await db.Reportes.Where(r => r.Codigo == "R09" || r.Codigo == "R10" || r.Codigo == "R11")
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Activo, false));
        await db.RoleClaims.Where(c => sprint3.Contains(c.ClaimValue!)).ExecuteDeleteAsync();

        await inicializador.EjecutarAsync();

        async Task<HashSet<string>> PermisosAsync(string perfil) =>
            (await db.RoleClaims.Where(c => c.ClaimType == Permisos.TipoClaim && db.Roles.Any(r => r.Id == c.RoleId && r.Name == perfil))
                .Select(c => c.ClaimValue!).ToListAsync()).ToHashSet();
        Assert.Equal(3, await db.Reportes.CountAsync(r => sprint3.Contains(r.Permiso) && r.Activo));
        foreach (var perfil in Perfiles.Todos)
        {
            var actuales = await PermisosAsync(perfil.Nombre);
            Assert.All(sprint3, p => Assert.Equal(perfil.PermisosPorDefecto.Contains(p), actuales.Contains(p)));
        }

        // Si el administrador se lo quita a un perfil, el siguiente arranque no lo repone.
        var compras = await db.Roles.SingleAsync(r => r.Name == Perfiles.ResponsableCompras);
        await db.RoleClaims.Where(c => c.RoleId == compras.Id && c.ClaimValue == Permisos.VerReporte("R11")).ExecuteDeleteAsync();
        await inicializador.EjecutarAsync();
        Assert.DoesNotContain(Permisos.VerReporte("R11"), await PermisosAsync(Perfiles.ResponsableCompras));
        Assert.Contains(Permisos.VerReporte("R09"), await PermisosAsync(Perfiles.ResponsableCompras));
    }

    [Fact]
    public async Task SinAdministradorActivoNiClaveInicialSeDetieneConUnMensajeClaro()
    {
        await using var alcance = bd.Fabrica.Services.CreateAsyncScope();
        var servicios = alcance.ServiceProvider;
        var db = servicios.GetRequiredService<SbiDbContext>();
        await using var transaccion = await db.Database.BeginTransactionAsync();
        await db.Users.Where(u => u.UserName == InicializadorDatos.UsuarioAdministrador)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.Estado, EstadoUsuario.Inactivo));

        var sinClave = new ConfigurationBuilder().Build();
        var inicializador = new InicializadorDatos(db, servicios.GetRequiredService<RoleManager<Rol>>(),
            servicios.GetRequiredService<UserManager<Usuario>>(), sinClave, NullLogger<InicializadorDatos>.Instance);

        var error = await Assert.ThrowsAsync<ConfiguracionFaltanteException>(() => inicializador.EjecutarAsync());
        Assert.Contains("Semilla:ClaveAdministrador", error.Message);
    }

    [Fact]
    public async Task RestablecerAdministradorDevuelveElAccesoConLaClaveTemporalYExigeCambiarla()
    {
        // Clave perdida: otra contraseña, cuenta inactiva y bloqueada.
        await using (var alcance = bd.Fabrica.Services.CreateAsyncScope())
        {
            var usuarios = alcance.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
            var admin = (await usuarios.FindByNameAsync(InicializadorDatos.UsuarioAdministrador))!;
            await usuarios.RemovePasswordAsync(admin);
            await usuarios.AddPasswordAsync(admin, "Clave-Olvidada-2026!x");
            admin.Estado = EstadoUsuario.Inactivo;
            admin.DebeCambiarClave = false;
            await usuarios.UpdateAsync(admin);
            await usuarios.SetLockoutEndDateAsync(admin, DateTimeOffset.Now.AddHours(1));

            await alcance.ServiceProvider.GetRequiredService<InicializadorDatos>().RestablecerAdministradorAsync();
        }

        using var navegador = new SBI.Pruebas.Web.Navegador(bd);
        var ingreso = await navegador.IniciarSesionAsync(InicializadorDatos.UsuarioAdministrador, bd.ClaveAdministrador);

        Assert.Equal("/Cuenta/CambiarClave", ingreso.RequestMessage!.RequestUri!.AbsolutePath);
        await using var db = bd.CrearContexto();
        var restablecido = await db.Users.SingleAsync(u => u.UserName == InicializadorDatos.UsuarioAdministrador);
        Assert.Equal(EstadoUsuario.Activo, restablecido.Estado);
        Assert.True(restablecido.DebeCambiarClave);
        Assert.True(restablecido.LockoutEnd is null || restablecido.LockoutEnd < DateTimeOffset.Now);
    }

    [Fact]
    public async Task RestablecerAdministradorConUnaClaveDebilNoQuitaLaClaveActual()
    {
        await using var alcance = bd.Fabrica.Services.CreateAsyncScope();
        var servicios = alcance.ServiceProvider;
        var claveDebil = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [InicializadorDatos.ClaveSemilla] = "corta" }).Build();
        var inicializador = new InicializadorDatos(servicios.GetRequiredService<SbiDbContext>(), servicios.GetRequiredService<RoleManager<Rol>>(),
            servicios.GetRequiredService<UserManager<Usuario>>(), claveDebil, NullLogger<InicializadorDatos>.Instance);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => inicializador.RestablecerAdministradorAsync());

        Assert.Contains("al menos 10 caracteres", error.Message);
        using var navegador = new SBI.Pruebas.Web.Navegador(bd);
        var ingreso = await navegador.IniciarSesionAsync(InicializadorDatos.UsuarioAdministrador, bd.ClaveAdministrador);
        Assert.Equal("/Cuenta/CambiarClave", ingreso.RequestMessage!.RequestUri!.AbsolutePath);
    }
}

[Collection(ColeccionBaseDatos.Nombre)]
[Trait(TiposPrueba.Clave, TiposPrueba.Integracion)]
public class RestriccionesPruebas(BaseDatosPrueba bd)
{
    [Fact]
    public async Task ElStockNegativoSeRechaza()
    {
        await using var db = bd.CrearContexto();
        await using var transaccion = await db.Database.BeginTransactionAsync();
        var datos = new DatosPrueba(db);
        var (categoria, unidad) = await datos.CatalogosAsync();
        var producto = await datos.ProductoAsync(categoria, unidad);
        var almacen = await datos.AlmacenAsync();
        var lote = await datos.LoteAsync(producto, almacen, 5);

        var stock = await db.Stocks.SingleAsync(s => s.IdLote == lote.Id);
        stock.Cantidad = -1;

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Contains("ck_stock_cantidad", error.InnerException!.Message);
    }

    [Fact]
    public async Task HU17_CA2_ElMinimoMayorQueElMaximoSeRechaza()
    {
        await using var db = bd.CrearContexto();
        await using var transaccion = await db.Database.BeginTransactionAsync();
        var (categoria, unidad) = await new DatosPrueba(db).CatalogosAsync();

        db.Productos.Add(new Producto { Codigo = "P-MINMAX", Nombre = "Prueba", IdCategoria = categoria.Id, IdUnidadMedida = unidad.Id, StockMinimo = 10, StockMaximo = 5 });

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Contains("ck_producto_stock_maximo", error.InnerException!.Message);
    }

    [Fact]
    public async Task HU17_CA2_ElCodigoDeProductoRepetidoSeRechaza()
    {
        await using var db = bd.CrearContexto();
        await using var transaccion = await db.Database.BeginTransactionAsync();
        var datos = new DatosPrueba(db);
        var (categoria, unidad) = await datos.CatalogosAsync();
        var producto = await datos.ProductoAsync(categoria, unidad);

        db.Productos.Add(new Producto { Codigo = producto.Codigo, Nombre = "Otro", IdCategoria = categoria.Id, IdUnidadMedida = unidad.Id });

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Contains("ux_producto_codigo", error.InnerException!.Message);
    }

    [Fact]
    public async Task ElLoteDuplicadoDelMismoProductoSeRechaza()
    {
        await using var db = bd.CrearContexto();
        await using var transaccion = await db.Database.BeginTransactionAsync();
        var datos = new DatosPrueba(db);
        var (categoria, unidad) = await datos.CatalogosAsync();
        var producto = await datos.ProductoAsync(categoria, unidad);
        var lote = await datos.LoteAsync(producto, await datos.AlmacenAsync(), 1);

        db.Lotes.Add(new Lote { IdProducto = producto.Id, NumeroLote = lote.NumeroLote, CostoUnitario = 1 });

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Contains("ux_lote_id_producto_numero_lote", error.InnerException!.Message);
    }

    [Fact]
    public async Task HU18_CA2_ElVencimientoAnteriorALaFabricacionSeRechaza()
    {
        await using var db = bd.CrearContexto();
        await using var transaccion = await db.Database.BeginTransactionAsync();
        var datos = new DatosPrueba(db);
        var (categoria, unidad) = await datos.CatalogosAsync();
        var producto = await datos.ProductoAsync(categoria, unidad);

        db.Lotes.Add(new Lote
        {
            IdProducto = producto.Id, NumeroLote = "L-FECHAS", CostoUnitario = 1,
            FechaFabricacion = new DateOnly(2026, 5, 1), FechaVencimiento = new DateOnly(2026, 4, 30)
        });

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Contains("ck_lote_vencimiento", error.InnerException!.Message);
    }

    [Fact]
    public async Task UnRegistroDeStockPorLoteYAlmacen()
    {
        await using var db = bd.CrearContexto();
        await using var transaccion = await db.Database.BeginTransactionAsync();
        var datos = new DatosPrueba(db);
        var (categoria, unidad) = await datos.CatalogosAsync();
        var producto = await datos.ProductoAsync(categoria, unidad);
        var almacen = await datos.AlmacenAsync();
        var lote = await datos.LoteAsync(producto, almacen, 1);

        db.Stocks.Add(new Stock { IdLote = lote.Id, IdAlmacen = almacen.Id, Cantidad = 2, FechaActualizacion = DateTime.Now });

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Contains("ux_stock_id_lote_id_almacen", error.InnerException!.Message);
    }

    [Fact]
    public async Task HU14_CA3_UnConteoCerradoNoSePuedeModificar()
    {
        await using var db = bd.CrearContexto();
        await using var transaccion = await db.Database.BeginTransactionAsync();
        var datos = new DatosPrueba(db);
        var (categoria, unidad) = await datos.CatalogosAsync();
        var producto = await datos.ProductoAsync(categoria, unidad);
        var almacen = await datos.AlmacenAsync();
        var lote = await datos.LoteAsync(producto, almacen, 10);
        var idAdmin = await db.Users.Where(u => u.UserName == InicializadorDatos.UsuarioAdministrador).Select(u => u.Id).SingleAsync();

        var conteo = new Conteo { FechaConteo = new DateOnly(2026, 10, 10), IdAlmacen = almacen.Id, IdUsuarioResponsable = idAdmin, FechaApertura = DateTime.Now };
        conteo.Detalles.Add(new ConteoDetalle { IdLote = lote.Id, StockSistema = 10, CantidadContada = 8 });
        db.Conteos.Add(conteo);
        await db.SaveChangesAsync();

        var detalle = conteo.Detalles.Single();
        Assert.Equal(-2, detalle.Diferencia);

        conteo.Estado = EstadoConteo.Cerrado;
        conteo.FechaCierre = DateTime.Now;
        await db.SaveChangesAsync();

        detalle.CantidadContada = 10;
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Contains("conteo cerrado", error.InnerException!.Message);
    }
}

/// <summary>La vista inv.vw_stock_producto y la regla ReglasStock.Estado dan el mismo resultado.</summary>
[Collection(ColeccionBaseDatos.Nombre)]
[Trait(TiposPrueba.Clave, TiposPrueba.Integracion)]
public class CoherenciaVistasPruebas(BaseDatosPrueba bd)
{
    private static readonly DateOnly Hoy = DateOnly.FromDateTime(DateTime.Today);

    [Fact]
    public async Task EstadoDeLaVistaCoincideConLaReglaDelDominio()
    {
        await using var db = bd.CrearContexto();
        await using var transaccion = await db.Database.BeginTransactionAsync();
        var datos = new DatosPrueba(db);
        var (categoria, unidad) = await datos.CatalogosAsync();
        var aprobados = await datos.AlmacenAsync(TipoAlmacen.Aprobados);
        var cuarentena = await datos.AlmacenAsync(TipoAlmacen.Cuarentena);

        var casos = new List<(Producto Producto, EstadoStock Esperado)>();
        async Task Caso(EstadoStock esperado, decimal minimo, decimal? maximo, params (Almacen Almacen, decimal Cantidad, DateOnly? Vence, EstadoLote Estado)[] lotes)
        {
            var producto = await datos.ProductoAsync(categoria, unidad, minimo, maximo);
            foreach (var l in lotes)
            {
                await datos.LoteAsync(producto, l.Almacen, l.Cantidad, l.Vence, l.Estado);
            }

            casos.Add((producto, esperado));
        }

        await Caso(EstadoStock.SinStock, 10, null);                                                    // sin lotes (HU01 CA3)
        await Caso(EstadoStock.BajoMinimo, 10, 20, (aprobados, 5, Hoy.AddDays(200), EstadoLote.Activo));
        await Caso(EstadoStock.Normal, 10, 20, (aprobados, 10, Hoy.AddDays(200), EstadoLote.Activo));      // igual al mínimo
        await Caso(EstadoStock.Normal, 10, 20, (aprobados, 20, null, EstadoLote.Activo));                 // igual al máximo
        await Caso(EstadoStock.Sobreinventario, 10, 20, (aprobados, 21, null, EstadoLote.Activo));
        await Caso(EstadoStock.Normal, 10, null, (aprobados, 100000, null, EstadoLote.Activo));           // sin máximo
        await Caso(EstadoStock.Normal, 0, null, (aprobados, 0.5m, null, EstadoLote.Activo));              // mínimo 0
        await Caso(EstadoStock.SinStock, 10, null, (aprobados, 50, Hoy.AddDays(-1), EstadoLote.Activo));   // vencido (DD26)
        await Caso(EstadoStock.Normal, 10, null, (aprobados, 15, Hoy, EstadoLote.Activo));                // vence hoy: disponible
        await Caso(EstadoStock.SinStock, 10, null, (cuarentena, 50, null, EstadoLote.Activo));            // cuarentena (DD31)
        await Caso(EstadoStock.SinStock, 10, null, (aprobados, 50, null, EstadoLote.Anulado));            // anulado (DD26)
        await Caso(EstadoStock.BajoMinimo, 10, null,
            (aprobados, 4, null, EstadoLote.Activo), (cuarentena, 30, null, EstadoLote.Activo), (aprobados, 9, Hoy.AddDays(-5), EstadoLote.Activo));

        var filas = (await ConsultaSql.FilasAsync(db, "SELECT id_producto, stock_total, stock_disponible, stock_minimo, stock_maximo, estado FROM inv.vw_stock_producto"))
            .ToDictionary(f => (int)f["id_producto"]!);

        foreach (var (producto, esperado) in casos)
        {
            var fila = filas[producto.Id];
            var regla = ReglasStock.Estado((decimal)fila["stock_disponible"]!, (decimal)fila["stock_minimo"]!, (decimal?)fila["stock_maximo"]);

            Assert.Equal(esperado, regla);
            Assert.Equal(CodigoBd.Codigo(regla), (string)fila["estado"]!);
        }

        var mixto = filas[casos[^1].Producto.Id];
        Assert.Equal(43m, (decimal)mixto["stock_total"]!);
        Assert.Equal(4m, (decimal)mixto["stock_disponible"]!);
    }

    [Fact]
    public async Task EstadoDeVencimientoDeLaVistaCoincideConLaReglaDelDominio()
    {
        await using var db = bd.CrearContexto();
        await using var transaccion = await db.Database.BeginTransactionAsync();
        var datos = new DatosPrueba(db);
        var (categoria, unidad) = await datos.CatalogosAsync();
        var almacen = await datos.AlmacenAsync();
        var producto = await datos.ProductoAsync(categoria, unidad);

        var vencimientos = new DateOnly?[] { Hoy.AddDays(-1), Hoy, Hoy.AddDays(90), Hoy.AddDays(91), null };
        var lotes = new List<(Lote Lote, DateOnly? Vence)>();
        foreach (var vence in vencimientos)
        {
            lotes.Add((await datos.LoteAsync(producto, almacen, 1, vence), vence));
        }

        var filas = (await ConsultaSql.FilasAsync(db, "SELECT id_lote, estado_vencimiento, dias_restantes FROM inv.vw_stock_lote WHERE id_producto = @p", ("@p", producto.Id)))
            .ToDictionary(f => (int)f["id_lote"]!);

        foreach (var (lote, vence) in lotes)
        {
            var esperado = ReglasVencimiento.Estado(vence, Hoy, ReglasVencimiento.HorizontePorDefecto);
            Assert.Equal(CodigoBd.Codigo(esperado), (string)filas[lote.Id]["estado_vencimiento"]!);
        }

        Assert.Equal(["Vencido", "Por vencer", "Por vencer", "Vigente", "Vigente"],
            lotes.Select(l => (string)filas[l.Lote.Id]["estado_vencimiento"]!));
    }

    [Fact]
    public async Task ElFiltroDeAlmacenLimitaElCalculo()
    {
        await using var db = bd.CrearContexto();
        await using var transaccion = await db.Database.BeginTransactionAsync();
        var datos = new DatosPrueba(db);
        var (categoria, unidad) = await datos.CatalogosAsync();
        var a1 = await datos.AlmacenAsync();
        var a2 = await datos.AlmacenAsync();
        var producto = await datos.ProductoAsync(categoria, unidad, 10);
        await datos.LoteAsync(producto, a1, 8);
        await datos.LoteAsync(producto, a2, 7);

        var total = await ConsultaSql.FilasAsync(db, "SELECT stock_disponible, estado FROM inv.fn_stock_producto(NULL) WHERE id_producto = @p", ("@p", producto.Id));
        var soloA1 = await ConsultaSql.FilasAsync(db, "SELECT stock_disponible, estado FROM inv.fn_stock_producto(@a) WHERE id_producto = @p", ("@a", a1.Id), ("@p", producto.Id));

        Assert.Equal(15m, (decimal)total[0]["stock_disponible"]!);
        Assert.Equal("Normal", total[0]["estado"]);
        Assert.Equal(8m, (decimal)soloA1[0]["stock_disponible"]!);
        Assert.Equal("Bajo mínimo", soloA1[0]["estado"]);
    }

    [Theory]
    [InlineData("20131312955")]
    [InlineData("10467793549")]
    [InlineData("20000000010")]
    [InlineData("20000000061")]
    [InlineData("20131312954")]
    [InlineData("30131312955")]
    [InlineData("2013131295")]
    public async Task ElRucDelProcedimientoCoincideConElDelDominio(string ruc)
    {
        await using var db = bd.CrearContexto();

        var valido = await ConsultaSql.EscalarAsync<bool>(db, "SELECT etl.fn_ruc_valido(@r)", ("@r", ruc));

        Assert.Equal(Ruc.EsValido(ruc), valido);
    }

    [Theory]
    [InlineData("1,234.56", 1234.56)]
    [InlineData("1.234,56", 1234.56)]
    [InlineData("12,5", 12.5)]
    [InlineData(" 7 ", 7.0)]
    [InlineData("-3", -3.0)]
    [InlineData("abc", null)]
    [InlineData("", null)]
    public async Task ConversionDeTextoADecimalComoEnElSprint1(string texto, double? esperado)
    {
        await using var db = bd.CrearContexto();

        var valor = await ConsultaSql.EscalarAsync<decimal?>(db, "SELECT etl.fn_a_decimal(@t)", ("@t", texto));

        Assert.Equal(esperado is null ? null : (decimal)esperado, valor);
    }

    [Theory]
    [InlineData("2026-12-31", "2026-12-31")]
    [InlineData("31/12/2026", "2026-12-31")]
    [InlineData("31-12-2026", "2026-12-31")]
    [InlineData("2026/12/31", "2026-12-31")]
    [InlineData("46387", "2026-12-31")]
    [InlineData("31/02/2026", null)]
    [InlineData("mañana", null)]
    public async Task ConversionDeTextoAFechaConLosFormatosDelSprint1(string texto, string? esperado)
    {
        await using var db = bd.CrearContexto();

        var fecha = await ConsultaSql.EscalarAsync<DateTime?>(db, "SELECT CAST(etl.fn_a_fecha(@t) AS datetime2)", ("@t", texto));

        Assert.Equal(esperado is null ? null : DateTime.Parse(esperado, System.Globalization.CultureInfo.InvariantCulture), fecha);
    }
}
