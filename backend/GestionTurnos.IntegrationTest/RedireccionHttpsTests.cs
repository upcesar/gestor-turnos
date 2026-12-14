using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace GestionTurnos.IntegrationTest;

/// <summary>Usa su propia API: solo con un puerto HTTPS configurado hay a dónde redirigir.</summary>
public class RedireccionHttpsTests : IAsyncLifetime
{
    private readonly ApiFactory _api = new();

    public Task InitializeAsync() => _api.InitializeAsync();

    public Task DisposeAsync() => ((IAsyncLifetime)_api).DisposeAsync();

    [Fact]
    public async Task Una_peticion_sin_cifrar_se_redirige_a_HTTPS()
    {
        // Arrange
        _api.Ajustes["https_port"] = "5001";
        var cliente = _api.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        // Act
        var respuesta = await cliente.GetAsync("/api/colaboradores");

        // Assert
        Assert.Equal(HttpStatusCode.TemporaryRedirect, respuesta.StatusCode);
        Assert.Equal("https://localhost:5001/api/colaboradores", respuesta.Headers.Location?.AbsoluteUri);
    }
}
