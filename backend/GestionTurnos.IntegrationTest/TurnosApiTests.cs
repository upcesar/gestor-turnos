using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GestionTurnos.Dominio.Entities;
using GestionTurnos.Dominio.Errors;
using GestionTurnos.Dominio.Interfaces.Repositories;
using GestionTurnos.WebApi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace GestionTurnos.IntegrationTest;

public class TurnosApiTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private const string Ruta = "/api/turnos";
    private const string Solapado = "El turno se solapa con otro turno del colaborador.";
    private readonly HttpClient _cliente = api.CreateClient();

    // La base de datos se comparte entre pruebas: cada una usa su propio colaborador
    private async Task<Guid> NuevoColaborador()
    {
        var respuesta = await _cliente.PostAsJsonAsync(
            "/api/colaboradores", new ColaboradorRequest("Ana", $"{Guid.NewGuid():N}@ejemplo.com", "ES"));
        respuesta.EnsureSuccessStatusCode();
        return (await respuesta.Content.ReadFromJsonAsync<ColaboradorResponse>())!.Id;
    }

    private static object Peticion(Guid colaboradorId, string inicio, string fin) =>
        new { colaboradorId, fecha = "2026-12-15", horaInicio = inicio, horaFin = fin };

    private async Task<TurnoResponse> CrearTurno(Guid colaboradorId, string inicio, string fin)
    {
        var respuesta = await _cliente.PostAsJsonAsync(Ruta, Peticion(colaboradorId, inicio, fin));
        respuesta.EnsureSuccessStatusCode();
        return (await respuesta.Content.ReadFromJsonAsync<TurnoResponse>())!;
    }

    private static async Task ComprobarProblema(
        HttpResponseMessage respuesta, HttpStatusCode estado, string titulo, string detalle)
    {
        Assert.Equal(estado, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
        var problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal((titulo, detalle), (problema!.Title, problema.Detail));
    }

    [Fact]
    public async Task Crear_un_turno_de_noche_devuelve_201_y_permite_consultarlo()
    {
        // Arrange
        var colaborador = await NuevoColaborador();

        // Act
        var respuesta = await _cliente.PostAsJsonAsync(Ruta, Peticion(colaborador, "22:00", "06:00"));

        // Assert
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var turno = await _cliente.GetFromJsonAsync<TurnoResponse>(respuesta.Headers.Location);
        Assert.Equal(
            (colaborador, new DateOnly(2026, 12, 15), new TimeOnly(22, 0), new TimeOnly(6, 0)),
            (turno!.ColaboradorId, turno.Fecha, turno.HoraInicio, turno.HoraFin));
    }

    [Fact]
    public async Task El_listado_devuelve_los_turnos_ordenados_por_inicio()
    {
        // Arrange
        var colaborador = await NuevoColaborador();
        var tarde = await CrearTurno(colaborador, "15:00", "18:00");
        var manana = await CrearTurno(colaborador, "08:00", "12:00");

        // Act
        var listado = await _cliente.GetFromJsonAsync<List<TurnoResponse>>(Ruta);

        // Assert
        Assert.Equal([manana, tarde], listado!.Where(t => t.ColaboradorId == colaborador));
    }

    [Fact]
    public async Task Crear_sin_datos_validos_devuelve_400_con_el_motivo()
    {
        // Arrange
        var sinFecha = new { colaboradorId = await NuevoColaborador(), horaInicio = "09:00", horaFin = "14:00" };

        // Act
        var respuesta = await _cliente.PostAsJsonAsync(Ruta, sinFecha);

        // Assert
        await ComprobarProblema(respuesta, HttpStatusCode.BadRequest,
            "Datos no válidos", "La fecha del turno es obligatoria.");
    }

    [Fact]
    public async Task Crear_un_turno_de_un_colaborador_que_no_existe_devuelve_400()
    {
        // Arrange
        var peticion = Peticion(Guid.NewGuid(), "09:00", "14:00");

        // Act
        var respuesta = await _cliente.PostAsJsonAsync(Ruta, peticion);

        // Assert
        await ComprobarProblema(respuesta, HttpStatusCode.BadRequest,
            "Datos no válidos", "No existe el colaborador.");
    }

    [Fact]
    public async Task Crear_un_turno_solapado_devuelve_409()
    {
        // Arrange
        var colaborador = await NuevoColaborador();
        await CrearTurno(colaborador, "22:00", "06:00");

        // Act
        var respuesta = await _cliente.PostAsJsonAsync(Ruta, Peticion(colaborador, "23:00", "23:30"));

        // Assert
        await ComprobarProblema(respuesta, HttpStatusCode.Conflict, "Turno solapado", Solapado);
    }

    [Fact]
    public async Task Los_turnos_contiguos_y_los_de_otro_colaborador_se_admiten()
    {
        // Arrange
        var colaborador = await NuevoColaborador();
        var otro = await NuevoColaborador();
        await CrearTurno(colaborador, "09:00", "14:00");

        // Act
        var contiguo = await _cliente.PostAsJsonAsync(Ruta, Peticion(colaborador, "14:00", "18:00"));
        var mismoHorario = await _cliente.PostAsJsonAsync(Ruta, Peticion(otro, "09:00", "14:00"));

        // Assert
        Assert.Equal(HttpStatusCode.Created, contiguo.StatusCode);
        Assert.Equal(HttpStatusCode.Created, mismoHorario.StatusCode);
    }

    [Fact]
    public async Task Modificar_un_turno_no_choca_consigo_mismo_y_guarda_los_cambios()
    {
        // Arrange
        var colaborador = await NuevoColaborador();
        var turno = await CrearTurno(colaborador, "09:00", "14:00");

        // Act
        var respuesta = await _cliente.PutAsJsonAsync($"{Ruta}/{turno.Id}", Peticion(colaborador, "10:00", "15:00"));

        // Assert
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var consultado = await _cliente.GetFromJsonAsync<TurnoResponse>($"{Ruta}/{turno.Id}");
        Assert.Equal((new TimeOnly(10, 0), new TimeOnly(15, 0)), (consultado!.HoraInicio, consultado.HoraFin));
    }

    [Fact]
    public async Task Reasignar_un_turno_a_quien_ya_tiene_ese_horario_devuelve_409_y_no_cambia_nada()
    {
        // Arrange
        var colaborador = await NuevoColaborador();
        var otro = await NuevoColaborador();
        await CrearTurno(otro, "09:00", "14:00");
        var turno = await CrearTurno(colaborador, "09:00", "14:00");

        // Act
        var respuesta = await _cliente.PutAsJsonAsync($"{Ruta}/{turno.Id}", Peticion(otro, "09:00", "14:00"));

        // Assert
        await ComprobarProblema(respuesta, HttpStatusCode.Conflict, "Turno solapado", Solapado);
        Assert.Equal(turno, await _cliente.GetFromJsonAsync<TurnoResponse>($"{Ruta}/{turno.Id}"));
    }

    [Fact]
    public async Task Modificar_con_datos_no_validos_devuelve_400()
    {
        // Arrange
        var colaborador = await NuevoColaborador();
        var turno = await CrearTurno(colaborador, "09:00", "14:00");

        // Act
        var respuesta = await _cliente.PutAsJsonAsync($"{Ruta}/{turno.Id}", Peticion(colaborador, "09:00", "09:00"));

        // Assert
        await ComprobarProblema(respuesta, HttpStatusCode.BadRequest,
            "Datos no válidos", "La hora de fin debe ser distinta de la hora de inicio.");
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task Un_turno_que_no_existe_devuelve_404(string metodo)
    {
        // Arrange
        var peticion = new HttpRequestMessage(new HttpMethod(metodo), $"{Ruta}/{Guid.NewGuid()}");
        if (metodo == "PUT")
            peticion.Content = JsonContent.Create(Peticion(await NuevoColaborador(), "09:00", "14:00"));

        // Act
        var respuesta = await _cliente.SendAsync(peticion);

        // Assert
        await ComprobarProblema(respuesta, HttpStatusCode.NotFound, "No encontrado", "No existe el turno.");
    }

    [Fact]
    public async Task Borrar_un_turno_devuelve_204_y_deja_de_existir()
    {
        // Arrange
        var turno = await CrearTurno(await NuevoColaborador(), "09:00", "14:00");

        // Act
        var respuesta = await _cliente.DeleteAsync($"{Ruta}/{turno.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _cliente.GetAsync($"{Ruta}/{turno.Id}")).StatusCode);
    }

    [Fact]
    public async Task De_dos_altas_simultaneas_del_mismo_horario_solo_se_guarda_una()
    {
        // Se repite porque el choque depende de cómo se crucen las dos peticiones
        for (var intento = 0; intento < 20; intento++)
        {
            // Arrange
            var colaborador = await NuevoColaborador();
            var peticion = Peticion(colaborador, "09:00", "14:00");

            // Act
            var respuestas = await Task.WhenAll(
                _cliente.PostAsJsonAsync(Ruta, peticion), _cliente.PostAsJsonAsync(Ruta, peticion));

            // Assert
            Assert.Equal(
                [HttpStatusCode.Created, HttpStatusCode.Conflict],
                respuestas.Select(r => r.StatusCode).Order());
        }
    }

    [Fact]
    public async Task La_base_de_datos_rechaza_un_solape_que_supero_la_comprobacion_previa()
    {
        // Arrange: se guarda sin consultar antes los turnos, como dos altas simultáneas
        var colaborador = await NuevoColaborador();
        await CrearTurno(colaborador, "09:00", "14:00");
        await using var scope = api.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<ITurnoRepository>();
        repository.Agregar(Turno.Crear(
            colaborador, new DateOnly(2026, 12, 15), new TimeOnly(13, 0), new TimeOnly(15, 0)).Value);

        // Act
        var resultado = await repository.GuardarAsync(CancellationToken.None);

        // Assert
        Assert.Equal(TurnoErrors.Solape, resultado.Error);
    }

    [Fact]
    public async Task La_base_de_datos_rechaza_un_turno_cuyo_colaborador_ya_no_existe()
    {
        // Arrange: el colaborador se borra después de comprobar que existía
        await using var scope = api.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<ITurnoRepository>();
        repository.Agregar(Turno.Crear(
            Guid.NewGuid(), new DateOnly(2026, 12, 15), new TimeOnly(9, 0), new TimeOnly(14, 0)).Value);

        // Act
        var resultado = await repository.GuardarAsync(CancellationToken.None);

        // Assert
        Assert.Equal(TurnoErrors.ColaboradorNoExiste, resultado.Error);
    }

    [Fact]
    public async Task La_base_de_datos_impide_borrar_un_colaborador_con_turnos()
    {
        // Arrange: el turno se crea después de comprobar que no tenía ninguno
        var colaboradorId = await NuevoColaborador();
        await CrearTurno(colaboradorId, "09:00", "14:00");
        await using var scope = api.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IColaboradorRepository>();
        repository.Borrar((await repository.BuscarAsync(colaboradorId, CancellationToken.None))!);

        // Act
        var resultado = await repository.GuardarAsync(CancellationToken.None);

        // Assert
        Assert.Equal(ColaboradorErrors.ConTurnos, resultado.Error);
    }

    [Fact]
    public async Task El_documento_OpenAPI_publica_las_operaciones_de_turnos()
    {
        // Arrange
        const string documento = "/openapi/v1.json";

        // Act
        var openApi = await _cliente.GetFromJsonAsync<JsonElement>(documento);

        // Assert
        var operaciones = openApi.GetProperty("paths").EnumerateObject()
            .Where(ruta => ruta.Name.StartsWith(Ruta))
            .SelectMany(ruta => ruta.Value.EnumerateObject().Select(metodo => $"{metodo.Name} {ruta.Name}"))
            .Order();
        Assert.Equal(
            ["delete /api/turnos/{id}", "get /api/turnos", "get /api/turnos/{id}", "get /api/turnos/exportacion",
             "post /api/turnos", "post /api/turnos/importacion", "put /api/turnos/{id}"],
            operaciones);
    }
}
