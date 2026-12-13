using GestionTurnos.Aplicacion;
using Microsoft.AspNetCore.Mvc;

namespace GestionTurnos.WebApi;

[ApiController]
[Route("api/turnos")]
[Produces("application/json")]
public class TurnosController(TurnoService turnos) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<TurnoResponse>> Listar(CancellationToken ct) =>
        (await turnos.ListarAsync(ct)).Select(TurnoResponse.Desde);

    [HttpGet("{id:guid}")]
    [ProducesResponseType<TurnoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TurnoResponse>> Consultar(Guid id, CancellationToken ct)
    {
        var turno = await turnos.BuscarAsync(id, ct);
        return turno is null ? this.Problema(TurnoErrors.NoExiste) : TurnoResponse.Desde(turno);
    }

    [HttpPost]
    [ProducesResponseType<TurnoResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TurnoResponse>> Crear(TurnoRequest request, CancellationToken ct)
    {
        var alta = await turnos.CrearAsync(
            request.ColaboradorId, request.Fecha, request.HoraInicio, request.HoraFin, ct);

        return alta.IsSuccess
            ? CreatedAtAction(nameof(Consultar), new { id = alta.Value.Id }, TurnoResponse.Desde(alta.Value))
            : this.Problema(alta.Error!);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<TurnoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TurnoResponse>> Modificar(Guid id, TurnoRequest request, CancellationToken ct)
    {
        var cambios = await turnos.ModificarAsync(
            id, request.ColaboradorId, request.Fecha, request.HoraInicio, request.HoraFin, ct);

        return cambios.IsSuccess ? TurnoResponse.Desde(cambios.Value) : this.Problema(cambios.Error!);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Borrar(Guid id, CancellationToken ct)
    {
        var baja = await turnos.BorrarAsync(id, ct);
        return baja.IsSuccess ? NoContent() : this.Problema(baja.Error!);
    }
}
