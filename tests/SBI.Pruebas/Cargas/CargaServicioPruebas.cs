using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using SBI.Dominio.Entidades;
using SBI.Dominio.Enumeraciones;
using SBI.Infraestructura.Cargas;
using SBI.Infraestructura.Datos;
using SBI.Pruebas.Infraestructura;

namespace SBI.Pruebas.Cargas;

/// <summary>Migración y sincronización desde latgroup con una fuente falsa (HU21).</summary>
[Collection(ColeccionBaseDatos.Nombre)]
[Trait(TiposPrueba.Clave, TiposPrueba.Integracion)]
public class CargaServicioPruebas(BaseDatosPrueba bd) : IAsyncLifetime
{
    public Task InitializeAsync() => bd.LimpiarDatosOperativosAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<ResumenCarga> CargarAsync(IFuenteInventario fuente, bool simular = false)
    {
        await using var db = bd.CrearContexto();
        return await new CargaServicio(db, NullLogger<CargaServicio>.Instance)
            .EjecutarAsync(fuente, new OpcionesCarga(simular, UsuarioSistema: "pruebas"));
    }

    [Fact]
    public async Task HU21_CA1_MigracionCompletaCargaTodoYGeneraElCorte()
    {
        var fuente = FuenteFalsa.Basica(10);
        fuente.Stock(101, 2, 7);

        var r = await CargarAsync(fuente);

        Assert.Equal(EstadoCarga.Completada, r.Estado);
        Assert.Equal(0, r.FilasRechazadas);
        Assert.NotNull(r.IdCorte);
        await using var db = bd.CrearContexto();
        Assert.Equal(10, await db.Productos.CountAsync(p => p.Origen == OrigenDato.Latgroup));
        Assert.Equal(10, await db.Lotes.CountAsync());
        Assert.Equal(11, await db.Stocks.CountAsync());
        Assert.Equal(550m, await db.Stocks.Where(s => s.Almacen!.IdOrigen == "1").SumAsync(s => s.Cantidad));
        Assert.Equal(7m, await db.Stocks.Where(s => s.Almacen!.IdOrigen == "2").SumAsync(s => s.Cantidad));
        Assert.Equal(10, await db.Movimientos.CountAsync(m => m.Tipo == TipoMovimiento.Salida && m.DocumentoReferencia == "MSV"));
        Assert.Equal(11, await db.Movimientos.CountAsync(m => m.Tipo == TipoMovimiento.Sincronizacion));
        Assert.Equal(11, await db.HechosInventario.CountAsync(h => h.IdCorte == r.IdCorte));
        Assert.Equal(10, await db.Cargas.Where(c => c.Id == r.IdCarga).Select(c => c.ProductosFuente).SingleAsync());
    }

    [Fact]
    public async Task HU21_CA1_FilasRechazadasQuedanListadasConSuMotivo()
    {
        var fuente = FuenteFalsa.Basica(10);
        fuente.Producto(11, minimo: "50", maximo: "10");
        fuente.Lote(111, 11, "L011");
        fuente.Stock(111, 1, 5);
        fuente.Stock(102, 2, -3);

        var r = await CargarAsync(fuente);

        Assert.Equal(EstadoCarga.Completada, r.Estado);
        await using var db = bd.CrearContexto();
        var rechazos = await db.Rechazos.Where(x => x.IdCarga == r.IdCarga && x.Severidad == Severidad.Rechazo).ToListAsync();
        Assert.Contains(rechazos, x => x.Entidad == "producto" && x.ClaveOrigen == "11" && x.Motivo == "El stock mínimo es mayor que el stock máximo.");
        Assert.Contains(rechazos, x => x.Entidad == "lote" && x.ClaveOrigen == "111" && x.Motivo.Contains("producto del lote fue rechazado"));
        Assert.Contains(rechazos, x => x.Entidad == "stock" && x.ClaveOrigen == "111-1" && x.Motivo.Contains("lote fue rechazado"));
        Assert.Contains(rechazos, x => x.Entidad == "stock" && x.ClaveOrigen == "102-2" && x.Motivo == "Valor negativo en cantidad.");
        Assert.Equal(10, await db.Productos.CountAsync());
        Assert.False(await db.Stocks.AnyAsync(s => s.Cantidad < 0));
        Assert.Equal(rechazos.Count, r.FilasRechazadas);
        Assert.Contains(r.Motivos, m => m.Entidad == "stock" && m.Motivo == "Valor negativo en cantidad.");
    }

    [Fact]
    public async Task HU21_CA2_SimulacionMuestraElResumenSinModificarDatos()
    {
        var r = await CargarAsync(FuenteFalsa.Basica(10), simular: true);

        Assert.Equal(EstadoCarga.Simulada, r.Estado);
        Assert.True(r.Simulada);
        Assert.True(r.FilasInsertadas > 0);
        Assert.Contains(r.Entidades, e => e.Entidad == "producto" && e.Insertadas == 10);
        Assert.Null(r.IdCorte);
        await using var db = bd.CrearContexto();
        Assert.Equal(0, await db.Productos.CountAsync());
        Assert.Equal(0, await db.Lotes.CountAsync());
        Assert.Equal(0, await db.Stocks.CountAsync());
        Assert.Equal(0, await db.Movimientos.CountAsync());
        Assert.Equal(0, await db.Cortes.CountAsync());
    }

    [Fact]
    public async Task HU21_CA3_SincronizacionActualizaSinDuplicar()
    {
        await CargarAsync(FuenteFalsa.Basica(10));
        var segunda = FuenteFalsa.Basica(10, TipoCarga.Sincronizacion);
        segunda.QuitarFilas("producto", f => f[0] == "3");
        segunda.Producto(3, nombre: "PRODUCTO 3 RENOMBRADO");

        var r = await CargarAsync(segunda);

        Assert.Equal(EstadoCarga.Completada, r.Estado);
        Assert.Contains(r.Entidades, e => e.Entidad == "producto" && e.Insertadas == 0 && e.Actualizadas == 1);
        await using var db = bd.CrearContexto();
        Assert.Equal(10, await db.Productos.CountAsync());
        Assert.Equal("PRODUCTO 3 RENOMBRADO", await db.Productos.Where(p => p.IdOrigen == "3").Select(p => p.Nombre).SingleAsync());
        Assert.Equal(10, await db.Movimientos.CountAsync(m => m.Tipo == TipoMovimiento.Salida));
    }

    [Fact]
    public async Task HU21_CA3_ProductoModificadoEnElSbiNoSeSobrescribeYSeInformaLaDiferencia()
    {
        await CargarAsync(FuenteFalsa.Basica(10));
        await using (var db = bd.CrearContexto())
        {
            var producto = await db.Productos.SingleAsync(p => p.IdOrigen == "4");
            producto.Nombre = "NOMBRE CORREGIDO EN EL SBI";
            producto.StockMinimo = 99;
            producto.ModificadoEnSbi = true;
            await db.SaveChangesAsync();
        }

        var segunda = FuenteFalsa.Basica(10, TipoCarga.Sincronizacion);
        segunda.QuitarFilas("producto", f => f[0] == "4");
        segunda.Producto(4, nombre: "NOMBRE NUEVO EN LATGROUP", minimo: "1");

        var r = await CargarAsync(segunda);

        Assert.Equal(EstadoCarga.Completada, r.Estado);
        await using var verificacion = bd.CrearContexto();
        var guardado = await verificacion.Productos.SingleAsync(p => p.IdOrigen == "4");
        Assert.Equal("NOMBRE CORREGIDO EN EL SBI", guardado.Nombre);
        Assert.Equal(99, guardado.StockMinimo);
        var diferencia = await verificacion.Diferencias.SingleAsync(d => d.IdCarga == r.IdCarga && d.Campo == "nombre");
        Assert.Equal("NOMBRE CORREGIDO EN EL SBI", diferencia.ValorSbi);
        Assert.Equal("NOMBRE NUEVO EN LATGROUP", diferencia.ValorFuente);
        Assert.Equal(guardado.Id.ToString(), diferencia.IdRegistro);
        Assert.True(r.Diferencias >= 1);
    }

    [Fact]
    public async Task HU21_CA4_RechazoMayorAlVeintePorCientoAnulaLaCargaYConservaLosDatos()
    {
        var primera = await CargarAsync(FuenteFalsa.Basica(10));
        var segunda = FuenteFalsa.Basica(10, TipoCarga.Sincronizacion);
        for (var i = 1; i <= 4; i++)
        {
            // Producto rechazado: arrastra su lote, su stock y su movimiento (4 filas por producto).
            segunda.QuitarFilas("producto", f => f[0] == i.ToString());
            segunda.Producto(i, minimo: "abc");
        }

        var r = await CargarAsync(segunda);

        Assert.Equal(EstadoCarga.Fallida, r.Estado);
        Assert.True(r.PorcentajeRechazo > 20);
        Assert.Contains("datos anteriores quedan intactos", r.Mensaje);
        await using var db = bd.CrearContexto();
        Assert.Equal(10, await db.Productos.CountAsync());
        Assert.Equal(550m, await db.Stocks.SumAsync(s => s.Cantidad));
        Assert.Equal(1, await db.Cortes.CountAsync());
        Assert.Equal(primera.IdCorte, await db.Cortes.Select(c => (int?)c.IdCorte).SingleAsync());
    }

    [Fact]
    public async Task HU21_CA4_ExtraccionMenorAlOchentaPorCientoAnulaLaCarga()
    {
        await CargarAsync(FuenteFalsa.Basica(10));

        var r = await CargarAsync(FuenteFalsa.Basica(7, TipoCarga.Sincronizacion));

        Assert.Equal(EstadoCarga.Fallida, r.Estado);
        Assert.Contains("menos del 80", r.Mensaje);
        await using var db = bd.CrearContexto();
        Assert.Equal(10, await db.Lotes.CountAsync());
        Assert.Equal(550m, await db.Stocks.SumAsync(s => s.Cantidad));
    }

    [Fact]
    public async Task HU21_DuplicadosSeRechazanConSuMotivo()
    {
        var fuente = FuenteFalsa.Basica(5);
        fuente.Producto(6, codigo: "COD001");
        fuente.Lote(201, 2, "L002 ");
        fuente.Stock(101, 1, 1);

        var r = await CargarAsync(fuente);

        Assert.Equal(EstadoCarga.Completada, r.Estado);
        await using var db = bd.CrearContexto();
        var rechazos = await db.Rechazos.Where(x => x.IdCarga == r.IdCarga && x.Severidad == Severidad.Rechazo).ToListAsync();
        Assert.Contains(rechazos, x => x.Entidad == "producto" && x.ClaveOrigen == "6" && x.Motivo == "Fila duplicada: mismo código de producto.");
        Assert.Contains(rechazos, x => x.Entidad == "lote" && x.ClaveOrigen == "201" && x.Motivo == "Lote duplicado: mismo producto y número de lote.");
        Assert.Contains(rechazos, x => x.Entidad == "stock" && x.Motivo == "Fila duplicada: mismo lote y almacén.");
        Assert.Equal(5, await db.Productos.CountAsync());
        Assert.Equal(1, await db.Lotes.CountAsync(l => l.NumeroLote == "L002"));
    }

    [Fact]
    public async Task HU21_RegistrosConOrigenSbiNoSeTocan()
    {
        await CargarAsync(FuenteFalsa.Basica(5));
        int idProductoSbi, idLoteSbi;
        await using (var db = bd.CrearContexto())
        {
            var categoria = await db.Categorias.FirstAsync();
            var unidad = await db.UnidadesMedida.FirstAsync();
            var almacen = await db.Almacenes.FirstAsync(a => a.IdOrigen == "1");
            var producto = new Producto { Codigo = "COD099", Nombre = "CREADO EN EL SBI", IdCategoria = categoria.Id, IdUnidadMedida = unidad.Id };
            db.Productos.Add(producto);
            await db.SaveChangesAsync();
            var lote = new Lote { IdProducto = producto.Id, NumeroLote = "SBI-1", CostoUnitario = 1 };
            db.Lotes.Add(lote);
            await db.SaveChangesAsync();
            db.Stocks.Add(new Stock { IdLote = lote.Id, IdAlmacen = almacen.Id, Cantidad = 40, FechaActualizacion = DateTime.Now });
            await db.SaveChangesAsync();
            (idProductoSbi, idLoteSbi) = (producto.Id, lote.Id);
        }

        var segunda = FuenteFalsa.Basica(5, TipoCarga.Sincronizacion);
        segunda.Producto(99, nombre: "INTENTO DESDE LATGROUP", codigo: "COD099");

        var r = await CargarAsync(segunda);

        Assert.Equal(EstadoCarga.Completada, r.Estado);
        await using var verificacion = bd.CrearContexto();
        Assert.Equal("CREADO EN EL SBI", (await verificacion.Productos.SingleAsync(p => p.Id == idProductoSbi)).Nombre);
        Assert.Equal(OrigenDato.Sbi, (await verificacion.Productos.SingleAsync(p => p.Id == idProductoSbi)).Origen);
        Assert.Equal(40m, (await verificacion.Stocks.SingleAsync(s => s.IdLote == idLoteSbi)).Cantidad);
        Assert.Contains(await verificacion.Rechazos.Where(x => x.IdCarga == r.IdCarga).Select(x => x.Motivo).ToListAsync(),
            m => m.Contains("registrado con otro origen"));
    }

    [Fact]
    public async Task HU21_LoteQueDesapareceDeLaFuenteQuedaEnCeroConSuMovimiento()
    {
        await CargarAsync(FuenteFalsa.Basica(5));
        var segunda = FuenteFalsa.Basica(5, TipoCarga.Sincronizacion);
        segunda.QuitarFilas("stock", f => f[0] == "105-1");

        var r = await CargarAsync(segunda);

        Assert.Equal(EstadoCarga.Completada, r.Estado);
        await using var db = bd.CrearContexto();
        var stock = await db.Stocks.SingleAsync(s => s.Lote!.IdOrigen == "105");
        Assert.Equal(0m, stock.Cantidad);
        var movimiento = await db.Movimientos.SingleAsync(m => m.IdCarga == r.IdCarga && m.Tipo == TipoMovimiento.Sincronizacion);
        Assert.Equal(50m, movimiento.StockAnterior);
        Assert.Equal(0m, movimiento.StockNuevo);
        Assert.Equal(50m, movimiento.Cantidad);
        Assert.Contains("ya no aparece en latgroup", movimiento.Motivo);
    }

    [Fact]
    public async Task HU21_CambioDeStockSeRegistraComoMovimientoDeSincronizacion()
    {
        await CargarAsync(FuenteFalsa.Basica(3));
        var segunda = FuenteFalsa.Basica(3, TipoCarga.Sincronizacion);
        segunda.QuitarFilas("stock", f => f[0] == "102-1");
        segunda.Stock(102, 1, 35);

        var r = await CargarAsync(segunda);

        await using var db = bd.CrearContexto();
        var movimiento = await db.Movimientos.SingleAsync(m => m.IdCarga == r.IdCarga && m.Tipo == TipoMovimiento.Sincronizacion);
        Assert.Equal((20m, 35m, 15m), (movimiento.StockAnterior!.Value, movimiento.StockNuevo!.Value, movimiento.Cantidad));
        Assert.Equal(35m, await db.Stocks.Where(s => s.Lote!.IdOrigen == "102").Select(s => s.Cantidad).SingleAsync());
    }

    [Fact]
    public async Task HU21_MovimientosHistoricosSeSincronizanSinDuplicarse()
    {
        var primera = FuenteFalsa.Basica(3);
        primera.Movimiento("2026-05-02", 101, 1, "INGRESO", 50, "NIN");
        await CargarAsync(primera);
        var segunda = FuenteFalsa.Basica(3, TipoCarga.Sincronizacion);
        segunda.Movimiento("2026-05-02", 101, 1, "INGRESO", 55, "NIN");

        await CargarAsync(segunda);

        await using var db = bd.CrearContexto();
        Assert.Equal(4, await db.Movimientos.CountAsync(m => m.Origen == OrigenDato.Latgroup && m.IdOrigen != null));
        Assert.Equal(55m, await db.Movimientos.Where(m => m.IdOrigen == "20260502-101-1-NIN").Select(m => m.Cantidad).SingleAsync());
    }

    [Fact]
    public async Task HU21_VencimientoDeRellenoSeRegistraSinVencimientoConAdvertencia()
    {
        var fuente = FuenteFalsa.Basica(2);
        fuente.QuitarFilas("lote", f => f[0] == "102");
        fuente.Lote(102, 2, "L002", vence: "2050-01-01", costo: "0");

        var r = await CargarAsync(fuente);

        Assert.Equal(EstadoCarga.Completada, r.Estado);
        await using var db = bd.CrearContexto();
        Assert.Null(await db.Lotes.Where(l => l.IdOrigen == "102").Select(l => l.FechaVencimiento).SingleAsync());
        var advertencias = await db.Rechazos.Where(x => x.IdCarga == r.IdCarga && x.Severidad == Severidad.Advertencia).Select(x => x.Motivo).ToListAsync();
        Assert.Contains(advertencias, m => m.StartsWith("Vencimiento de relleno", StringComparison.Ordinal));
        Assert.Contains("Lote sin costo unitario: se registra 0.", advertencias);
        Assert.Equal(0, r.FilasRechazadas);
    }

    [Fact]
    public async Task HU21_RucInvalidoDeLatgroupSeMigraSinRucConAdvertencia()
    {
        var fuente = FuenteFalsa.Basica(2);
        fuente.QuitarFilas("proveedor", _ => true);
        fuente.Agregar("proveedor", FuenteFalsa.ColProveedor, ["500", "20131312954", "PROVEEDOR UNO SAC", "1"]);

        var r = await CargarAsync(fuente);

        Assert.Equal(EstadoCarga.Completada, r.Estado);
        await using var db = bd.CrearContexto();
        var proveedor = await db.Proveedores.SingleAsync();
        Assert.Null(proveedor.Ruc);
        Assert.Equal("PROVEEDOR UNO SAC", proveedor.RazonSocial);
        Assert.Contains(r.Motivos, m => m.Severidad == Severidad.Advertencia && m.Motivo.Contains("RUC"));
    }

    [Fact]
    public async Task DD31_ElStockEnCuarentenaNoCuentaComoDisponible()
    {
        var fuente = FuenteFalsa.Basica(1);
        fuente.Stock(101, 2, 500);

        await CargarAsync(fuente);

        await using var db = bd.CrearContexto();
        var cuarentena = await db.Almacenes.SingleAsync(a => a.IdOrigen == "2");
        Assert.Equal(TipoAlmacen.Cuarentena, cuarentena.Tipo);
        Assert.False(cuarentena.CuentaDisponible);
        var fila = (await ConsultaSql.FilasAsync(db, "SELECT stock_total, stock_disponible FROM inv.vw_stock_producto")).Single();
        Assert.Equal(510m, (decimal)fila["stock_total"]!);
        Assert.Equal(10m, (decimal)fila["stock_disponible"]!);
    }

    [Fact]
    public async Task ElSegundoProcesamientoDeUnaCargaSeRechaza()
    {
        var r = await CargarAsync(FuenteFalsa.Basica(1));
        await using var db = bd.CrearContexto();

        var error = await Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(() =>
            db.Database.ExecuteSqlRawAsync("EXEC etl.usp_aplicar_carga @id_carga = {0}", r.IdCarga));
        Assert.Contains("ya fue procesada", error.Message);
    }
}
