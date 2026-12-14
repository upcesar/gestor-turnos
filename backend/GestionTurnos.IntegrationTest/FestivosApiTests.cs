using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GestionTurnos.WebApi;

namespace GestionTurnos.IntegrationTest;

/// <summary>Cada prueba usa su propia API: la caché y el cortacircuitos duran lo que ella.</summary>
public class FestivosApiTests : IAsyncLifetime
{
    private const string Ruta = "/api/turnos";
    private readonly ApiFactory _api = new();
    private HttpClient _cliente = null!;

    public async Task InitializeAsync()
    {
        await _api.InitializeAsync();
        _cliente = _api.CreateClient();
    }

    public Task DisposeAsync() => ((IAsyncLifetime)_api).DisposeAsync();

    private async Task<Guid> NuevoColaborador(string pais = "ES")
    {
        var respuesta = await _cliente.PostAsJsonAsync(
            "/api/colaboradores", new ColaboradorRequest("Ana", $"{Guid.NewGuid():N}@ejemplo.com", pais));
        respuesta.EnsureSuccessStatusCode();
        return (await respuesta.Content.ReadFromJsonAsync<ColaboradorResponse>())!.Id;
    }

    private Task<HttpResponseMessage> CrearTurno(Guid colaboradorId, string fecha, string inicio, string fin) =>
        _cliente.PostAsJsonAsync(Ruta, new { colaboradorId, fecha, horaInicio = inicio, horaFin = fin });

    /// <returns>La señal de festivo de cada turno del listado, en orden de inicio.</returns>
    private async Task<bool?[]> Senales()
    {
        var listado = await _cliente.GetFromJsonAsync<List<JsonElement>>(Ruta);
        return listado!.Select(turno => turno.GetProperty("coincideConFestivo"))
            .Select(senal => senal.ValueKind == JsonValueKind.Null ? (bool?)null : senal.GetBoolean())
            .ToArray();
    }

    [Fact]
    public async Task El_listado_senala_los_turnos_que_coinciden_con_un_festivo()
    {
        // Arrange
        _api.Nager.Festivo("ES", new DateOnly(2026, 12, 25));
        var colaborador = await NuevoColaborador();
        await CrearTurno(colaborador, "2026-12-23", "09:00", "14:00");
        await CrearTurno(colaborador, "2026-12-25", "09:00", "14:00");

        // Act
        var senales = await Senales();

        // Assert
        Assert.Equal([false, true], senales);
    }

    [Fact]
    public async Task Un_festivo_que_no_es_nacional_no_se_senala()
    {
        // Arrange
        _api.Nager.Festivo("ES", new DateOnly(2026, 9, 11), nacional: false);
        await CrearTurno(await NuevoColaborador(), "2026-09-11", "09:00", "14:00");

        // Act
        var senales = await Senales();

        // Assert
        Assert.Equal([false], senales);
    }

    [Fact]
    public async Task Un_turno_de_noche_coincide_con_el_festivo_del_anio_siguiente()
    {
        // Arrange
        _api.Nager.Festivo("ES", new DateOnly(2027, 1, 1));
        await CrearTurno(await NuevoColaborador(), "2026-12-31", "22:00", "06:00");

        // Act
        var senales = await Senales();

        // Assert
        Assert.Equal([true], senales);
    }

    [Fact]
    public async Task Cada_turno_se_compara_con_los_festivos_del_pais_de_su_colaborador()
    {
        // Arrange
        _api.Nager.Festivo("FR", new DateOnly(2026, 7, 14));
        await CrearTurno(await NuevoColaborador("ES"), "2026-07-14", "08:00", "12:00");
        await CrearTurno(await NuevoColaborador("FR"), "2026-07-14", "09:00", "13:00");

        // Act
        var senales = await Senales();

        // Assert
        Assert.Equal([false, true], senales);
    }

    [Fact]
    public async Task Con_la_API_de_festivos_caida_se_guarda_y_se_lista_sin_saber_si_es_festivo()
    {
        // Arrange
        _api.Nager.Caida = true;

        // Act
        var alta = await CrearTurno(await NuevoColaborador(), "2026-12-25", "09:00", "14:00");
        var senales = await Senales();

        // Assert
        Assert.Equal(HttpStatusCode.Created, alta.StatusCode);
        Assert.Equal([null], senales);
    }
}
