using System.Globalization;
using ClosedXML.Excel;
using GestionTurnos.Aplicacion;
using GestionTurnos.Aplicacion.Interfaces.Files;
using GestionTurnos.Dominio;

namespace GestionTurnos.Infra;

/// <summary>Lee los turnos de la primera hoja de un .xlsx (ADR 000014).</summary>
public class ExcelTurnoReader(ILogger<ExcelTurnoReader> logger) : ITurnoReader
{
    private static readonly string[] Columnas = ["Email", "Fecha", "HoraInicio", "HoraFin"];
    private static readonly string[] FormatosDeFecha = ["yyyy-MM-dd", "dd/MM/yyyy"];

    public Result<List<FilaDeImportacion>> Leer(Stream archivo)
    {
        try
        {
            using var libro = new XLWorkbook(archivo);
            return LeerHoja(libro.Worksheet(1));
        }
        // La librería lanza excepciones muy distintas ante un archivo dañado o de otro formato
        catch (Exception e)
        {
            logger.LogWarning(e, "No se pudo leer el archivo de importación.");
            return Invalido("El archivo no es un Excel (.xlsx) válido.");
        }
    }

    private static Result<List<FilaDeImportacion>> LeerHoja(IXLWorksheet hoja)
    {
        var encabezados = hoja.Row(1).CellsUsed()
            .GroupBy(c => Valor(c).ToString().Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().Address.ColumnNumber, StringComparer.OrdinalIgnoreCase);

        var ausentes = Columnas.Where(columna => !encabezados.ContainsKey(columna)).ToList();
        if (ausentes.Count > 0)
            return Invalido($"Faltan columnas en el archivo: {string.Join(", ", ausentes)}.");

        var posiciones = Columnas.Select(columna => encabezados[columna]).ToArray();
        return hoja.RowsUsed()
            .Where(fila => fila.RowNumber() > 1)
            .Select(fila => (fila.RowNumber(), Celdas: posiciones.Select(p => Valor(fila.Cell(p))).ToArray()))
            .Where(fila => !fila.Celdas.All(EstaVacia))
            .Select(fila => LeerFila(fila.Item1, fila.Celdas))
            .ToList();
    }

    private static FilaDeImportacion LeerFila(int numero, XLCellValue[] celdas)
    {
        var email = EstaVacia(celdas[0]) ? null : celdas[0].ToString().Trim();
        Error? error = null;

        var fecha = LeerDato(celdas[1], LeerFecha,
            "La fecha no tiene un formato válido: usa aaaa-MM-dd o dd/MM/aaaa.", ref error);
        var inicio = LeerDato(celdas[2], LeerHora,
            "La hora de inicio no tiene un formato válido: usa HH:mm.", ref error);
        var fin = LeerDato(celdas[3], LeerHora,
            "La hora de fin no tiene un formato válido: usa HH:mm.", ref error);

        return new FilaDeImportacion(numero, email, fecha, inicio, fin, error);
    }

    // Un dato vacío no es un error de lectura: el dominio explica que falta
    private static T? LeerDato<T>(XLCellValue celda, Func<XLCellValue, T?> leer, string motivo, ref Error? error)
        where T : struct
    {
        if (EstaVacia(celda)) return null;

        var dato = leer(celda);
        if (dato is null) error ??= Invalido(motivo);
        return dato;
    }

    private static DateOnly? LeerFecha(XLCellValue celda)
    {
        if (celda.IsDateTime) return DateOnly.FromDateTime(celda.GetDateTime());

        return celda.IsText && DateOnly.TryParseExact(celda.GetText().Trim(), FormatosDeFecha,
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha)
            ? fecha
            : null;
    }

    private static TimeOnly? LeerHora(XLCellValue celda)
    {
        if (celda.IsTimeSpan) return DesdeExcel(celda.GetTimeSpan());
        if (celda.IsDateTime) return DesdeExcel(celda.GetDateTime().TimeOfDay);

        return celda.IsText && TimeOnly.TryParseExact(celda.GetText().Trim(), "HH:mm",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var hora)
            ? hora
            : null;
    }

    // Excel guarda las horas como fracción de día: sin redondear, las 14:00 pueden leerse 13:59:59.999
    private static TimeOnly? DesdeExcel(TimeSpan hora)
    {
        var redondeada = TimeSpan.FromSeconds(Math.Round(hora.TotalSeconds));
        return redondeada >= TimeSpan.Zero && redondeada < TimeSpan.FromDays(1)
            ? TimeOnly.FromTimeSpan(redondeada)
            : null;
    }

    // De una fórmula se toma el resultado que guardó Excel, sin recalcularla
    private static XLCellValue Valor(IXLCell celda) => celda.HasFormula ? celda.CachedValue : celda.Value;

    private static bool EstaVacia(XLCellValue celda) => celda.IsBlank || string.IsNullOrWhiteSpace(celda.ToString());

    private static Error Invalido(string mensaje) => new(ErrorType.Validation, mensaje);
}
