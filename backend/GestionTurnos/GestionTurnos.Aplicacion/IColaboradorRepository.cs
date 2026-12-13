using GestionTurnos.Dominio;

namespace GestionTurnos.Aplicacion;

/// <summary>Frontera con el almacenamiento de colaboradores.</summary>
public interface IColaboradorRepository
{
    Task<IReadOnlyList<Colaborador>> ListarAsync(CancellationToken ct);
    Task<Colaborador?> BuscarAsync(Guid id, CancellationToken ct);
    Task<bool> ExisteEmailAsync(string email, Guid idExcluido, CancellationToken ct);
    void Agregar(Colaborador colaborador);
    void Borrar(Colaborador colaborador);

    /// <exception cref="EmailDuplicadoException">Otro colaborador ya usa el email.</exception>
    Task GuardarAsync(CancellationToken ct);
}
