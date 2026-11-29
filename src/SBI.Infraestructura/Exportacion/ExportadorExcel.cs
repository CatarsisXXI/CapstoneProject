using ClosedXML.Excel;

namespace SBI.Infraestructura.Exportacion;

/// <summary>Columna de una tabla exportada; el formato numérico solo se aplica a las columnas numéricas.</summary>
public sealed record ColumnaExportacion(string Titulo, string? FormatoNumero = null);

/// <summary>Indicador que se copia de la franja superior del reporte al archivo.</summary>
public sealed record IndicadorExportacion(string Titulo, string Valor, string? Detalle);

/// <summary>Contenido de un reporte para exportarlo a Excel (HU12).</summary>
public sealed record ReporteExportacion(
    string Titulo,
    IReadOnlyList<string> Encabezado,
    IReadOnlyList<IndicadorExportacion> Indicadores,
    IReadOnlyList<ColumnaExportacion> Columnas,
    IReadOnlyList<IReadOnlyList<object?>> Filas);

/// <summary>
/// Exporta un reporte a .xlsx con ClosedXML (licencia MIT, DD10): título, datos de generación y filtros, los mismos
/// indicadores que muestra la pantalla y la tabla completa, no solo la página visible (DD51). Quien llama decide las
/// columnas, de modo que un perfil sin permiso de costos nunca recibe valores en soles.
/// </summary>
public static class ExportadorExcel
{
    public const string TipoContenido = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private static readonly XLColor Verde = XLColor.FromHtml("#0B6E5F");

    public static byte[] Generar(ReporteExportacion r)
    {
        using var libro = new XLWorkbook();
        var hoja = libro.Worksheets.Add("Reporte");
        var fila = 1;
        hoja.Cell(fila, 1).Value = r.Titulo;
        hoja.Cell(fila, 1).Style.Font.SetBold().Font.SetFontSize(14).Font.SetFontColor(Verde);
        fila++;
        foreach (var linea in r.Encabezado)
        {
            hoja.Cell(fila++, 1).Value = linea;
        }

        if (r.Indicadores.Count > 0)
        {
            fila++;
            hoja.Cell(fila++, 1).Value = "Indicadores";
            hoja.Cell(fila - 1, 1).Style.Font.SetBold();
            foreach (var i in r.Indicadores)
            {
                hoja.Cell(fila, 1).Value = i.Titulo;
                hoja.Cell(fila, 2).Value = i.Valor;
                hoja.Cell(fila, 3).Value = i.Detalle ?? string.Empty;
                fila++;
            }
        }

        fila++;
        var cabecera = fila;
        for (var c = 0; c < r.Columnas.Count; c++)
        {
            var celda = hoja.Cell(cabecera, c + 1);
            celda.Value = r.Columnas[c].Titulo;
            celda.Style.Font.SetBold().Font.SetFontColor(XLColor.White).Fill.SetBackgroundColor(Verde);
        }

        foreach (var datos in r.Filas)
        {
            fila++;
            for (var c = 0; c < r.Columnas.Count; c++)
            {
                var celda = hoja.Cell(fila, c + 1);
                switch (c < datos.Count ? datos[c] : null)
                {
                    case null:
                        break;
                    case decimal d:
                        celda.Value = d;
                        celda.Style.NumberFormat.Format = r.Columnas[c].FormatoNumero ?? (d == decimal.Truncate(d) ? "#,##0" : "#,##0.00");
                        break;
                    case int n:
                        celda.Value = n;
                        celda.Style.NumberFormat.Format = "#,##0";
                        break;
                    case DateOnly fecha:
                        celda.Value = fecha.ToDateTime(TimeOnly.MinValue);
                        celda.Style.DateFormat.Format = "dd/MM/yyyy";
                        break;
                    case DateTime fechaHora:
                        celda.Value = fechaHora;
                        celda.Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
                        break;
                    case var otro:
                        celda.Value = otro.ToString();
                        break;
                }
            }
        }

        if (r.Columnas.Count > 0)
        {
            hoja.Range(cabecera, 1, Math.Max(cabecera, fila), r.Columnas.Count).SetAutoFilter();
            hoja.SheetView.FreezeRows(cabecera);
            hoja.Columns(1, r.Columnas.Count).AdjustToContents(cabecera, fila);
            foreach (var columna in hoja.Columns(1, r.Columnas.Count))
            {
                columna.Width = Math.Min(columna.Width, 60);
            }
        }

        using var flujo = new MemoryStream();
        libro.SaveAs(flujo);
        return flujo.ToArray();
    }
}
