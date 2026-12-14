using System.Net.Http.Json;
using GestionTurnos.Dominio.Interfaces.Apis;
using GestionTurnos.Dominio.ValueObjects;
using Microsoft.Extensions.Caching.Memory;

namespace GestionTurnos.Infra.Apis;

/// <summary>Festivos nacionales de Nager.Date, API v4 (ADR 000018).</summary>
public class NagerFestivoClient(HttpClient http, IMemoryCache cache, ILogger<NagerFestivoClient> logger)
    : IFestivoClient
{
    private static readonly TimeSpan Vigencia = TimeSpan.FromHours(24);

    public async Task<IReadOnlyList<Festivo>?> ObtenerAsync(Pais pais, int anio, CancellationToken ct)
    {
        var clave = (nameof(NagerFestivoClient), pais.Codigo, anio);
        if (cache.TryGetValue(clave, out IReadOnlyList<Festivo>? guardados)) return guardados;

        try
        {
            var respuesta = await http.GetFromJsonAsync<List<NagerHoliday>>(
                FormattableString.Invariant($"Holidays/{pais.Codigo}/{anio}"), ct);

            // ADR 000017: solo cuentan los nacionales de tipo Public
            IReadOnlyList<Festivo> festivos = respuesta!
                .Where(h => h.NationalHoliday && h.HolidayTypes.Contains("Public"))
                .Select(h => new Festivo(h.Date))
                .ToList();
            return cache.Set(clave, festivos, Vigencia);
        }
        // Error HTTP, tiempo agotado, circuito abierto o respuesta ilegible: el listado sigue sin festivos
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(e, "No se pudieron consultar los festivos de {Pais} en {Anio}.", pais.Codigo, anio);
            return null;
        }
    }

    private sealed record NagerHoliday
    {
        public required DateOnly Date { get; init; }
        public required bool NationalHoliday { get; init; }
        public required string[] HolidayTypes { get; init; }
    }
}
