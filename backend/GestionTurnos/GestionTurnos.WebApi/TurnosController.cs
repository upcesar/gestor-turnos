using GestionTurnos.Aplicacion;
using GestionTurnos.Dominio;
using GestionTurnos.Dominio.Errors;
using Microsoft.AspNetCore.Mvc;

namespace GestionTurnos.WebApi;

[ApiController]
[Route("api/turnos")]
[Produces("application/json")]
public class TurnosController(
    TurnoService turnos, ListadoDeTurnos listado,
    ImportacionDeTurnos importacion, ExportacionDeTurnos exportacion) : ControllerBase
{
    private const string TipoExcel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpGet]
    public async Task<IEnumerable<TurnoListadoResponse>> Listar(CancellationToken ct) =>
        (await listado.ListarAsync(ct)).Select(TurnoListadoResponse.Desde);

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

    [HttpGet("exportacion")]
    [ProducesResponseType<FileContentResult>(StatusCodes.Status200OK, TipoExcel)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Exportar(DateOnly? desde, DateOnly? hasta, CancellationToken ct)
    {
        var archivo = await exportacion.ExportarAsync(desde, hasta, ct);

        return archivo.IsSuccess
            ? File(archivo.Value, TipoExcel, FormattableString.Invariant($"turnos_{desde:yyyy-MM-dd}_{hasta:yyyy-MM-dd}.xlsx"))
            : this.Problema(archivo.Error!);
    }

    [HttpPost("importacion")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<InformeDeImportacion>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<InformeDeImportacion>> Importar(IFormFile? archivo, CancellationToken ct)
    {
        // Se comprueba aquí para explicarlo en términos del negocio y no con el mensaje genérico
        if (archivo is null)
            return Invalido("Hay que adjuntar un archivo .xlsx en el campo 'archivo'.");
        if (archivo.Length > ImportacionDeTurnos.MaximoDeBytes)
            return Invalido("El archivo supera el tamaño máximo de 2 MB.");

        await using var contenido = archivo.OpenReadStream();
        var informe = await importacion.ImportarAsync(contenido, ct);

        return informe.IsSuccess ? informe.Value : this.Problema(informe.Error!);
    }

    private JsonResult Invalido(string mensaje) => this.Problema(new Error(ErrorType.Validation, mensaje));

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
