using GestionTurnos.Dominio.ValueObjects;

namespace GestionTurnos.Dominio.Interfaces.Apis;

/// <summary>Frontera con la API de festivos.</summary>
public interface IFestivoClient
{
    /// <returns>Los festivos del país en ese año, o nulo si no se pueden saber.</returns>
    Task<IReadOnlyList<Festivo>?> ObtenerAsync(Pais pais, int anio, CancellationToken ct);
}
