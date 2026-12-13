using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Testcontainers.PostgreSql;

namespace GestionTurnos.IntegrationTest;

/// <summary>La API completa contra un PostgreSQL desechable (ADR 000006).</summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _baseDeDatos = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public Task InitializeAsync() => _baseDeDatos.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        await _baseDeDatos.DisposeAsync();
    }

    // Se añade al final para que gane a appsettings.Development.json
    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.ConfigureAppConfiguration(configuracion => configuracion.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:GestionTurnos"] = _baseDeDatos.GetConnectionString()
            }));
}
