using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using SBI.Dominio.Enumeraciones;

namespace SBI.Infraestructura.Cargas;

/// <summary>
/// Archivo .xlsx (ClosedXML) o .csv (lector propio, separador «,» o «;») con la plantilla del
/// Sprint 1. Mismas reglas de extracción: cabeceras normalizadas, columnas obligatorias, filas
/// vacías ignoradas y número de fila del archivo.
/// </summary>
public sealed class FuenteArchivo(byte[] contenido, string nombreArchivo) : IFuenteInventario
{
    public static readonly string[] Columnas =
    [
        "codigo_producto", "nombre_producto", "categoria", "presentacion", "unidad_medida", "laboratorio",
        "codigo_proveedor", "proveedor", "ruc_proveedor", "almacen", "lote", "fecha_vencimiento",
        "stock_actual", "stock_minimo", "stock_maximo", "costo_unitario"
    ];

    public static readonly string[] Obligatorias =
    [
        "codigo_producto", "nombre_producto", "categoria", "almacen", "lote",
        "stock_actual", "stock_minimo", "stock_maximo", "costo_unitario"
    ];

    public string Descripcion { get; } = Path.GetFileName(nombreArchivo);

    public TipoCarga Tipo => TipoCarga.Archivo;

    public Task<DatosFuente> LeerAsync(CancellationToken ct = default)
    {
        var extension = Path.GetExtension(nombreArchivo).ToLowerInvariant();
        var filas = extension switch
        {
            ".xlsx" => LeerExcel(contenido),
            ".csv" => LeerCsv(contenido),
            _ => throw new ErrorEstructuraException("Formato no admitido. Usa un archivo .xlsx o .csv.")
        };

        if (filas.Count == 0)
        {
            throw new ErrorEstructuraException("El archivo está vacío.");
        }

        var cabecera = filas[0].Valores.Select(NormalizarCabecera).ToList();
        var faltantes = Obligatorias.Where(c => !cabecera.Contains(c)).ToList();
        if (faltantes.Count > 0)
        {
            throw new ErrorEstructuraException("Faltan columnas obligatorias: " + string.Join(", ", faltantes) + ".");
        }

        var indice = Columnas.ToDictionary(c => c, c => cabecera.IndexOf(c));
        var tabla = new TablaFuente(Columnas);
        foreach (var (numero, valores) in filas.Skip(1))
        {
            if (valores.All(string.IsNullOrWhiteSpace))
            {
                continue;
            }

            tabla.Agregar(numero, Columnas.Select(c =>
            {
                var i = indice[c];
                return i >= 0 && i < valores.Count ? valores[i].Trim() : string.Empty;
            }).ToArray());
        }

        if (tabla.Filas.Count == 0)
        {
            throw new ErrorEstructuraException("El archivo no contiene filas de datos.");
        }

        var datos = new DatosFuente();
        datos.Entidades["inventario"] = tabla;
        return Task.FromResult(datos);
    }

    /// <summary>«Código de Producto» → «codigo_de_producto»; «Stock-Mínimo» → «stock_minimo».</summary>
    public static string NormalizarCabecera(string? texto)
    {
        var t = (texto ?? string.Empty).Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sinTildes = new string(t.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
        return string.Join("_", sinTildes.Replace('-', ' ').Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    private static List<(int Numero, List<string> Valores)> LeerExcel(byte[] contenido)
    {
        // Un .xlsx es un ZIP: debe empezar con «PK».
        if (contenido.Length < 4 || contenido[0] != 0x50 || contenido[1] != 0x4B)
        {
            throw new ErrorEstructuraException("El archivo Excel está dañado o no se puede leer.");
        }

        try
        {
            using var flujo = new MemoryStream(contenido);
            using var libro = new XLWorkbook(flujo);
            var hoja = libro.Worksheets.First();
            var rango = hoja.RangeUsed();
            if (rango is null)
            {
                return [];
            }

            var ultimaColumna = rango.LastColumn().ColumnNumber();
            var resultado = new List<(int, List<string>)>();
            foreach (var fila in hoja.Rows(rango.FirstRow().RowNumber(), rango.LastRow().RowNumber()))
            {
                var valores = new List<string>();
                for (var c = 1; c <= ultimaColumna; c++)
                {
                    valores.Add(TextoCelda(fila.Cell(c).Value));
                }

                resultado.Add((fila.RowNumber(), valores));
            }

            return resultado;
        }
        catch (ErrorEstructuraException)
        {
            throw;
        }
        catch (Exception)
        {
            throw new ErrorEstructuraException("El archivo Excel está dañado o no se puede leer.");
        }
    }

    private static string TextoCelda(XLCellValue valor)
    {
        if (valor.IsBlank || valor.IsError)
        {
            return string.Empty;
        }

        if (valor.IsDateTime)
        {
            return valor.GetDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        if (valor.IsNumber)
        {
            var numero = valor.GetNumber();
            return numero == Math.Floor(numero) && Math.Abs(numero) < 1e15
                ? ((long)numero).ToString(CultureInfo.InvariantCulture)
                : numero.ToString(CultureInfo.InvariantCulture);
        }

        if (valor.IsBoolean)
        {
            return valor.GetBoolean() ? "1" : "0";
        }

        if (valor.IsTimeSpan)
        {
            return valor.GetTimeSpan().ToString("c", CultureInfo.InvariantCulture);
        }

        return valor.GetText().Trim();
    }

    private static List<(int Numero, List<string> Valores)> LeerCsv(byte[] contenido)
    {
        var texto = Decodificar(contenido);
        var primeraLinea = texto.Split('\n', 2)[0];
        var separador = Contar(primeraLinea, ';') > Contar(primeraLinea, ',') ? ';' : ',';
        return LectorCsv.Leer(texto, separador);
    }

    /// <summary>UTF-8 (con o sin BOM); si no es UTF-8 válido, Latin-1, como en el Sprint 1.</summary>
    private static string Decodificar(byte[] contenido)
    {
        try
        {
            var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
            var texto = utf8.GetString(contenido);
            return texto.Length > 0 && texto[0] == '﻿' ? texto[1..] : texto;
        }
        catch (DecoderFallbackException)
        {
            return Encoding.Latin1.GetString(contenido);
        }
    }

    private static int Contar(string texto, char caracter)
    {
        var dentroDeComillas = false;
        var total = 0;
        foreach (var c in texto)
        {
            if (c == '"')
            {
                dentroDeComillas = !dentroDeComillas;
            }
            else if (c == caracter && !dentroDeComillas)
            {
                total++;
            }
        }

        return total;
    }
}

/// <summary>Lector CSV propio (RFC 4180): comillas dobles, comillas escapadas y saltos de línea dentro de comillas.</summary>
public static class LectorCsv
{
    public static List<(int Numero, List<string> Valores)> Leer(string texto, char separador)
    {
        var filas = new List<(int, List<string>)>();
        var campo = new StringBuilder();
        var valores = new List<string>();
        var dentroDeComillas = false;
        var linea = 1;
        var lineaInicio = 1;

        for (var i = 0; i < texto.Length; i++)
        {
            var c = texto[i];
            if (dentroDeComillas)
            {
                if (c == '"' && i + 1 < texto.Length && texto[i + 1] == '"')
                {
                    campo.Append('"');
                    i++;
                }
                else if (c == '"')
                {
                    dentroDeComillas = false;
                }
                else
                {
                    if (c == '\n')
                    {
                        linea++;
                    }

                    campo.Append(c);
                }
            }
            else if (c == '"')
            {
                dentroDeComillas = true;
            }
            else if (c == separador)
            {
                valores.Add(campo.ToString());
                campo.Clear();
            }
            else if (c == '\n' || c == '\r')
            {
                if (c == '\r' && i + 1 < texto.Length && texto[i + 1] == '\n')
                {
                    i++;
                }

                valores.Add(campo.ToString());
                campo.Clear();
                filas.Add((lineaInicio, valores));
                valores = [];
                linea++;
                lineaInicio = linea;
            }
            else
            {
                campo.Append(c);
            }
        }

        if (campo.Length > 0 || valores.Count > 0)
        {
            valores.Add(campo.ToString());
            filas.Add((lineaInicio, valores));
        }

        return filas;
    }
}
