namespace GestionTurnos.Aplicacion;

public record FilaImportada(int Fila, Guid TurnoId);

public record FilaFallida(int Fila, string Motivo);

/// <summary>Filas importadas y filas fallidas con el motivo de cada error.</summary>
public record InformeDeImportacion(IReadOnlyList<FilaImportada> Importadas, IReadOnlyList<FilaFallida> Fallidas);
