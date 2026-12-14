using GestionTurnos.Dominio.Entities;

namespace GestionTurnos.Dominio.Interfaces.Repositories;

/// <summary>Frontera con el almacenamiento de colaboradores.</summary>
public interface IColaboradorRepository
{
    Task<IReadOnlyList<Colaborador>> ListarAsync(CancellationToken ct);
    Task<Colaborador?> BuscarAsync(Guid id, CancellationToken ct);
    /// <param name="email">Ya normalizado.</param>
    Task<Colaborador?> BuscarPorEmailAsync(string email, CancellationToken ct);
    Task<bool> ExisteEmailAsync(string email, Guid idExcluido, CancellationToken ct);
    Task<bool> TieneTurnosAsync(Guid id, CancellationToken ct);
    void Agregar(Colaborador colaborador);
    void Borrar(Colaborador colaborador);

    /// <returns>
    /// Un error <see cref="ErrorType.Conflict"/> si otro colaborador ya usa el email o si se borra uno con turnos.
    /// </returns>
    Task<Result> GuardarAsync(CancellationToken ct);
}
