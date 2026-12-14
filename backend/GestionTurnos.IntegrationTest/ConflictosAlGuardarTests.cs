using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GestionTurnos.Dominio;
using GestionTurnos.Dominio.Entities;
using GestionTurnos.Dominio.Interfaces.Repositories;
using GestionTurnos.Dominio.ValueObjects;
using GestionTurnos.Infra.Repositories;
using GestionTurnos.WebApi;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace GestionTurnos.IntegrationTest;

/// <summary>
/// Otra petición cambia los datos entre la comprobación previa y el guardado: aquí la comprobación no ve nada
/// y decide la base de datos.
/// </summary>
public class ConflictosAlGuardarTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _cliente = api.WithWebHostBuilder(builder => builder.ConfigureTestServices(
        services => services
            .AddScoped<ColaboradorRepository>()
            .AddScoped<TurnoRepository>()
            .AddScoped<IColaboradorRepository, ColaboradoresQueNoAvisan>()
            .AddScoped<ITurnoRepository, TurnosQueNoAvisan>())).CreateClient();

    private static string NuevoEmail() => $"{Guid.NewGuid():N}@ejemplo.com";

    private async Task<ColaboradorResponse> NuevoColaborador(string? email = null)
    {
        var respuesta = await _cliente.PostAsJsonAsync(
            "/api/colaboradores", new ColaboradorRequest("Ana", email ?? NuevoEmail(), "ES"));
        respuesta.EnsureSuccessStatusCode();
        return (await respuesta.Content.ReadFromJsonAsync<ColaboradorResponse>())!;
    }

    private static TurnoRequest Peticion(Guid colaborador, int desde, int hasta) =>
        new(colaborador, new DateOnly(2026, 12, 15), new TimeOnly(desde, 0), new TimeOnly(hasta, 0));

    [Fact]
    public async Task Un_alta_con_un_email_recien_usado_devuelve_409()
    {
        // Arrange
        var otro = await NuevoColaborador();

        // Act
        var respuesta = await _cliente.PostAsJsonAsync(
            "/api/colaboradores", new ColaboradorRequest("Eva", otro.Email, "ES"));

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
    }

    [Fact]
    public async Task Un_cambio_a_un_email_recien_usado_devuelve_409()
    {
        // Arrange
        var otro = await NuevoColaborador();
        var creado = await NuevoColaborador();

        // Act
        var respuesta = await _cliente.PutAsJsonAsync(
            $"/api/colaboradores/{creado.Id}", new ColaboradorRequest("Ana", otro.Email, "ES"));

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
    }

    [Fact]
    public async Task Un_turno_que_se_solapa_con_otro_recien_creado_devuelve_409_al_crearlo_y_al_modificarlo()
    {
        // Arrange
        var colaborador = (await NuevoColaborador()).Id;
        await _cliente.PostAsJsonAsync("/api/turnos", Peticion(colaborador, 9, 14));
        var tarde = await _cliente.PostAsJsonAsync("/api/turnos", Peticion(colaborador, 15, 18));

        // Act
        var alta = await _cliente.PostAsJsonAsync("/api/turnos", Peticion(colaborador, 13, 15));
        var cambio = await _cliente.PutAsJsonAsync(tarde.Headers.Location, Peticion(colaborador, 13, 18));

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, alta.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, cambio.StatusCode);
    }

    [Fact]
    public async Task Un_turno_cuyo_colaborador_no_llega_en_el_listado_no_dice_si_es_festivo()
    {
        // Arrange
        var colaborador = (await NuevoColaborador()).Id;
        await _cliente.PostAsJsonAsync("/api/turnos", Peticion(colaborador, 9, 14));

        // Act
        var listado = await _cliente.GetFromJsonAsync<List<JsonElement>>("/api/turnos");

        // Assert
        var turno = listado!.First(t => t.GetProperty("colaboradorId").GetGuid() == colaborador);
        Assert.Equal(JsonValueKind.Null, turno.GetProperty("coincideConFestivo").ValueKind);
    }

    private sealed class ColaboradoresQueNoAvisan(ColaboradorRepository real) : IColaboradorRepository
    {
        public Task<bool> ExisteEmailAsync(string email, Guid idExcluido, CancellationToken ct) =>
            Task.FromResult(false);
        public Task<IReadOnlyList<Colaborador>> ListarAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Colaborador>>([]);

        public Task<Colaborador?> BuscarAsync(Guid id, CancellationToken ct) => real.BuscarAsync(id, ct);
        public Task<Colaborador?> BuscarPorEmailAsync(string email, CancellationToken ct) =>
            real.BuscarPorEmailAsync(email, ct);
        public Task<bool> TieneTurnosAsync(Guid id, CancellationToken ct) => real.TieneTurnosAsync(id, ct);
        public void Agregar(Colaborador colaborador) => real.Agregar(colaborador);
        public void Borrar(Colaborador colaborador) => real.Borrar(colaborador);
        public Task<Result> GuardarAsync(CancellationToken ct) => real.GuardarAsync(ct);
    }

    private sealed class TurnosQueNoAvisan(TurnoRepository real) : ITurnoRepository
    {
        public Task<IReadOnlyList<Turno>> ListarCercanosAsync(Turno turno, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Turno>>([]);

        public Task<IReadOnlyList<Turno>> ListarAsync(CancellationToken ct) => real.ListarAsync(ct);
        public Task<Turno?> BuscarAsync(Guid id, CancellationToken ct) => real.BuscarAsync(id, ct);
        public Task<IReadOnlyList<Turno>> ListarCandidatosAsync(RangoDeFechas rango, CancellationToken ct) =>
            real.ListarCandidatosAsync(rango, ct);
        public void Agregar(Turno turno) => real.Agregar(turno);
        public void Borrar(Turno turno) => real.Borrar(turno);
        public Task<Result> GuardarAsync(CancellationToken ct) => real.GuardarAsync(ct);
    }
}
