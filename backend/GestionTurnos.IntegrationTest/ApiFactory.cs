using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace GestionTurnos.IntegrationTest;

/// <summary>La API completa contra un PostgreSQL desechable (ADR 000006).</summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _baseDeDatos = new PostgreSqlBuilder("postgres:17-alpine").Build();

    /// <summary>La API de festivos: ninguna prueba llama a la real.</summary>
    public NagerSimulado Nager { get; } = new();

    /// <summary>Configuración propia de una prueba; se fija antes de crear el cliente.</summary>
    public Dictionary<string, string?> Ajustes { get; } = [];

    public Task InitializeAsync() => _baseDeDatos.StartAsync();

    public Task PararBaseDeDatos() => _baseDeDatos.StopAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        await _baseDeDatos.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Se añade al final para que gane a appsettings.Development.json
        builder.ConfigureAppConfiguration(configuracion => configuracion.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:GestionTurnos"] = _baseDeDatos.GetConnectionString()
            }));
        builder.ConfigureAppConfiguration(configuracion => configuracion.AddInMemoryCollection(Ajustes));
        builder.ConfigureTestServices(services => services.ConfigureHttpClientDefaults(
            cliente => cliente.ConfigurePrimaryHttpMessageHandler(() => Nager)));
    }
}
