using GestionTurnos.Dominio.ValueObjects;

namespace GestionTurnos.Dominio.Entities;

/// <summary>Franja de trabajo de un colaborador, en su hora local (ADR 000010).</summary>
public class Turno
{
    // Para Crear y para la persistencia
    private Turno() { }

    public Guid Id { get; private set; }
    public Guid ColaboradorId { get; private set; }
    public DateTime Inicio { get; private set; }
    public DateTime Fin { get; private set; }

    public DateOnly Fecha => DateOnly.FromDateTime(Inicio);
    public TimeOnly HoraInicio => TimeOnly.FromDateTime(Inicio);
    public TimeOnly HoraFin => TimeOnly.FromDateTime(Fin);

    /// <summary>El último día que ocupa: terminar a las 00:00 no toca el día siguiente.</summary>
    public DateOnly UltimaFecha => DateOnly.FromDateTime(Fin.AddTicks(-1));

    public static Result<Turno> Crear(
        Guid? colaboradorId, DateOnly? fecha, TimeOnly? horaInicio, TimeOnly? horaFin)
    {
        var turno = new Turno { Id = Guid.NewGuid() };
        var datos = turno.Modificar(colaboradorId, fecha, horaInicio, horaFin);

        return datos.IsSuccess ? turno : datos.Error!;
    }

    public Result Modificar(Guid? colaboradorId, DateOnly? fecha, TimeOnly? horaInicio, TimeOnly? horaFin)
    {
        // Se valida todo antes de asignar, para no dejar el turno a medias
        if (colaboradorId is not { } colaborador)
            return Invalido("El colaborador del turno es obligatorio.");
        if (fecha is not { } dia)
            return Invalido("La fecha del turno es obligatoria.");
        // En los extremos del calendario no hay día anterior o siguiente con el que comparar
        if (dia == DateOnly.MinValue || dia == DateOnly.MaxValue)
            return Invalido("La fecha del turno no es válida.");
        if (horaInicio is not { } desde)
            return Invalido("La hora de inicio del turno es obligatoria.");
        if (horaFin is not { } hasta)
            return Invalido("La hora de fin del turno es obligatoria.");
        if (desde == hasta)
            return Invalido("La hora de fin debe ser distinta de la hora de inicio.");

        ColaboradorId = colaborador;
        Inicio = dia.ToDateTime(desde);
        // ADR 000010: si la hora de fin es anterior, el turno termina al día siguiente
        Fin = (hasta < desde ? dia.AddDays(1) : dia).ToDateTime(hasta);
        return Result.Success();
    }

    /// <summary>ADR 000011: el inicio se incluye y el fin no, así que los contiguos no se solapan.</summary>
    public bool SeSolapaCon(Turno otro) =>
        ColaboradorId == otro.ColaboradorId && Inicio < otro.Fin && otro.Inicio < Fin;

    /// <summary>ADR 000017: basta con ocupar alguna hora del festivo.</summary>
    public bool CoincideCon(Festivo festivo) => Fecha <= festivo.Fecha && festivo.Fecha <= UltimaFecha;

    private static Error Invalido(string mensaje) => new(ErrorType.Validation, mensaje);
}
