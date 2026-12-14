using GestionTurnos.Dominio;
using GestionTurnos.Dominio.Interfaces.Files;
using GestionTurnos.Dominio.Interfaces.Repositories;
using GestionTurnos.Dominio.ValueObjects;

namespace GestionTurnos.Aplicacion;

/// <summary>Descarga de los turnos de un rango de fechas.</summary>
public class ExportacionDeTurnos(
    ITurnoRepository turnos, IColaboradorRepository colaboradores, ITurnoWriter writer)
{
    public async Task<Result<byte[]>> ExportarAsync(DateOnly? desde, DateOnly? hasta, CancellationToken ct)
    {
        var rango = RangoDeFechas.Crear(desde, hasta);
        if (!rango.IsSuccess) return rango.Error!;

        var candidatos = await turnos.ListarCandidatosAsync(rango.Value, ct);
        // Después de los turnos: así están todos los colaboradores a los que hacen referencia
        var emails = (await colaboradores.ListarAsync(ct)).ToDictionary(c => c.Id, c => c.Email);

        var filas = candidatos
            .Where(rango.Value.Incluye)
            .OrderBy(t => t.Inicio)
            .ThenBy(t => emails[t.ColaboradorId], StringComparer.Ordinal)
            .Select(t => new FilaDeExportacion(emails[t.ColaboradorId], t.Fecha, t.HoraInicio, t.HoraFin))
            .ToList();

        return writer.Escribir(filas);
    }
}
