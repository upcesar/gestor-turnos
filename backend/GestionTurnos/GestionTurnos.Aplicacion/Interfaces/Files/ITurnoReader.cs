using GestionTurnos.Dominio;

namespace GestionTurnos.Aplicacion.Interfaces.Files;

/// <summary>Fila leída del archivo. Un dato vacío es nulo; uno ilegible llega como <c>Error</c>.</summary>
public record FilaDeImportacion(
    int Numero, string? Email, DateOnly? Fecha, TimeOnly? HoraInicio, TimeOnly? HoraFin, Error? Error = null);

/// <summary>Frontera con el archivo de turnos.</summary>
public interface ITurnoReader
{
    /// <returns>Las filas con datos, o un error si el archivo entero no se puede usar.</returns>
    Result<List<FilaDeImportacion>> Leer(Stream archivo);
}
