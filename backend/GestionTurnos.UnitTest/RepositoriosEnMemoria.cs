using GestionTurnos.Dominio;
using GestionTurnos.Dominio.Entities;
using GestionTurnos.Dominio.Interfaces.Repositories;
using GestionTurnos.Dominio.ValueObjects;

namespace GestionTurnos.UnitTest;

/// <summary>Los cambios se ven al agregar o borrar: estas pruebas no necesitan una unidad de trabajo.</summary>
internal sealed class ColaboradoresGuardados(params Colaborador[] iniciales) : IColaboradorRepository
{
    public List<Colaborador> Todos { get; } = [.. iniciales];
    public HashSet<Guid> ConTurnos { get; } = [];

    public Task<IReadOnlyList<Colaborador>> ListarAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Colaborador>>(Todos);
    public Task<Colaborador?> BuscarAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Todos.SingleOrDefault(c => c.Id == id));
    public Task<Colaborador?> BuscarPorEmailAsync(string email, CancellationToken ct) =>
        Task.FromResult(Todos.SingleOrDefault(c => c.Email == email));
    public Task<bool> ExisteEmailAsync(string email, Guid idExcluido, CancellationToken ct) =>
        Task.FromResult(Todos.Any(c => c.Email == email && c.Id != idExcluido));
    public Task<bool> TieneTurnosAsync(Guid id, CancellationToken ct) => Task.FromResult(ConTurnos.Contains(id));
    public void Agregar(Colaborador colaborador) => Todos.Add(colaborador);
    public void Borrar(Colaborador colaborador) => Todos.Remove(colaborador);
    public Task<Result> GuardarAsync(CancellationToken ct) => Task.FromResult(Result.Success());
}

internal sealed class TurnosGuardados(params Turno[] iniciales) : ITurnoRepository
{
    public List<Turno> Todos { get; } = [.. iniciales];

    public Task<IReadOnlyList<Turno>> ListarAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Turno>>(Todos);
    public Task<Turno?> BuscarAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Todos.SingleOrDefault(t => t.Id == id));
    public Task<IReadOnlyList<Turno>> ListarCercanosAsync(Turno turno, CancellationToken ct) => ListarAsync(ct);
    public Task<IReadOnlyList<Turno>> ListarCandidatosAsync(RangoDeFechas rango, CancellationToken ct) =>
        ListarAsync(ct);
    public void Agregar(Turno turno) => Todos.Add(turno);
    public void Borrar(Turno turno) => Todos.Remove(turno);
    public Task<Result> GuardarAsync(CancellationToken ct) => Task.FromResult(Result.Success());
}
