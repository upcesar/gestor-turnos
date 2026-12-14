using GestionTurnos.Dominio.Entities;

namespace GestionTurnos.Dominio.ValueObjects;

/// <summary>Fechas inicial y final, ambas incluidas, de una exportación (ADR 000015).</summary>
public sealed record RangoDeFechas
{
    private RangoDeFechas(DateOnly desde, DateOnly hasta) => (Desde, Hasta) = (desde, hasta);

    public DateOnly Desde { get; }
    public DateOnly Hasta { get; }

    public static Result<RangoDeFechas> Crear(DateOnly? desde, DateOnly? hasta)
    {
        if (desde is not { } inicial)
            return Invalido("La fecha 'desde' es obligatoria.");
        if (hasta is not { } final)
            return Invalido("La fecha 'hasta' es obligatoria.");
        // En los extremos del calendario no hay día anterior o siguiente con el que comparar
        if (inicial == DateOnly.MinValue || final == DateOnly.MaxValue)
            return Invalido("El rango de fechas no es válido.");
        if (final < inicial)
            return Invalido("La fecha 'hasta' no puede ser anterior a la fecha 'desde'.");

        return new RangoDeFechas(inicial, final);
    }

    /// <summary>Entra todo turno que ocupe alguna hora de las fechas del rango.</summary>
    public bool Incluye(Turno turno) =>
        turno.Inicio < Hasta.AddDays(1).ToDateTime(TimeOnly.MinValue)
        && turno.Fin > Desde.ToDateTime(TimeOnly.MinValue);

    private static Error Invalido(string mensaje) => new(ErrorType.Validation, mensaje);
}
