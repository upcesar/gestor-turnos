using GestionTurnos.Dominio;
using GestionTurnos.Dominio.Entities;
using GestionTurnos.Dominio.Errors;
using GestionTurnos.Dominio.Interfaces.Repositories;

namespace GestionTurnos.Aplicacion;

public class ColaboradorService(IColaboradorRepository repository)
{
    public Task<IReadOnlyList<Colaborador>> ListarAsync(CancellationToken ct) => repository.ListarAsync(ct);

    public Task<Colaborador?> BuscarAsync(Guid id, CancellationToken ct) => repository.BuscarAsync(id, ct);

    public async Task<Result<Colaborador>> CrearAsync(
        string nombre, string email, string pais, CancellationToken ct)
    {
        var alta = Colaborador.Crear(nombre, email, pais);
        if (!alta.IsSuccess) return alta;

        var libre = await ComprobarEmailLibreAsync(alta.Value, ct);
        if (!libre.IsSuccess) return libre.Error!;

        repository.Agregar(alta.Value);
        var guardado = await repository.GuardarAsync(ct);
        return guardado.IsSuccess ? alta : guardado.Error!;
    }

    public async Task<Result<Colaborador>> ModificarAsync(
        Guid id, string nombre, string email, string pais, CancellationToken ct)
    {
        var colaborador = await repository.BuscarAsync(id, ct);
        if (colaborador is null) return ColaboradorErrors.NoExiste;

        var cambios = colaborador.Modificar(nombre, email, pais);
        if (!cambios.IsSuccess) return cambios.Error!;

        var libre = await ComprobarEmailLibreAsync(colaborador, ct);
        if (!libre.IsSuccess) return libre.Error!;

        var guardado = await repository.GuardarAsync(ct);
        return guardado.IsSuccess ? colaborador : guardado.Error!;
    }

    public async Task<Result> BorrarAsync(Guid id, CancellationToken ct)
    {
        var colaborador = await repository.BuscarAsync(id, ct);
        if (colaborador is null) return ColaboradorErrors.NoExiste;
        if (await repository.TieneTurnosAsync(id, ct)) return ColaboradorErrors.ConTurnos;

        repository.Borrar(colaborador);
        return await repository.GuardarAsync(ct);
    }

    private async Task<Result> ComprobarEmailLibreAsync(Colaborador colaborador, CancellationToken ct) =>
        await repository.ExisteEmailAsync(colaborador.Email, colaborador.Id, ct)
            ? ColaboradorErrors.EmailDuplicado(colaborador.Email)
            : Result.Success();
}
