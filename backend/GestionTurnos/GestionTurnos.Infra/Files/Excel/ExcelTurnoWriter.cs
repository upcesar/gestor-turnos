using ClosedXML.Excel;
using GestionTurnos.Dominio.Interfaces.Files;

namespace GestionTurnos.Infra.Files.Excel;

/// <summary>Escribe los turnos en un .xlsx que la importación puede leer (ADR 000014).</summary>
public class ExcelTurnoWriter : ITurnoWriter
{
    // Excel no representa bien como fecha nada anterior a esta
    private static readonly DateOnly PrimeraFechaDeExcel = new(1900, 3, 1);

    public byte[] Escribir(IReadOnlyList<FilaDeExportacion> filas)
    {
        using var libro = new XLWorkbook();
        var hoja = libro.AddWorksheet("Turnos");
        for (var columna = 0; columna < TurnoColumns.All.Length; columna++)
            hoja.Cell(1, columna + 1).Value = TurnoColumns.All[columna];

        for (var i = 0; i < filas.Count; i++)
        {
            var (email, fecha, inicio, fin) = filas[i];
            var fila = hoja.Row(i + 2);
            // Un texto asignado nunca se interpreta como fórmula, aunque empiece por '='
            fila.Cell(1).Value = email;
            EscribirFecha(fila.Cell(2), fecha);
            EscribirHora(fila.Cell(3), inicio);
            EscribirHora(fila.Cell(4), fin);
        }

        using var archivo = new MemoryStream();
        libro.SaveAs(archivo);
        return archivo.ToArray();
    }

    private static void EscribirFecha(IXLCell celda, DateOnly fecha)
    {
        if (fecha < PrimeraFechaDeExcel)
        {
            celda.Value = fecha.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            return;
        }

        celda.Value = fecha.ToDateTime(TimeOnly.MinValue);
        celda.Style.DateFormat.Format = "yyyy-mm-dd";
    }

    private static void EscribirHora(IXLCell celda, TimeOnly hora)
    {
        celda.Value = hora.ToTimeSpan();
        celda.Style.NumberFormat.Format = "hh:mm";
    }
}
