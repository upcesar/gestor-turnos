using GestionTurnos.Aplicacion;
using GestionTurnos.Dominio.Entities;

namespace GestionTurnos.WebApi;

// Campos anulables: así es el dominio quien explica, en español, qué dato falta
public record TurnoRequest(Guid? ColaboradorId, DateOnly? Fecha, TimeOnly? HoraInicio, TimeOnly? HoraFin);

public record TurnoResponse(Guid Id, Guid ColaboradorId, DateOnly Fecha, TimeOnly HoraInicio, TimeOnly HoraFin)
{
    public static TurnoResponse Desde(Turno turno) =>
        new(turno.Id, turno.ColaboradorId, turno.Fecha, turno.HoraInicio, turno.HoraFin);
}

/// <summary>Turno del listado. <c>CoincideConFestivo</c> es nulo si no se puede saber.</summary>
public record TurnoListadoResponse(
    Guid Id, Guid ColaboradorId, DateOnly Fecha, TimeOnly HoraInicio, TimeOnly HoraFin, bool? CoincideConFestivo)
{
    public static TurnoListadoResponse Desde(TurnoListado listado) =>
        new(listado.Turno.Id, listado.Turno.ColaboradorId, listado.Turno.Fecha,
            listado.Turno.HoraInicio, listado.Turno.HoraFin, listado.CoincideConFestivo);
}
