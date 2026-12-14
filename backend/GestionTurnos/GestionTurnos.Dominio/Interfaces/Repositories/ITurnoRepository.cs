using GestionTurnos.Dominio.Entities;
using GestionTurnos.Dominio.ValueObjects;

namespace GestionTurnos.Dominio.Interfaces.Repositories;

/// <summary>Frontera con el almacenamiento de turnos.</summary>
public interface ITurnoRepository
{
    Task<IReadOnlyList<Turno>> ListarAsync(CancellationToken ct);
    Task<Turno?> BuscarAsync(Guid id, CancellationToken ct);

    /// <returns>
    /// Los turnos del mismo colaborador que empiezan lo bastante cerca para poder solaparse con este.
    /// </returns>
    Task<IReadOnlyList<Turno>> ListarCercanosAsync(Turno turno, CancellationToken ct);

    /// <returns>Los turnos que empiezan lo bastante cerca para poder entrar en el rango.</returns>
    Task<IReadOnlyList<Turno>> ListarCandidatosAsync(RangoDeFechas rango, CancellationToken ct);

    void Agregar(Turno turno);
    void Borrar(Turno turno);

    /// <returns>
    /// Un error si la base de datos rechaza el turno: se solapa o su colaborador ya no existe.
    /// </returns>
    Task<Result> GuardarAsync(CancellationToken ct);
}
