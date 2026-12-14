using GestionTurnos.Aplicacion.Interfaces.Repositories;
using GestionTurnos.Dominio;

namespace GestionTurnos.Aplicacion;

public class TurnoService(ITurnoRepository turnos, IColaboradorRepository colaboradores)
{
    public Task<IReadOnlyList<Turno>> ListarAsync(CancellationToken ct) => turnos.ListarAsync(ct);

    public Task<Turno?> BuscarAsync(Guid id, CancellationToken ct) => turnos.BuscarAsync(id, ct);

    public async Task<Result<Turno>> CrearAsync(
        Guid? colaboradorId, DateOnly? fecha, TimeOnly? horaInicio, TimeOnly? horaFin, CancellationToken ct)
    {
        var alta = Turno.Crear(colaboradorId, fecha, horaInicio, horaFin);
        if (!alta.IsSuccess) return alta;

        var admisible = await ComprobarAsync(alta.Value, ct);
        if (!admisible.IsSuccess) return admisible.Error!;

        turnos.Agregar(alta.Value);
        var guardado = await turnos.GuardarAsync(ct);
        return guardado.IsSuccess ? alta : guardado.Error!;
    }

    public async Task<Result<Turno>> ModificarAsync(
        Guid id, Guid? colaboradorId, DateOnly? fecha, TimeOnly? horaInicio, TimeOnly? horaFin,
        CancellationToken ct)
    {
        var turno = await turnos.BuscarAsync(id, ct);
        if (turno is null) return TurnoErrors.NoExiste;

        var cambios = turno.Modificar(colaboradorId, fecha, horaInicio, horaFin);
        if (!cambios.IsSuccess) return cambios.Error!;

        var admisible = await ComprobarAsync(turno, ct);
        if (!admisible.IsSuccess) return admisible.Error!;

        var guardado = await turnos.GuardarAsync(ct);
        return guardado.IsSuccess ? turno : guardado.Error!;
    }

    public async Task<Result> BorrarAsync(Guid id, CancellationToken ct)
    {
        var turno = await turnos.BuscarAsync(id, ct);
        if (turno is null) return TurnoErrors.NoExiste;

        turnos.Borrar(turno);
        return await turnos.GuardarAsync(ct);
    }

    private async Task<Result> ComprobarAsync(Turno turno, CancellationToken ct)
    {
        if (await colaboradores.BuscarAsync(turno.ColaboradorId, ct) is null)
            return TurnoErrors.ColaboradorNoExiste;

        var cercanos = await turnos.ListarCercanosAsync(turno, ct);
        return cercanos.Any(otro => otro.Id != turno.Id && turno.SeSolapaCon(otro))
            ? TurnoErrors.Solape
            : Result.Success();
    }
}
