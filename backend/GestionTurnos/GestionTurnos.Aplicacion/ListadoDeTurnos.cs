using GestionTurnos.Dominio.Entities;
using GestionTurnos.Dominio.Interfaces.Apis;
using GestionTurnos.Dominio.Interfaces.Repositories;
using GestionTurnos.Dominio.ValueObjects;

namespace GestionTurnos.Aplicacion;

/// <param name="CoincideConFestivo">Nulo si no se puede saber (ADR 000018).</param>
public record TurnoListado(Turno Turno, bool? CoincideConFestivo);

/// <summary>Los turnos, cada uno con la indicación de si coincide con un festivo (ADR 000017).</summary>
public class ListadoDeTurnos(
    ITurnoRepository turnos, IColaboradorRepository colaboradores, IFestivoClient festivos)
{
    public async Task<IReadOnlyList<TurnoListado>> ListarAsync(CancellationToken ct)
    {
        var todos = await turnos.ListarAsync(ct);
        var paises = (await colaboradores.ListarAsync(ct)).ToDictionary(c => c.Id, c => c.Pais);

        // Una consulta por país y año, todas a la vez para que las esperas no se sumen
        var consultas = todos
            .Where(turno => paises.ContainsKey(turno.ColaboradorId))
            .SelectMany(turno => Anios(turno).Select(anio => (Pais: paises[turno.ColaboradorId], Anio: anio)))
            .Distinct()
            .ToList();
        var respuestas = await Task.WhenAll(
            consultas.Select(consulta => festivos.ObtenerAsync(consulta.Pais, consulta.Anio, ct)));
        var porPaisYAnio = consultas.Zip(respuestas).ToDictionary(par => par.First, par => par.Second);

        return todos
            .Select(turno => new TurnoListado(turno, paises.TryGetValue(turno.ColaboradorId, out var pais)
                ? Coincide(turno, Anios(turno).Select(anio => porPaisYAnio[(pais, anio)]).ToList())
                : null))
            .ToList();
    }

    private static int[] Anios(Turno turno) =>
        turno.Fecha.Year == turno.UltimaFecha.Year
            ? [turno.Fecha.Year]
            : [turno.Fecha.Year, turno.UltimaFecha.Year];

    // Un festivo encontrado basta para decir que sí; para decir que no hacen falta todos los años
    private static bool? Coincide(Turno turno, List<IReadOnlyList<Festivo>?> anios) =>
        anios.Any(anio => anio is not null && anio.Any(turno.CoincideCon)) ? true
        : anios.Contains(null) ? null
        : false;
}
