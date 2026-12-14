using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GestionTurnos.Dominio;
using GestionTurnos.Dominio.Entities;
using GestionTurnos.Dominio.Interfaces.Repositories;
using GestionTurnos.WebApi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace GestionTurnos.IntegrationTest;

public class ColaboradoresApiTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private const string Ruta = "/api/colaboradores";
    private readonly HttpClient _cliente = api.CreateClient();

    // La base de datos se comparte entre pruebas: cada una usa su propio email
    private static string NuevoEmail() => $"{Guid.NewGuid():N}@ejemplo.com";

    private async Task<ColaboradorResponse> CrearColaborador(string? email = null)
    {
        var respuesta = await _cliente.PostAsJsonAsync(Ruta, new ColaboradorRequest("Ana", email ?? NuevoEmail(), "ES"));
        respuesta.EnsureSuccessStatusCode();
        return (await respuesta.Content.ReadFromJsonAsync<ColaboradorResponse>())!;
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
    public async Task Crear_un_colaborador_devuelve_201_y_permite_consultarlo()
    {
        // Arrange
        var peticion = new ColaboradorRequest("Ana", NuevoEmail(), "es");

        // Act
        var respuesta = await _cliente.PostAsJsonAsync(Ruta, peticion);

        // Assert
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var consultado = await _cliente.GetFromJsonAsync<ColaboradorResponse>(respuesta.Headers.Location);
        Assert.Equal(("Ana", peticion.Email, "ES"), (consultado!.Nombre, consultado.Email, consultado.Pais));
    }

    [Fact]
    public async Task El_listado_incluye_los_colaboradores_creados()
    {
        // Arrange
        var creado = await CrearColaborador();

        // Act
        var listado = await _cliente.GetFromJsonAsync<List<ColaboradorResponse>>(Ruta);

        // Assert
        Assert.Contains(creado, listado!);
    }

    [Fact]
    public async Task Consultar_un_colaborador_que_no_existe_devuelve_404()
    {
        // Arrange
        var ruta = $"{Ruta}/{Guid.NewGuid()}";

        // Act
        var respuesta = await _cliente.GetAsync(ruta);

        // Assert
        await ComprobarProblema(respuesta, HttpStatusCode.NotFound,
            "No encontrado", "No existe el colaborador.");
    }

    [Fact]
    public async Task Crear_sin_datos_validos_devuelve_400_con_el_motivo()
    {
        // Arrange
        var sinNombre = new { email = NuevoEmail(), pais = "ES" };

        // Act
        var respuesta = await _cliente.PostAsJsonAsync(Ruta, sinNombre);

        // Assert
        await ComprobarProblema(respuesta, HttpStatusCode.BadRequest,
            "Datos no válidos", "El nombre del colaborador es obligatorio.");
    }

    [Theory]
    [InlineData(null, "eva@ejemplo.com", "ES", "El nombre del colaborador es obligatorio.")]
    [InlineData("Eva", null, "ES", "El email del colaborador no es válido.")]
    [InlineData("Eva", "eva@ejemplo.com", null, "El país debe ser un código de dos letras, por ejemplo ES.")]
    public async Task Modificar_sin_alguno_de_los_datos_devuelve_400_con_el_motivo(
        string? nombre, string? email, string? pais, string motivo)
    {
        // Arrange
        var creado = await CrearColaborador();

        // Act
        var respuesta = await _cliente.PutAsJsonAsync($"{Ruta}/{creado.Id}", new { nombre, email, pais });

        // Assert
        await ComprobarProblema(respuesta, HttpStatusCode.BadRequest, "Datos no válidos", motivo);
    }

    [Theory]
    [InlineData(null, "ES", "El email del colaborador no es válido.")]
    [InlineData("eva@ejemplo.com", null, "El país debe ser un código de dos letras, por ejemplo ES.")]
    public async Task Crear_sin_email_o_sin_pais_devuelve_400_con_el_motivo(string? email, string? pais, string motivo)
    {
        // Arrange
        var peticion = new { nombre = "Eva", email, pais };

        // Act
        var respuesta = await _cliente.PostAsJsonAsync(Ruta, peticion);

        // Assert
        await ComprobarProblema(respuesta, HttpStatusCode.BadRequest, "Datos no válidos", motivo);
    }

    [Fact]
    public async Task Crear_con_un_email_ya_usado_con_otras_mayusculas_devuelve_409()
    {
        // Arrange
        var existente = await CrearColaborador();

        // Act
        var respuesta = await _cliente.PostAsJsonAsync(
            Ruta, new ColaboradorRequest("Eva", existente.Email.ToUpperInvariant(), "PT"));

        // Assert
        await ComprobarProblema(respuesta, HttpStatusCode.Conflict,
            "Email ya en uso", $"Ya existe un colaborador con el email {existente.Email}.");
    }

    [Fact]
    public async Task Modificar_un_colaborador_devuelve_200_y_guarda_los_cambios()
    {
        // Arrange
        var creado = await CrearColaborador();
        var cambios = new ColaboradorRequest("Eva", creado.Email, "PT");

        // Act
        var respuesta = await _cliente.PutAsJsonAsync($"{Ruta}/{creado.Id}", cambios);

        // Assert
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var consultado = await _cliente.GetFromJsonAsync<ColaboradorResponse>($"{Ruta}/{creado.Id}");
        Assert.Equal(("Eva", "PT"), (consultado!.Nombre, consultado.Pais));
    }

    [Fact]
    public async Task Modificar_con_datos_no_validos_devuelve_400()
    {
        // Arrange
        var creado = await CrearColaborador();

        // Act
        var respuesta = await _cliente.PutAsJsonAsync(
            $"{Ruta}/{creado.Id}", new ColaboradorRequest("Ana", "no-es-un-email", "ES"));

        // Assert
        await ComprobarProblema(respuesta, HttpStatusCode.BadRequest,
            "Datos no válidos", "El email del colaborador no es válido.");
    }

    [Fact]
    public async Task Modificar_un_colaborador_que_no_existe_devuelve_404()
    {
        // Arrange
        var cambios = new ColaboradorRequest("Ana", NuevoEmail(), "ES");

        // Act
        var respuesta = await _cliente.PutAsJsonAsync($"{Ruta}/{Guid.NewGuid()}", cambios);

        // Assert
        await ComprobarProblema(respuesta, HttpStatusCode.NotFound,
            "No encontrado", "No existe el colaborador.");
    }

    [Fact]
    public async Task Modificar_con_el_email_de_otro_colaborador_devuelve_409()
    {
        // Arrange
        var otro = await CrearColaborador();
        var creado = await CrearColaborador();

        // Act
        var respuesta = await _cliente.PutAsJsonAsync(
            $"{Ruta}/{creado.Id}", new ColaboradorRequest("Ana", otro.Email, "ES"));

        // Assert
        await ComprobarProblema(respuesta, HttpStatusCode.Conflict,
            "Email ya en uso", $"Ya existe un colaborador con el email {otro.Email}.");
    }

    [Fact]
    public async Task Borrar_un_colaborador_devuelve_204_y_deja_de_existir()
    {
        // Arrange
        var creado = await CrearColaborador();

        // Act
        var respuesta = await _cliente.DeleteAsync($"{Ruta}/{creado.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _cliente.GetAsync($"{Ruta}/{creado.Id}")).StatusCode);
    }

    [Fact]
    public async Task Borrar_un_colaborador_con_turnos_devuelve_409_y_conserva_ambos()
    {
        // Arrange
        var creado = await CrearColaborador();
        var alta = await _cliente.PostAsJsonAsync(
            "/api/turnos",
            new TurnoRequest(creado.Id, new DateOnly(2026, 12, 15), new TimeOnly(9, 0), new TimeOnly(14, 0)));
        alta.EnsureSuccessStatusCode();

        // Act
        var respuesta = await _cliente.DeleteAsync($"{Ruta}/{creado.Id}");

        // Assert
        await ComprobarProblema(respuesta, HttpStatusCode.Conflict,
            "Colaborador con turnos", "No se puede borrar un colaborador con turnos.");
        Assert.Equal(HttpStatusCode.OK, (await _cliente.GetAsync($"{Ruta}/{creado.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _cliente.GetAsync(alta.Headers.Location)).StatusCode);
    }

    [Fact]
    public async Task Borrar_un_colaborador_que_no_existe_devuelve_404()
    {
        // Arrange
        var ruta = $"{Ruta}/{Guid.NewGuid()}";

        // Act
        var respuesta = await _cliente.DeleteAsync(ruta);

        // Assert
        await ComprobarProblema(respuesta, HttpStatusCode.NotFound,
            "No encontrado", "No existe el colaborador.");
    }

    [Fact]
    public async Task El_indice_unico_rechaza_un_email_repetido_que_supero_la_comprobacion_previa()
    {
        // Arrange: dos altas simultáneas, simuladas guardando sin consultar antes el email
        var email = NuevoEmail();
        await CrearColaborador(email);
        await using var scope = api.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IColaboradorRepository>();
        repository.Agregar(Colaborador.Crear("Eva", email, "ES").Value);

        // Act
        var resultado = await repository.GuardarAsync(CancellationToken.None);

        // Assert: el resultado que la API traduce a 409
        Assert.Equal(ErrorType.Conflict, resultado.Error?.Type);
        Assert.Contains(email, resultado.Error!.Message);
    }

    [Fact]
    public async Task Un_guardado_cancelado_no_se_presenta_como_una_regla_incumplida()
    {
        // Arrange
        await using var scope = api.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IColaboradorRepository>();
        repository.Agregar(Colaborador.Crear("Eva", NuevoEmail(), "ES").Value);

        // Act
        var guardar = () => repository.GuardarAsync(new CancellationToken(canceled: true));

        // Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(guardar);
    }

    [Fact]
    public async Task El_documento_OpenAPI_publica_las_cinco_operaciones_de_colaboradores()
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
            ["delete /api/colaboradores/{id}", "get /api/colaboradores", "get /api/colaboradores/{id}",
             "post /api/colaboradores", "put /api/colaboradores/{id}"],
            operaciones);
    }
}
