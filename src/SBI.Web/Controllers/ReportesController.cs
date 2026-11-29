using Microsoft.AspNetCore.Mvc;
using SBI.Dominio.Comun;
using SBI.Dominio.Enumeraciones;
using SBI.Dominio.Parametros;
using SBI.Dominio.Reglas;
using SBI.Dominio.Seguridad;
using SBI.Infraestructura.Administracion;
using SBI.Infraestructura.Cargas;
using SBI.Infraestructura.Consultas;
using SBI.Infraestructura.Conteos;
using SBI.Infraestructura.Exportacion;
using SBI.Web.Modelos;
using SBI.Web.Seguridad;
using SBI.Web.Servicios;
using SBI.Web.ViewComponents;

namespace SBI.Web.Controllers;

/// <summary>
/// Centro de reportes (HU20 CA1), reportes R01 a R12 y su exportación a Excel con <c>formato=xlsx</c> (HU12): el archivo
/// lleva los mismos filtros, columnas e indicadores que la pantalla, con todas las filas y no solo la página visible.
/// </summary>
public sealed class ReportesController(
    StockConsultaServicio stock,
    ReportesOperativosServicio operativos,
    AnalisisInventarioServicio analisis,
    QuiebresServicio quiebresServicio,
    ConteoServicio conteos,
    AuditoriaConsultaServicio auditoria,
    CargaConsultaServicio cargas,
    CargaServicio cargaServicio,
    ReporteServicio reportes,
    ParametroServicio parametros,
    OpcionesFiltroServicio opciones,
    UsuarioServicio usuarios,
    PermisosUsuario permisos) : Controller
{
    /// <summary>Reportes activos permitidos al perfil, agrupados por tipo.</summary>
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var permitidos = await reportes.PermitidosAsync(await permisos.TodosAsync(), ct);
        var grupos = permitidos.GroupBy(r => CodigoBd.Codigo(r.Tipo)).ToList();
        return View(new CentroReportesModelo(grupos));
    }

    // ------------------------------------------------------------------ R01 Stock consolidado

    [RequierePermiso("Reportes.R01.Ver")]
    [RegistrarConsulta("R01")]
    public async Task<IActionResult> Stock([FromQuery] FiltroStockModelo filtro, string? formato, CancellationToken ct)
    {
        var verCostos = await permisos.TieneAsync(Permisos.StockVerCostos);
        var tamano = await parametros.EnteroAsync(ParametrosSistema.TamanoPagina, 25, ct);
        if (!verCostos && filtro.Orden == "valor")
        {
            filtro.Orden = null;
        }

        if (filtro.Orden is not null && !StockConsultaServicio.Ordenes.Contains(filtro.Orden))
        {
            filtro.Orden = null;
        }

        var dominio = filtro.ADominio();
        var cortes = await stock.CortesDisponiblesAsync(ct);
        var corte = filtro.Corte is { } idCorte ? cortes.FirstOrDefault(c => c.IdCorte == idCorte) : null;
        if (corte is null)
        {
            filtro.Corte = null;
        }

        PaginaResultado<StockProductoFila> pagina;
        ResumenStock resumen;
        if (corte is null)
        {
            pagina = await stock.PaginaAsync(dominio, filtro.Orden, filtro.Desc, filtro.Pagina, tamano, ct);
            resumen = await stock.ResumenAsync(dominio, ct);
        }
        else
        {
            // Fecha de corte (HU11): el último corte de esa fecha en el esquema estrella.
            var filas = await stock.StockEnCorteAsync(corte.IdCorte, dominio, ct);
            var ordenadas = StockConsultaServicio.Ordenar(filas.AsQueryable(), filtro.Orden, filtro.Desc).ToList();
            var numero = Math.Clamp(filtro.Pagina, 1, Math.Max(1, (int)Math.Ceiling(ordenadas.Count / (double)tamano)));
            pagina = new PaginaResultado<StockProductoFila>(ordenadas.Skip((numero - 1) * tamano).Take(tamano).ToList(), ordenadas.Count, numero, tamano);
            resumen = new ResumenStock(filas.Count, filas.Sum(f => f.StockTotal), filas.Sum(f => f.StockDisponible), filas.Sum(f => f.ValorTotal),
                filas.Count(f => f.Estado == "Sin stock"), filas.Count(f => f.Estado == "Bajo mínimo"), filas.Count(f => f.Estado == "Normal"),
                filas.Count(f => f.Estado == "Sobreinventario"));
        }

        filtro.Pagina = pagina.Pagina;
        ViewData[IndicadoresViewComponent.ClaveViewData] = IndicadorServicio.StockDesdeResumen(resumen, verCostos,
            valores => Url.Action(nameof(Stock), filtro.Ruta(new { estado = valores.GetType().GetProperty("estado")?.GetValue(valores), pagina = 1 }))!);
        HttpContext.Items[RegistrarConsultaAttribute.ClaveFilas] = pagina.Total;
        if (ExportacionReportes.EsExcel(formato))
        {
            var todas = corte is null
                ? await stock.TodosAsync(dominio, filtro.Orden, filtro.Desc, ct)
                : StockConsultaServicio.Ordenar((await stock.StockEnCorteAsync(corte.IdCorte, dominio, ct)).AsQueryable(), filtro.Orden, filtro.Desc).ToList();
            var (columnas, datos) = ExportacionReportes.Stock(todas, verCostos);
            return await ExcelAsync("R01", "Stock consolidado", ExportacionReportes.Filtros(await opciones.ObtenerAsync(ct), filtro.Categoria,
                filtro.Proveedor, filtro.Laboratorio, filtro.Almacen, filtro.Estado is { } e ? $"Estado: {e}" : null, Texto(filtro.Q),
                corte is null ? null : $"Fecha de corte: {Formatos.FechaHora(corte.FechaHora)}"), columnas, datos, ct);
        }

        ViewData[ClaveExportar] = Url.Action(nameof(Stock), filtro.Ruta(new { formato = ExportacionReportes.Formato, pagina = (int?)null }));
        return View(new StockModelo(filtro, await opciones.ObtenerAsync(ct), pagina, resumen.Valor, cortes, corte, verCostos));
    }

    [RequierePermiso("Reportes.R01.Ver")]
    [Route("Reportes/Stock/Producto/{id:int}")]
    public async Task<IActionResult> Producto(int id, CancellationToken ct)
    {
        var producto = await stock.ProductoAsync(id, ct);
        if (producto is null)
        {
            return NotFound();
        }

        var verCostos = await permisos.TieneAsync(Permisos.StockVerCostos);
        var lotes = await stock.LotesDeProductoAsync(id, ct);
        ViewData[IndicadoresViewComponent.ClaveViewData] = IndicadoresProducto(producto, lotes, verCostos);
        return View(new ProductoStockModelo(producto, lotes, verCostos));
    }

    private static IReadOnlyList<Indicador> IndicadoresProducto(StockProductoFila p, IReadOnlyList<StockLoteFila> lotes, bool verCostos)
    {
        var tono = p.Estado switch
        {
            "Sin stock" => TonoIndicador.Critico,
            "Bajo mínimo" => TonoIndicador.Alerta,
            "Sobreinventario" => TonoIndicador.Sobre,
            _ => TonoIndicador.Normal
        };
        var lista = new List<Indicador>
        {
            new("P-1", "Estado del stock", p.Estado, tono, $"Mínimo {Formatos.Cantidad(p.StockMinimo)} · máximo {(p.StockMaximo is { } m ? Formatos.Cantidad(m) : "sin definir")}", Icono: "bi-activity"),
            new("P-2", "Stock disponible", Formatos.Cantidad(p.StockDisponible), Detalle: $"de {Formatos.Cantidad(p.StockTotal)} en stock", Icono: "bi-stack"),
            new("P-3", "Lotes con stock", Formatos.Entero(p.Lotes), Detalle: $"Vence primero: {Formatos.Fecha(p.VencePrimero)}", Icono: "bi-upc-scan")
        };
        if (verCostos)
        {
            lista.Add(new("P-4", "Valor", Formatos.Soles(p.ValorTotal), Icono: "bi-cash-coin"));
        }

        var vencidos = lotes.Count(l => l.EstadoVencimiento == "Vencido" && l.Cantidad > 0);
        if (vencidos > 0)
        {
            lista.Add(new("P-5", "Lotes vencidos con stock", Formatos.Entero(vencidos), TonoIndicador.Critico, "No cuentan como disponibles", Icono: "bi-calendar-x"));
        }

        return lista;
    }

    // ------------------------------------------------------------------ R02 Bajo mínimo y sin stock

    [RequierePermiso("Reportes.R02.Ver")]
    [RegistrarConsulta("R02")]
    public async Task<IActionResult> BajoMinimo([FromQuery] FiltroStockModelo filtro, string? formato, CancellationToken ct)
    {
        if (filtro.Estado is not ("Sin stock" or "Bajo mínimo"))
        {
            filtro.Estado = null;
        }

        filtro.Corte = null;
        var verCostos = await permisos.TieneAsync(Permisos.StockVerCostos);
        var tamano = await parametros.EnteroAsync(ParametrosSistema.TamanoPagina, 25, ct);
        var filas = await operativos.BajoMinimoAsync(filtro.ADominio(), ct);
        var r = ReportesOperativosServicio.Resumir(filas);
        var paginas = Math.Max(1, (int)Math.Ceiling(filas.Count / (double)tamano));
        filtro.Pagina = Math.Clamp(filtro.Pagina, 1, paginas);

        string Enlace(string? estado) => Url.Action(nameof(BajoMinimo), filtro.Ruta(new { estado, pagina = 1 }))!;
        var indicadores = new List<Indicador>
        {
            new("R02-1", "Productos sin stock", Formatos.Entero(r.SinStock), r.SinStock > 0 ? TonoIndicador.Critico : TonoIndicador.Neutro,
                "Stock disponible igual a cero", Enlace("Sin stock"), "bi-x-octagon"),
            new("R02-2", "Productos bajo mínimo", Formatos.Entero(r.BajoMinimo), r.BajoMinimo > 0 ? TonoIndicador.Alerta : TonoIndicador.Neutro,
                "Con stock, pero por debajo del mínimo", Enlace("Bajo mínimo"), "bi-exclamation-triangle"),
            new("R02-3", "Unidades faltantes", Formatos.Cantidad(r.UnidadesFaltantes), Detalle: "Para llegar al stock mínimo", Icono: "bi-cart-plus")
        };
        if (verCostos)
        {
            indicadores.Add(new("R02-4", "Valor estimado de reposición", Formatos.Soles(r.ValorReposicion),
                Detalle: "Faltante × costo del último lote", Icono: "bi-cash-coin"));
        }

        ViewData[IndicadoresViewComponent.ClaveViewData] = indicadores;
        HttpContext.Items[RegistrarConsultaAttribute.ClaveFilas] = filas.Count;
        if (ExportacionReportes.EsExcel(formato))
        {
            var (columnas, datos) = ExportacionReportes.BajoMinimo(filas, verCostos);
            return await ExcelAsync("R02", "Bajo mínimo y sin stock", ExportacionReportes.Filtros(await opciones.ObtenerAsync(ct), filtro.Categoria,
                filtro.Proveedor, filtro.Laboratorio, filtro.Almacen, filtro.Estado is { } e ? $"Estado: {e}" : null, Texto(filtro.Q)), columnas, datos, ct);
        }

        ViewData[ClaveExportar] = Url.Action(nameof(BajoMinimo), filtro.Ruta(new { formato = ExportacionReportes.Formato, pagina = (int?)null }));
        return View(new BajoMinimoModelo(filtro, await opciones.ObtenerAsync(ct), filas.Skip((filtro.Pagina - 1) * tamano).Take(tamano).ToList(),
            filas.Count, filtro.Pagina, paginas, verCostos));
    }

    // ------------------------------------------------------------------ R03 Vencimientos

    [RequierePermiso("Reportes.R03.Ver")]
    [RegistrarConsulta("R03")]
    public async Task<IActionResult> Vencimientos([FromQuery] FiltroVencimientosModelo filtro, string? formato, CancellationToken ct)
    {
        var porDefecto = await parametros.EnteroAsync(ParametrosSistema.DiasAlertaVencimiento, 90, ct);
        if (filtro.Horizonte is not (>= 1 and <= 730))
        {
            filtro.Horizonte = null;
        }

        var estado = filtro.Estado switch
        {
            nameof(EstadoVencimiento.Vencido) => EstadoVencimiento.Vencido,
            nameof(EstadoVencimiento.PorVencer) => EstadoVencimiento.PorVencer,
            _ => (EstadoVencimiento?)null
        };
        filtro.Estado = estado?.ToString();
        var horizonte = filtro.Horizonte ?? porDefecto;
        var verCostos = await permisos.TieneAsync(Permisos.StockVerCostos);
        var reporte = await operativos.VencimientosAsync(new FiltroStock(filtro.Categoria, IdAlmacen: filtro.Almacen, Texto: filtro.Q), horizonte, estado, ct);

        var vencidos = reporte.Filas.Where(f => f.Estado == EstadoVencimiento.Vencido).ToList();
        var porVencer = reporte.Filas.Where(f => f.Estado == EstadoVencimiento.PorVencer).ToList();
        string Enlace(string? e) => Url.Action(nameof(Vencimientos), filtro.Ruta(new { estado = e }))!;
        var tonoVencidos = vencidos.Count > 0 ? TonoIndicador.Critico : TonoIndicador.Neutro;
        var indicadores = new List<Indicador>
        {
            new("R03-1", "Lotes vencidos", Formatos.Entero(vencidos.Count), tonoVencidos, "Con stock en algún almacén",
                Enlace(nameof(EstadoVencimiento.Vencido)), "bi-calendar-x"),
            new("R03-2", "Unidades vencidas", Formatos.Cantidad(vencidos.Sum(f => f.Cantidad)), tonoVencidos, "No cuentan como disponibles", Icono: "bi-box2")
        };
        if (verCostos)
        {
            indicadores.Add(new("R03-3", "Valor vencido", Formatos.Soles(vencidos.Sum(f => f.Valor)), tonoVencidos, Icono: "bi-cash-coin"));
        }

        var en30 = porVencer.Count(f => f.DiasRestantes <= 30);
        indicadores.Add(new("R03-4", "Por vencer en 30 días", Formatos.Entero(en30), en30 > 0 ? TonoIndicador.Alerta : TonoIndicador.Neutro, "Lotes",
            Enlace(nameof(EstadoVencimiento.PorVencer)), "bi-hourglass-split"));
        indicadores.Add(new("R03-5", "Por vencer en 60 días", Formatos.Entero(porVencer.Count(f => f.DiasRestantes <= 60)), Detalle: "Lotes",
            Enlace: Enlace(nameof(EstadoVencimiento.PorVencer)), Icono: "bi-hourglass"));
        indicadores.Add(new("R03-6", $"Por vencer en {horizonte} días", Formatos.Entero(porVencer.Count), porVencer.Count > 0 ? TonoIndicador.Alerta : TonoIndicador.Neutro,
            "Horizonte del filtro", Enlace(nameof(EstadoVencimiento.PorVencer)), "bi-calendar-event"));
        ViewData[IndicadoresViewComponent.ClaveViewData] = indicadores;
        HttpContext.Items[RegistrarConsultaAttribute.ClaveFilas] = reporte.Filas.Count;
        if (ExportacionReportes.EsExcel(formato))
        {
            var (columnas, datos) = ExportacionReportes.Vencimientos(reporte.Filas, verCostos);
            return await ExcelAsync("R03", "Vencimientos", ExportacionReportes.Filtros(await opciones.ObtenerAsync(ct), filtro.Categoria,
                almacen: filtro.Almacen, otros: [$"Horizonte: {horizonte} días", estado is { } e ? $"Estado: {CodigoBd.Codigo(e)}" : null, Texto(filtro.Q)]),
                columnas, datos, ct);
        }

        ViewData[ClaveExportar] = Url.Action(nameof(Vencimientos), filtro.Ruta(new { formato = ExportacionReportes.Formato }));
        return View(new VencimientosModelo(filtro, await opciones.ObtenerAsync(ct), horizonte, porDefecto, reporte, verCostos));
    }

    // ------------------------------------------------------------------ R04 Disponibilidad

    [RequierePermiso("Reportes.R04.Ver")]
    [RegistrarConsulta("R04")]
    public async Task<IActionResult> Disponibilidad(string? q, CancellationToken ct)
    {
        q = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        var reporte = await operativos.DisponibilidadAsync(q, ct);
        var con = reporte.Filas.Count(f => f.Disponible > 0);
        var sin = reporte.Filas.Count - con;
        ViewData[IndicadoresViewComponent.ClaveViewData] = new List<Indicador>
        {
            new("R04-1", "Coincidencias", q is null ? "—" : Formatos.Entero(reporte.Coincidencias),
                Detalle: q is null ? "Escribe un código o un nombre" : $"para «{q}»", Icono: "bi-search"),
            new("R04-2", "Con stock disponible", q is null ? "—" : Formatos.Entero(con), con > 0 ? TonoIndicador.Normal : TonoIndicador.Neutro, Icono: "bi-check-circle"),
            new("R04-3", "Sin stock disponible", q is null ? "—" : Formatos.Entero(sin), sin > 0 ? TonoIndicador.Critico : TonoIndicador.Neutro, Icono: "bi-x-circle")
        };
        HttpContext.Items[RegistrarConsultaAttribute.ClaveFilas] = reporte.Coincidencias;
        return View(new DisponibilidadModelo(q, reporte));
    }

    // ------------------------------------------------------------------ R05 Conteo físico y exactitud

    [RequierePermiso("Reportes.R05.Ver")]
    [RegistrarConsulta("R05")]
    public async Task<IActionResult> Conteos(int? conteo, int? almacen, CancellationToken ct)
    {
        var cerrados = await conteos.ListarAsync(almacen, EstadoConteo.Cerrado, ct);
        var elegido = conteo is { } id && cerrados.Any(c => c.Id == id) ? id : cerrados.FirstOrDefault()?.Id;
        var resultado = elegido is { } e ? await conteos.ResultadoAsync(e, ct) : null;
        var meta = await parametros.DecimalAsync(ParametrosSistema.MetaExactitud, 95, ct);
        var exactitudes = new Dictionary<int, decimal?>();
        foreach (var c in cerrados.Take(20))
        {
            exactitudes[c.Id] = c.Id == elegido ? resultado?.Exactitud : (await conteos.ResultadoAsync(c.Id, ct))?.Exactitud;
        }

        var exactitud = resultado?.Exactitud;
        ViewData[IndicadoresViewComponent.ClaveViewData] = new List<Indicador>
        {
            new("R05-1", "Exactitud del inventario", exactitud is { } x ? Formatos.Porcentaje(x) : "Sin datos",
                exactitud is null ? TonoIndicador.Neutro : exactitud >= meta ? TonoIndicador.Normal : TonoIndicador.Alerta,
                exactitud is null ? (resultado is null ? "Aún no hay conteos cerrados" : "Sin datos suficientes") : $"Meta: {Formatos.Porcentaje(meta)}",
                Icono: "bi-bullseye"),
            new("R05-2", "Lotes contados", resultado is null ? "0" : Formatos.Entero(resultado.Lineas.Count),
                Detalle: resultado is null ? null : $"{resultado.Conteo.Almacen} · {Formatos.Fecha(resultado.Conteo.FechaConteo)}", Icono: "bi-clipboard-check"),
            new("R05-3", "Lotes con diferencia", resultado is null ? "0" : Formatos.Entero(resultado.ConDiferencia),
                resultado?.ConDiferencia > 0 ? TonoIndicador.Alerta : TonoIndicador.Neutro, Icono: "bi-exclamation-diamond"),
            new("R05-4", "Diferencia absoluta total", resultado is null ? "0" : Formatos.Cantidad(resultado.DiferenciaAbsoluta), Detalle: "Unidades",
                Icono: "bi-plus-slash-minus")
        };
        HttpContext.Items[RegistrarConsultaAttribute.ClaveFilas] = resultado?.Lineas.Count ?? 0;
        return View(new ConteosReporteModelo(almacen, (await opciones.ObtenerAsync(ct)).Almacenes, cerrados, resultado, exactitudes, meta));
    }

    // ------------------------------------------------------------------ R07 Auditoría de cambios

    [RequierePermiso("Reportes.R07.Ver")]
    [RegistrarConsulta("R07")]
    public async Task<IActionResult> Auditoria([FromQuery] FiltroAuditoriaModelo filtro, CancellationToken ct)
    {
        var dominio = filtro.ADominio();
        var tamano = await parametros.EnteroAsync(ParametrosSistema.TamanoPagina, 25, ct);
        var pagina = await auditoria.PaginaAsync(dominio, filtro.Pagina, tamano, ct);
        filtro.Pagina = pagina.Pagina;
        var r = await auditoria.ResumenAsync(dominio, ct);
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        ViewData[IndicadoresViewComponent.ClaveViewData] = new List<Indicador>
        {
            new("R07-1", "Cambios de hoy", Formatos.Entero(r.Hoy), Enlace: Url.Action(nameof(Auditoria), filtro.Ruta(new { desde = hoy.ToString("yyyy-MM-dd"), hasta = hoy.ToString("yyyy-MM-dd"), pagina = 1 })),
                Icono: "bi-calendar-day"),
            new("R07-2", "Cambios de los últimos 7 días", Formatos.Entero(r.UltimosSieteDias),
                Enlace: Url.Action(nameof(Auditoria), filtro.Ruta(new { desde = hoy.AddDays(-6).ToString("yyyy-MM-dd"), hasta = hoy.ToString("yyyy-MM-dd"), pagina = 1 })),
                Icono: "bi-calendar-week"),
            new("R07-3", "Eliminaciones", Formatos.Entero(r.Eliminaciones), r.Eliminaciones > 0 ? TonoIndicador.Alerta : TonoIndicador.Neutro,
                Enlace: Url.Action(nameof(Auditoria), filtro.Ruta(new { accion = AccionAuditoria.Eliminar, pagina = 1 })), Icono: "bi-trash"),
            new("R07-4", "Desactivaciones y anulaciones", Formatos.Entero(r.DesactivacionesYAnulaciones), Icono: "bi-slash-circle")
        };
        HttpContext.Items[RegistrarConsultaAttribute.ClaveFilas] = pagina.Total;
        return View(new AuditoriaReporteModelo(filtro, pagina, await auditoria.UsuariosAsync(ct), await auditoria.EntidadesAsync(ct),
            await permisos.TieneAsync(Permisos.StockVerCostos)));
    }

    // ------------------------------------------------------------------ R06 Historial de cargas

    [RequierePermiso("Reportes.R06.Ver")]
    [RegistrarConsulta("R06")]
    public async Task<IActionResult> Cargas([FromQuery] FiltroCargasModelo filtro, CancellationToken ct)
    {
        var dominio = new FiltroCargas(filtro.Desde, filtro.Hasta,
            Enum.TryParse<TipoCarga>(filtro.Tipo, out var tipo) ? tipo : null,
            Enum.TryParse<EstadoCarga>(filtro.Estado, out var estado) ? estado : null);
        var tamano = await parametros.EnteroAsync(ParametrosSistema.TamanoPagina, 25, ct);
        var pagina = await cargas.HistorialAsync(dominio, filtro.Pagina, tamano, ct);
        filtro.Pagina = pagina.Pagina;
        var limite = await parametros.DecimalAsync(ParametrosSistema.MaxPorcentajeRechazo, 20, ct);
        ViewData[IndicadoresViewComponent.ClaveViewData] = IndicadorServicio.Cargas(await cargas.ResumenAsync(dominio, ct), limite);
        HttpContext.Items[RegistrarConsultaAttribute.ClaveFilas] = pagina.Total;
        return View(new CargasReporteModelo(filtro, pagina));
    }

    [RequierePermiso("Reportes.R06.Ver")]
    [Route("Reportes/Cargas/{id:int}")]
    public async Task<IActionResult> Carga(int id, CancellationToken ct)
    {
        var detalle = await DetalleCargaAsync(cargas, cargaServicio, id, ct);
        if (detalle is null)
        {
            return NotFound();
        }

        ViewData[IndicadoresViewComponent.ClaveViewData] = IndicadoresCarga(detalle.Resumen);
        return View(detalle);
    }

    internal static async Task<DetalleCargaModelo?> DetalleCargaAsync(CargaConsultaServicio cargas, CargaServicio servicio, int id, CancellationToken ct)
    {
        if (await cargas.CargaAsync(id, ct) is not { } fila)
        {
            return null;
        }

        var resumen = await servicio.ResumirAsync(id, [], null, ct);
        return new DetalleCargaModelo(fila.Carga, fila.Usuario, resumen, await cargas.RechazosAsync(id, ct: ct), await cargas.DiferenciasAsync(id, ct));
    }

    internal static IReadOnlyList<Indicador> IndicadoresCarga(ResumenCarga r) =>
    [
        new("C-1", "Estado", CodigoBd.Texto(r.Estado), r.Estado switch
        {
            EstadoCarga.Completada => TonoIndicador.Normal,
            EstadoCarga.Fallida => TonoIndicador.Critico,
            _ => TonoIndicador.Alerta
        }, CodigoBd.Texto(r.Tipo), Icono: "bi-flag"),
        new("C-2", "Filas leídas", Formatos.Entero(r.FilasLeidas), Icono: "bi-list-ol"),
        new("C-3", "Filas rechazadas", Formatos.Entero(r.FilasRechazadas), r.FilasRechazadas > 0 ? TonoIndicador.Alerta : TonoIndicador.Neutro,
            Formatos.Porcentaje(r.PorcentajeRechazo), Icono: "bi-x-circle"),
        new("C-4", "Advertencias", Formatos.Entero(r.Advertencias), Detalle: $"{Formatos.Entero(r.Diferencias)} diferencias con el SBI", Icono: "bi-info-circle")
    ];

    // ------------------------------------------------------------------ R08 Usuarios y perfiles

    [RequierePermiso("Reportes.R08.Ver")]
    [RegistrarConsulta("R08")]
    public async Task<IActionResult> Usuarios(string? perfil, EstadoUsuario? estado, CancellationToken ct)
    {
        var filtro = new FiltroUsuarios(perfil, estado);
        var lista = await usuarios.ListarAsync(filtro, ct);
        var r = await usuarios.ResumenAsync(filtro, ct);
        ViewData[IndicadoresViewComponent.ClaveViewData] = new List<Indicador>
        {
            new("R08-1", "Usuarios activos", Formatos.Entero(r.Activos), TonoIndicador.Normal, Icono: "bi-person-check"),
            new("R08-2", "Solicitudes pendientes", Formatos.Entero(r.Pendientes), r.Pendientes > 0 ? TonoIndicador.Alerta : TonoIndicador.Neutro,
                Enlace: Url.Action(nameof(Usuarios), new { estado = EstadoUsuario.Pendiente }), Icono: "bi-person-plus"),
            new("R08-3", "Cuentas bloqueadas", Formatos.Entero(r.Bloqueados), r.Bloqueados > 0 ? TonoIndicador.Critico : TonoIndicador.Neutro,
                "Por intentos fallidos (15 minutos)", Icono: "bi-lock"),
            new("R08-4", "Cuentas inactivas", Formatos.Entero(r.Inactivos), Detalle: $"{Formatos.Entero(r.Rechazados)} solicitudes rechazadas", Icono: "bi-person-dash")
        };
        HttpContext.Items[RegistrarConsultaAttribute.ClaveFilas] = lista.Count;
        return View(new UsuariosReporteModelo(lista, await usuarios.PerfilesAsync(ct), perfil, estado));
    }

    // ------------------------------------------------------------------ R09, R10 y R11 · análisis del inventario (Sprint 3)

    private static readonly IReadOnlyList<OpcionSituacion> ClasesRotacion =
        Enum.GetValues<ClaseRotacion>().Select(c => new OpcionSituacion(CodigoBd.Codigo(c), CodigoBd.Texto(c))).ToList();

    private static readonly IReadOnlyList<OpcionSituacion> MotivosSobreinventario =
        Enum.GetValues<MotivoSobreinventario>().Select(m => new OpcionSituacion(CodigoBd.Codigo(m), CodigoBd.Texto(m))).ToList();

    /// <summary>Periodo validado, umbrales de los parámetros y análisis de cada producto con los filtros aplicados.</summary>
    private async Task<(PeriodoResuelto Periodo, UmbralesAnalisis Umbrales, IReadOnlyList<FilaAnalisis> Filas)> AnalizarAsync(
        FiltroAnalisisModelo filtro, CancellationToken ct)
    {
        var dias = await parametros.EnteroAsync(ParametrosSistema.DiasPeriodoRotacion, ReglasRotacion.DiasPeriodoPorDefecto, ct);
        var periodo = await analisis.ResolverPeriodoAsync(filtro.Desde, filtro.Hasta, dias, ct);
        if (periodo.Aviso is not null)
        {
            // Los enlaces de los indicadores y de la paginación conservan el periodo corregido.
            filtro.Desde = periodo.Periodo.Desde;
            filtro.Hasta = periodo.Periodo.Hasta;
        }

        var umbrales = new UmbralesAnalisis(
            await parametros.EnteroAsync(ParametrosSistema.DiasRotacionAlta, ReglasRotacion.DiasAltaPorDefecto, ct),
            await parametros.EnteroAsync(ParametrosSistema.DiasRotacionBaja, ReglasRotacion.DiasBajaPorDefecto, ct),
            await parametros.EnteroAsync(ParametrosSistema.DiasCoberturaExceso, ReglasSobreinventario.DiasCoberturaPorDefecto, ct),
            await parametros.EnteroAsync(ParametrosSistema.DiasCoberturaReposicion, ReglasReposicion.DiasCoberturaPorDefecto, ct));
        return (periodo, umbrales, await analisis.AnalizarAsync(filtro.ADominio(), periodo.Periodo, umbrales, ct));
    }

    /// <summary>Página pedida de un listado ya ordenado, con el número de página ajustado al total.</summary>
    private async Task<AnalisisModelo<T>> PaginarAsync<T>(FiltroAnalisisModelo filtro, PeriodoResuelto periodo, UmbralesAnalisis umbrales,
        IReadOnlyList<T> filas, string accion, string etiqueta, IReadOnlyList<OpcionSituacion> situaciones, bool verCostos, CancellationToken ct)
    {
        var tamano = await parametros.EnteroAsync(ParametrosSistema.TamanoPagina, 25, ct);
        var paginas = Math.Max(1, (int)Math.Ceiling(filas.Count / (double)tamano));
        filtro.Pagina = Math.Clamp(filtro.Pagina, 1, paginas);
        HttpContext.Items[RegistrarConsultaAttribute.ClaveFilas] = filas.Count;
        var vista = new FiltrosAnalisisVista(accion, filtro, await opciones.ObtenerAsync(ct), periodo, etiqueta, situaciones);
        return new AnalisisModelo<T>(vista, filas.Skip((filtro.Pagina - 1) * tamano).Take(tamano).ToList(), filas.Count, filtro.Pagina, paginas,
            umbrales, verCostos);
    }

    [RequierePermiso("Reportes.R09.Ver")]
    [RegistrarConsulta("R09")]
    public async Task<IActionResult> Rotacion([FromQuery] FiltroAnalisisModelo filtro, string? formato, CancellationToken ct)
    {
        var clase = Enum.GetValues<ClaseRotacion>().Where(c => CodigoBd.Codigo(c) == filtro.Situacion).Select(c => (ClaseRotacion?)c).FirstOrDefault();
        filtro.Situacion = clase is { } elegida ? CodigoBd.Codigo(elegida) : null;
        var (periodo, u, todas) = await AnalizarAsync(filtro, ct);
        var filas = AnalisisInventarioServicio.OrdenarRotacion(todas.Where(f => clase is null || f.Clase == clase));

        // Los conteos por clase usan todos los productos filtrados, para que cada tarjeta sirva de acceso a su clase.
        int Contar(ClaseRotacion c) => todas.Count(f => f.Clase == c);
        string Enlace(ClaseRotacion? c) => Url.Action(nameof(Rotacion), filtro.Ruta(new { situacion = c is { } x ? CodigoBd.Codigo(x) : null, pagina = 1 }))!;
        var alta = Contar(ClaseRotacion.Alta);
        var baja = Contar(ClaseRotacion.Baja);
        var sinMovimiento = todas.Where(f => f.Clase == ClaseRotacion.SinMovimiento).ToList();
        var conStock = sinMovimiento.Count(f => f.Disponible > 0);
        ViewData[IndicadoresViewComponent.ClaveViewData] = new List<Indicador>
        {
            new("R09-1", "Alta rotación", Formatos.Entero(alta), alta > 0 ? TonoIndicador.Normal : TonoIndicador.Neutro,
                $"Stock para {u.DiasAlta} días o menos", Enlace(ClaseRotacion.Alta), "bi-lightning-charge"),
            new("R09-2", "Rotación media", Formatos.Entero(Contar(ClaseRotacion.Media)), Detalle: $"Stock para {u.DiasAlta + 1} a {u.DiasBaja} días",
                Enlace: Enlace(ClaseRotacion.Media), Icono: "bi-arrow-left-right"),
            new("R09-3", "Baja rotación", Formatos.Entero(baja), baja > 0 ? TonoIndicador.Alerta : TonoIndicador.Neutro,
                $"Stock para más de {u.DiasBaja} días", Enlace(ClaseRotacion.Baja), "bi-hourglass-bottom"),
            new("R09-4", "Sin movimiento", Formatos.Entero(sinMovimiento.Count), conStock > 0 ? TonoIndicador.Sobre : TonoIndicador.Neutro,
                $"Sin ventas en el periodo · {Formatos.Entero(conStock)} con stock", Enlace(ClaseRotacion.SinMovimiento), "bi-pause-circle"),
            new("R09-5", "Unidades consumidas", Formatos.Cantidad(todas.Sum(f => f.Consumo)),
                Detalle: $"Ventas menos devoluciones en {Formatos.Entero(periodo.Periodo.Dias)} días", Icono: "bi-cart-check")
        };
        if (ExportacionReportes.EsExcel(formato))
        {
            var (columnas, datos) = ExportacionReportes.Rotacion(filas);
            return await ExcelAsync("R09", "Rotación de inventario",
                await DescribirAsync(filtro, periodo, clase is { } c ? $"Clase: {CodigoBd.Texto(c)}" : null, ct), columnas, datos, ct);
        }

        ViewData[ClaveExportar] = Url.Action(nameof(Rotacion), filtro.Ruta(new { formato = ExportacionReportes.Formato, pagina = (int?)null }));
        return View(await PaginarAsync(filtro, periodo, u, filas, nameof(Rotacion), "Rotación", ClasesRotacion, false, ct));
    }

    [RequierePermiso("Reportes.R10.Ver")]
    [RegistrarConsulta("R10")]
    public async Task<IActionResult> Sobreinventario([FromQuery] FiltroAnalisisModelo filtro, string? formato, CancellationToken ct)
    {
        var motivo = Enum.GetValues<MotivoSobreinventario>().Where(m => CodigoBd.Codigo(m) == filtro.Situacion)
            .Select(m => (MotivoSobreinventario?)m).FirstOrDefault();
        filtro.Situacion = motivo is { } elegido ? CodigoBd.Codigo(elegido) : null;
        var verCostos = await permisos.TieneAsync(Permisos.StockVerCostos);
        var (periodo, u, todas) = await AnalizarAsync(filtro, ct);
        var excesos = AnalisisInventarioServicio.Sobreinventario(todas, u);
        var filas = excesos.Where(f => motivo is null || f.Motivo == motivo).ToList();

        int Contar(MotivoSobreinventario m) => excesos.Count(f => f.Motivo == m);
        string Enlace(MotivoSobreinventario? m) =>
            Url.Action(nameof(Sobreinventario), filtro.Ruta(new { situacion = m is { } x ? CodigoBd.Codigo(x) : null, pagina = 1 }))!;
        TonoIndicador Tono(int n) => n > 0 ? TonoIndicador.Sobre : TonoIndicador.Neutro;
        var indicadores = new List<Indicador>
        {
            new("R10-1", "Productos en sobreinventario", Formatos.Entero(excesos.Count), Tono(excesos.Count), "Por cualquiera de los tres motivos",
                Enlace(null), "bi-arrow-up-circle"),
            new("R10-2", "Sobre el máximo", Formatos.Entero(Contar(MotivoSobreinventario.SobreMaximo)), Tono(Contar(MotivoSobreinventario.SobreMaximo)),
                "Stock mayor que el máximo definido", Enlace(MotivoSobreinventario.SobreMaximo), "bi-graph-up-arrow"),
            new("R10-3", "Sin ventas en el periodo", Formatos.Entero(Contar(MotivoSobreinventario.SinVentas)), Tono(Contar(MotivoSobreinventario.SinVentas)),
                "Con stock disponible y sin consumo", Enlace(MotivoSobreinventario.SinVentas), "bi-pause-circle"),
            new("R10-4", $"Cobertura mayor a {u.DiasCoberturaExceso} días", Formatos.Entero(Contar(MotivoSobreinventario.CoberturaExcesiva)),
                Tono(Contar(MotivoSobreinventario.CoberturaExcesiva)), "Según el consumo promedio del periodo", Enlace(MotivoSobreinventario.CoberturaExcesiva),
                "bi-hourglass-bottom"),
            new("R10-5", "Unidades en exceso", Formatos.Cantidad(excesos.Sum(f => f.Exceso)), Detalle: "Por encima de lo necesario", Icono: "bi-boxes")
        };
        if (verCostos)
        {
            indicadores.Add(new("R10-6", "Valor inmovilizado", Formatos.Soles(excesos.Sum(f => f.ValorExceso)), Tono(excesos.Count),
                "Exceso × costo promedio del stock", Icono: "bi-cash-coin"));
        }

        ViewData[IndicadoresViewComponent.ClaveViewData] = indicadores;
        if (ExportacionReportes.EsExcel(formato))
        {
            var (columnas, datos) = ExportacionReportes.Sobreinventario(filas, verCostos);
            return await ExcelAsync("R10", "Sobreinventario",
                await DescribirAsync(filtro, periodo, motivo is { } m ? $"Motivo: {CodigoBd.Texto(m)}" : null, ct), columnas, datos, ct);
        }

        ViewData[ClaveExportar] = Url.Action(nameof(Sobreinventario), filtro.Ruta(new { formato = ExportacionReportes.Formato, pagina = (int?)null }));
        return View(await PaginarAsync(filtro, periodo, u, filas, nameof(Sobreinventario), "Motivo", MotivosSobreinventario, verCostos, ct));
    }

    [RequierePermiso("Reportes.R11.Ver")]
    [RegistrarConsulta("R11")]
    public async Task<IActionResult> Reposicion([FromQuery] FiltroAnalisisModelo filtro, string? formato, CancellationToken ct)
    {
        filtro.Situacion = null;
        var verCostos = await permisos.TieneAsync(Permisos.StockVerCostos);
        var (periodo, u, todas) = await AnalizarAsync(filtro, ct);
        var filas = AnalisisInventarioServicio.Reposicion(todas, u);
        var sinStock = filas.Count(f => f.Producto.Disponible <= 0);
        var indicadores = new List<Indicador>
        {
            new("R11-1", "Productos a reponer", Formatos.Entero(filas.Count), filas.Count > 0 ? TonoIndicador.Alerta : TonoIndicador.Neutro,
                $"Mínimo más {u.DiasCoberturaReposicion} días de consumo", Icono: "bi-cart-plus"),
            new("R11-2", "Sin stock disponible", Formatos.Entero(sinStock), sinStock > 0 ? TonoIndicador.Critico : TonoIndicador.Neutro,
                "Los primeros de la lista", Icono: "bi-x-octagon"),
            new("R11-3", "Unidades sugeridas", Formatos.Cantidad(filas.Sum(f => f.Sugerida)), Detalle: "Total a pedir", Icono: "bi-boxes")
        };
        if (verCostos)
        {
            indicadores.Add(new("R11-4", "Costo estimado de la compra", Formatos.Soles(filas.Sum(f => f.CostoEstimado ?? 0)),
                Detalle: "Cantidad × costo del último lote", Icono: "bi-cash-coin"));
        }

        ViewData[IndicadoresViewComponent.ClaveViewData] = indicadores;
        if (ExportacionReportes.EsExcel(formato))
        {
            var (columnas, datos) = ExportacionReportes.Reposicion(filas, verCostos);
            return await ExcelAsync("R11", "Sugerencia de reposición", await DescribirAsync(filtro, periodo, null, ct), columnas, datos, ct);
        }

        ViewData[ClaveExportar] = Url.Action(nameof(Reposicion), filtro.Ruta(new { formato = ExportacionReportes.Formato, pagina = (int?)null }));
        return View(await PaginarAsync(filtro, periodo, u, filas, nameof(Reposicion), string.Empty, [], verCostos, ct));
    }

    // ------------------------------------------------------------------ R12 Tablero de indicadores de gestión (Sprint 4)

    /// <summary>
    /// Tablero de gestión (HU10): quiebres de stock del periodo (HU08), exactitud del último conteo cerrado (HU09),
    /// sobreinventario, rotación, alertas, vencimientos y tiempo de los reportes, con los mismos filtros de periodo,
    /// categoría, proveedor, almacén y texto. Cada tarjeta lleva a su reporte de detalle si el perfil lo tiene.
    /// </summary>
    [RequierePermiso("Reportes.R12.Ver")]
    [RegistrarConsulta("R12")]
    public async Task<IActionResult> Indicadores([FromQuery] FiltroAnalisisModelo filtro, string? formato, CancellationToken ct)
    {
        filtro.Situacion = null;
        var (periodo, u, todas) = await AnalizarAsync(filtro, ct);
        var dominio = filtro.ADominio();
        var q = await quiebresServicio.AnalizarAsync(dominio, periodo.Periodo, ct);
        var excesos = AnalisisInventarioServicio.Sobreinventario(todas, u);
        var alertas = ReportesOperativosServicio.Resumir(await operativos.BajoMinimoAsync(dominio, ct));
        var horizonte = await parametros.EnteroAsync(ParametrosSistema.DiasAlertaVencimiento, 90, ct);
        var vencimientos = (await operativos.VencimientosAsync(dominio, horizonte, null, ct)).Filas;
        var vencidos = vencimientos.Count(f => f.Estado == EstadoVencimiento.Vencido);
        var porVencer = vencimientos.Count - vencidos;

        // Exactitud (HU09): último conteo cerrado del almacén elegido, o de cualquiera, y la serie de los últimos ocho.
        var cerrados = await conteos.ListarAsync(filtro.Almacen, EstadoConteo.Cerrado, ct);
        var ultimo = cerrados.Count > 0 ? await conteos.ResultadoAsync(cerrados[0].Id, ct) : null;
        var historial = new List<ExactitudConteo>();
        foreach (var c in cerrados.Take(8).Reverse())
        {
            historial.Add(new ExactitudConteo(c, c.Id == ultimo?.Conteo.Id ? ultimo.Exactitud : (await conteos.ResultadoAsync(c.Id, ct))?.Exactitud));
        }

        var meta = await parametros.DecimalAsync(ParametrosSistema.MetaExactitud, 95, ct);
        var tiempos = await reportes.TiemposAsync(ct);
        var consultas = tiempos.Sum(t => t.Consultas);
        decimal? promedioMs = consultas == 0 ? null : Math.Round((decimal)tiempos.Sum(t => (long)t.PromedioMs * t.Consultas) / consultas, 0);
        var clases = Enum.GetValues<ClaseRotacion>().ToDictionary(c => c, c => todas.Count(f => f.Clase == c));
        var indice = ReglasRotacion.Indice(todas.Sum(f => f.Consumo), todas.Sum(f => Math.Max(0, f.Disponible)));
        var exactitud = ultimo?.Exactitud;

        var permitidos = await permisos.TodosAsync();
        string? Si(string codigo, string? url) => permitidos.Contains(Permisos.VerReporte(codigo)) ? url : null;
        var ruta = filtro.Ruta(new { pagina = (int?)null });
        var rutaStock = new { categoria = filtro.Categoria, proveedor = filtro.Proveedor, almacen = filtro.Almacen, q = filtro.Q };
        ViewData[IndicadoresViewComponent.ClaveViewData] = new List<Indicador>
        {
            new("R12-1", "Quiebres de stock", Formatos.Entero(q.Quiebres), q.Quiebres > 0 ? TonoIndicador.Critico : TonoIndicador.Normal,
                q.Quiebres > 0 ? $"{Formatos.Entero(q.ProductosAfectados)} producto(s) se quedaron sin stock" : "Ningún producto se quedó sin stock",
                "#quiebres", "bi-graph-down-arrow"),
            new("R12-2", "Disponibilidad de productos", q.Disponibilidad is { } d ? Formatos.Porcentaje(d) : "Sin datos",
                Detalle: q.ProductosEvaluados > 0 ? $"Días con stock de {Formatos.Entero(q.ProductosEvaluados)} producto(s) con stock en el periodo"
                    : "Ningún producto tuvo stock en el periodo",
                Enlace: "#quiebres", Icono: "bi-check2-circle"),
            new("R12-3", "Exactitud del inventario", exactitud is { } x ? Formatos.Porcentaje(x) : "Sin datos",
                exactitud is null ? TonoIndicador.Neutro : exactitud >= meta ? TonoIndicador.Normal : TonoIndicador.Alerta,
                exactitud is null ? "No hay datos suficientes para calcularla" : $"Último conteo cerrado · meta {Formatos.Porcentaje(meta)}",
                Si("R05", Url.Action(nameof(Conteos), new { almacen = filtro.Almacen })), "bi-bullseye"),
            new("R12-4", "Productos en sobreinventario", Formatos.Entero(excesos.Count), excesos.Count > 0 ? TonoIndicador.Sobre : TonoIndicador.Neutro,
                $"{Formatos.Cantidad(excesos.Sum(f => f.Exceso))} unidades en exceso", Si("R10", Url.Action(nameof(Sobreinventario), ruta)), "bi-arrow-up-circle"),
            new("R12-5", "Rotación del inventario", indice is { } i ? $"{Formatos.Cantidad(Math.Round(i, 2))} veces" : "Sin datos",
                Detalle: $"{Formatos.Entero(clases[ClaseRotacion.Alta])} de alta rotación · {Formatos.Entero(clases[ClaseRotacion.SinMovimiento])} sin movimiento",
                Enlace: Si("R09", Url.Action(nameof(Rotacion), ruta)), Icono: "bi-arrow-repeat"),
            new("R12-6", "Alertas de stock", Formatos.Entero(alertas.SinStock + alertas.BajoMinimo),
                alertas.SinStock > 0 ? TonoIndicador.Critico : alertas.BajoMinimo > 0 ? TonoIndicador.Alerta : TonoIndicador.Normal,
                $"{Formatos.Entero(alertas.SinStock)} sin stock · {Formatos.Entero(alertas.BajoMinimo)} bajo mínimo",
                Si("R02", Url.Action(nameof(BajoMinimo), rutaStock)), "bi-exclamation-triangle"),
            new("R12-7", "Lotes vencidos o por vencer", Formatos.Entero(vencimientos.Count),
                vencidos > 0 ? TonoIndicador.Critico : porVencer > 0 ? TonoIndicador.Alerta : TonoIndicador.Normal,
                $"{Formatos.Entero(vencidos)} vencido(s) · {Formatos.Entero(porVencer)} en {horizonte} días",
                Si("R03", Url.Action(nameof(Vencimientos), new { categoria = filtro.Categoria, almacen = filtro.Almacen, q = filtro.Q })), "bi-calendar-x"),
            new("R12-8", "Tiempo promedio de los reportes", promedioMs is { } ms ? Segundos(ms) : "Sin datos",
                promedioMs is null ? TonoIndicador.Neutro : promedioMs < 10_000 ? TonoIndicador.Normal : TonoIndicador.Alerta,
                consultas > 0 ? $"{Formatos.Entero(consultas)} consultas registradas · meta: menos de 10 s" : "Aún no hay consultas registradas",
                Icono: "bi-stopwatch")
        };
        HttpContext.Items[RegistrarConsultaAttribute.ClaveFilas] = q.Productos.Count;
        if (ExportacionReportes.EsExcel(formato))
        {
            var (columnas, datos) = ExportacionReportes.Quiebres(q.Productos);
            return await ExcelAsync("R12", "Tablero de indicadores de gestión", await DescribirAsync(filtro, periodo, null, ct), columnas, datos, ct);
        }

        ViewData[ClaveExportar] = Url.Action(nameof(Indicadores), filtro.Ruta(new { formato = ExportacionReportes.Formato, pagina = (int?)null }));
        var vista = new FiltrosAnalisisVista(nameof(Indicadores), filtro, await opciones.ObtenerAsync(ct), periodo, string.Empty, []);
        return View(new TableroModelo(vista, q, ultimo, historial, meta, clases, tiempos, alertas, excesos.Count));
    }

    // ------------------------------------------------------------------ exportación a Excel (HU12)

    /// <summary>Clave de ViewData con el enlace «Exportar a Excel» de la pantalla (la barra la muestra _LayoutReporte).</summary>
    public const string ClaveExportar = "sbi:exportar";

    /// <summary>Genera el .xlsx con el encabezado del reporte y los indicadores que ya calculó la acción.</summary>
    private async Task<IActionResult> ExcelAsync(string codigo, string titulo, string filtros, IReadOnlyList<ColumnaExportacion> columnas,
        IReadOnlyList<IReadOnlyList<object?>> filas, CancellationToken ct)
    {
        var ahora = DateTime.Now;
        var actualizado = await cargas.UltimaActualizacionAsync(ct);
        var encabezado = new List<string>
        {
            "Pharma Elite S.A.C. · SBI-PE · Control de inventarios",
            $"Generado el {Formatos.FechaHora(ahora)} por {User.NombreCompleto()} ({User.Perfil()})",
            actualizado is null ? "Aún no hay datos cargados" : $"Datos actualizados al {Formatos.FechaHora(actualizado)}",
            $"Filtros: {filtros}",
            $"Filas: {Formatos.Entero(filas.Count)}"
        };
        HttpContext.Items[RegistrarConsultaAttribute.ClaveFilas] = filas.Count;
        var contenido = ExportadorExcel.Generar(new ReporteExportacion($"{codigo} · {titulo}", encabezado,
            ExportacionReportes.Indicadores(ViewData[IndicadoresViewComponent.ClaveViewData] as IEnumerable<Indicador>), columnas, filas));
        return File(contenido, ExportadorExcel.TipoContenido, ExportacionReportes.NombreArchivo(codigo, titulo, ahora));
    }

    private async Task<string> DescribirAsync(FiltroAnalisisModelo f, PeriodoResuelto p, string? situacion, CancellationToken ct) =>
        ExportacionReportes.Filtros(await opciones.ObtenerAsync(ct), f.Categoria, f.Proveedor, almacen: f.Almacen,
            otros: [$"Periodo: {Formatos.Fecha(p.Periodo.Desde)} al {Formatos.Fecha(p.Periodo.Hasta)} ({Formatos.Entero(p.Periodo.Dias)} días)", situacion, Texto(f.Q)]);

    private static string? Texto(string? q) => string.IsNullOrWhiteSpace(q) ? null : $"Texto: «{q.Trim()}»";

    private static string Segundos(decimal milisegundos) =>
        milisegundos < 1000 ? $"{Formatos.Entero((int)milisegundos)} ms" : $"{Formatos.Cantidad(Math.Round(milisegundos / 1000, 2))} s";
}
