namespace GestionTurnos.Aplicacion.Interfaces.Files;

/// <summary>Fila de la exportación, con las mismas columnas que admite la importación.</summary>
public record FilaDeExportacion(string Email, DateOnly Fecha, TimeOnly HoraInicio, TimeOnly HoraFin);

/// <summary>Frontera con el archivo de turnos que se descarga.</summary>
public interface ITurnoWriter
{
    byte[] Escribir(IReadOnlyList<FilaDeExportacion> filas);
}
