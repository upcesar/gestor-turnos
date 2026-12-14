using GestionTurnos.Aplicacion;
using GestionTurnos.Dominio.Errors;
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
        return colaborador is null
            ? this.Problema(ColaboradorErrors.NoExiste)
            : ColaboradorResponse.Desde(colaborador);
    }

    [HttpPost]
    [ProducesResponseType<ColaboradorResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ColaboradorResponse>> Crear(ColaboradorRequest request, CancellationToken ct)
    {
        var alta = await colaboradores.CrearAsync(
            request.Nombre ?? "", request.Email ?? "", request.Pais ?? "", ct);

        return alta.IsSuccess
            ? CreatedAtAction(nameof(Consultar), new { id = alta.Value.Id }, ColaboradorResponse.Desde(alta.Value))
            : this.Problema(alta.Error!);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<ColaboradorResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ColaboradorResponse>> Modificar(
        Guid id, ColaboradorRequest request, CancellationToken ct)
    {
        var cambios = await colaboradores.ModificarAsync(
            id, request.Nombre ?? "", request.Email ?? "", request.Pais ?? "", ct);

        return cambios.IsSuccess ? ColaboradorResponse.Desde(cambios.Value) : this.Problema(cambios.Error!);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Borrar(Guid id, CancellationToken ct)
    {
        var baja = await colaboradores.BorrarAsync(id, ct);
        return baja.IsSuccess ? NoContent() : this.Problema(baja.Error!);
    }
}
