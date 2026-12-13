using GestionTurnos.Dominio;

namespace GestionTurnos.Aplicacion;

public class ColaboradorService(IColaboradorRepository repository)
{
    public Task<IReadOnlyList<Colaborador>> ListarAsync(CancellationToken ct) => repository.ListarAsync(ct);

    public Task<Colaborador?> BuscarAsync(Guid id, CancellationToken ct) => repository.BuscarAsync(id, ct);

    public async Task<Colaborador> CrearAsync(string nombre, string email, string pais, CancellationToken ct)
    {
        var colaborador = new Colaborador(nombre, email, pais);
        await ComprobarEmailLibreAsync(colaborador, ct);
        repository.Agregar(colaborador);
        await repository.GuardarAsync(ct);
        return colaborador;
    }

    /// <returns>El colaborador modificado, o <c>null</c> si no existe.</returns>
    public async Task<Colaborador?> ModificarAsync(
        Guid id, string nombre, string email, string pais, CancellationToken ct)
    {
        var colaborador = await repository.BuscarAsync(id, ct);
        if (colaborador is null) return null;

        colaborador.Modificar(nombre, email, pais);
        await ComprobarEmailLibreAsync(colaborador, ct);
        await repository.GuardarAsync(ct);
        return colaborador;
    }

    /// <returns><c>false</c> si el colaborador no existe.</returns>
    public async Task<bool> BorrarAsync(Guid id, CancellationToken ct)
    {
        var colaborador = await repository.BuscarAsync(id, ct);
        if (colaborador is null) return false;

        repository.Borrar(colaborador);
        await repository.GuardarAsync(ct);
        return true;
    }

    private async Task ComprobarEmailLibreAsync(Colaborador colaborador, CancellationToken ct)
    {
        if (await repository.ExisteEmailAsync(colaborador.Email, colaborador.Id, ct))
            throw new EmailDuplicadoException(colaborador.Email);
    }
}
