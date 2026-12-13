using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GestionTurnos.Aplicacion;
using GestionTurnos.Dominio;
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
        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [Fact]
    public async Task Crear_sin_datos_validos_devuelve_400_con_el_motivo()
    {
        // Arrange
        var sinNombre = new { email = NuevoEmail(), pais = "ES" };

        // Act
        var respuesta = await _cliente.PostAsJsonAsync(Ruta, sinNombre);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("El nombre del colaborador es obligatorio.", problema!.Detail);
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
        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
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
        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Modificar_un_colaborador_que_no_existe_devuelve_404()
    {
        // Arrange
        var cambios = new ColaboradorRequest("Ana", NuevoEmail(), "ES");

        // Act
        var respuesta = await _cliente.PutAsJsonAsync($"{Ruta}/{Guid.NewGuid()}", cambios);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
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
        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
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
    public async Task Borrar_un_colaborador_que_no_existe_devuelve_404()
    {
        // Arrange
        var ruta = $"{Ruta}/{Guid.NewGuid()}";

        // Act
        var respuesta = await _cliente.DeleteAsync(ruta);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [Fact]
    public async Task El_indice_unico_rechaza_un_email_repetido_que_supero_la_comprobacion_previa()
    {
        // Arrange: dos altas simultáneas, simuladas guardando sin consultar antes el email
        var email = NuevoEmail();
        await CrearColaborador(email);
        await using var scope = api.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IColaboradorRepository>();
        repository.Agregar(new Colaborador("Eva", email, "ES"));

        // Act
        var guardar = () => repository.GuardarAsync(CancellationToken.None);

        // Assert: la excepción que la API traduce a 409
        var error = await Assert.ThrowsAsync<EmailDuplicadoException>(guardar);
        Assert.Contains(email, error.Message);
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
            .SelectMany(ruta => ruta.Value.EnumerateObject().Select(metodo => $"{metodo.Name} {ruta.Name}"))
            .Order();
        Assert.Equal(
            ["delete /api/colaboradores/{id}", "get /api/colaboradores", "get /api/colaboradores/{id}",
             "post /api/colaboradores", "put /api/colaboradores/{id}"],
            operaciones);
    }
}
