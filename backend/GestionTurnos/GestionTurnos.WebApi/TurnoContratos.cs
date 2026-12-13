using GestionTurnos.Dominio;

namespace GestionTurnos.WebApi;

// Campos anulables: así es el dominio quien explica, en español, qué dato falta
public record TurnoRequest(Guid? ColaboradorId, DateOnly? Fecha, TimeOnly? HoraInicio, TimeOnly? HoraFin);

public record TurnoResponse(Guid Id, Guid ColaboradorId, DateOnly Fecha, TimeOnly HoraInicio, TimeOnly HoraFin)
{
    public static TurnoResponse Desde(Turno turno) =>
        new(turno.Id, turno.ColaboradorId, turno.Fecha, turno.HoraInicio, turno.HoraFin);
}
