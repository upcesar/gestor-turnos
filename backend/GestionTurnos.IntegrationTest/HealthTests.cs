using System.Net;
using System.Net.Http.Json;
using GestionTurnos.WebApi;
using Microsoft.Extensions.Options;

namespace GestionTurnos.IntegrationTest;

/// <summary>Cada prueba usa su propia API: cambia el circuito, la base de datos o la configuración.</summary>
public class HealthTests : IAsyncLifetime
{
    private readonly ApiFactory _api = new();

    public Task InitializeAsync() => _api.InitializeAsync();

    public Task DisposeAsync() => ((IAsyncLifetime)_api).DisposeAsync();

    private static async Task<(HttpStatusCode, string)> Salud(HttpClient cliente)
    {
        var respuesta = await cliente.GetAsync("/health");
        return (respuesta.StatusCode, await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Con_todo_en_marcha_la_API_esta_sana()
    {
        // Arrange
        var cliente = _api.CreateClient();

        // Act
        var salud = await Salud(cliente);

        // Assert
        Assert.Equal((HttpStatusCode.OK, "Healthy"), salud);
    }

    [Fact]
    public async Task Con_el_circuito_de_festivos_abierto_la_API_esta_degradada_pero_responde()
    {
        // Arrange
        _api.Nager.Caida = true;
        var cliente = _api.CreateClient();
        var alta = await cliente.PostAsJsonAsync(
            "/api/colaboradores", new ColaboradorRequest("Ana", "ana@ejemplo.com", "ES"));
        var colaboradorId = (await alta.Content.ReadFromJsonAsync<ColaboradorResponse>())!.Id;
        await cliente.PostAsJsonAsync(
            "/api/turnos", new TurnoRequest(colaboradorId, new(2026, 12, 25), new(9, 0), new(14, 0)));
        (await cliente.GetAsync("/api/turnos")).EnsureSuccessStatusCode();

        // Act
        var salud = await Salud(cliente);

        // Assert
        Assert.Equal((HttpStatusCode.OK, "Degraded"), salud);
    }

    [Fact]
    public async Task Sin_base_de_datos_la_API_no_esta_sana()
    {
        // Arrange
        var cliente = _api.CreateClient();
        await _api.PararBaseDeDatos();

        // Act
        var salud = await Salud(cliente);

        // Assert
        Assert.Equal((HttpStatusCode.ServiceUnavailable, "Unhealthy"), salud);
    }

    [Fact]
    public void Sin_cadena_de_conexion_la_API_no_arranca()
    {
        // Arrange
        _api.Ajustes["ConnectionStrings:GestionTurnos"] = null;

        // Act
        var error = Record.Exception(() => _api.CreateClient());

        // Assert
        Assert.Equal(
            "Falta la cadena de conexión 'GestionTurnos'.", Assert.IsType<InvalidOperationException>(error).Message);
    }

    [Theory]
    [InlineData("Festivos:IntentosAntesDeAbrir", "1")]
    [InlineData("Festivos:TiempoLimiteSegundos", "0")]
    [InlineData("Festivos:SegundosAbierto", "0")]
    [InlineData("Festivos:BaseUrl", "api/v4")]
    public void Con_una_configuracion_de_festivos_no_valida_la_API_no_arranca(string clave, string valor)
    {
        // Arrange
        _api.Ajustes[clave] = valor;

        // Act
        var error = Record.Exception(() => _api.CreateClient());

        // Assert
        Assert.Contains(clave, Assert.IsType<OptionsValidationException>(error).Message);
    }
}
