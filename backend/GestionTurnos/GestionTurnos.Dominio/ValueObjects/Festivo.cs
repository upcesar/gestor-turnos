namespace GestionTurnos.Dominio.ValueObjects;

/// <summary>Día no laborable en el país de un colaborador.</summary>
public sealed record Festivo(DateOnly Fecha);
