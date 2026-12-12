using GestionTurnos.Aplicacion;
using Microsoft.AspNetCore.Mvc;

namespace GestionTurnos.WebApi;

[ApiController]
[Route("api/colaboradores")]
[Produces("application/json")]
public class ColaboradoresController(ColaboradorService colaboradores) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<ColaboradorResponse>> Listar(CancellationToken ct) =>
        (await colaboradores.ListarAsync(ct)).Select(ColaboradorResponse.Desde);

    [HttpGet("{id:guid}")]
    [ProducesResponseType<ColaboradorResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ColaboradorResponse>> Consultar(Guid id, CancellationToken ct)
    {
        var colaborador = await colaboradores.BuscarAsync(id, ct);
        return colaborador is null ? NotFound() : ColaboradorResponse.Desde(colaborador);
    }

    [HttpPost]
    [ProducesResponseType<ColaboradorResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ColaboradorResponse>> Crear(ColaboradorRequest request, CancellationToken ct)
    {
        var colaborador = await colaboradores.CrearAsync(
            request.Nombre ?? "", request.Email ?? "", request.Pais ?? "", ct);

        return CreatedAtAction(nameof(Consultar), new { id = colaborador.Id },
            ColaboradorResponse.Desde(colaborador));
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ColaboradorResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ColaboradorResponse>> Modificar(
        Guid id, ColaboradorRequest request, CancellationToken ct)
    {
        var colaborador = await colaboradores.ModificarAsync(
            id, request.Nombre ?? "", request.Email ?? "", request.Pais ?? "", ct);

        return colaborador is null ? NotFound() : ColaboradorResponse.Desde(colaborador);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Borrar(Guid id, CancellationToken ct) =>
        await colaboradores.BorrarAsync(id, ct) ? NoContent() : NotFound();
}
