using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace GestionTurnos.IntegrationTest;

public class DatosIlegiblesApiTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private const string CuerpoIlegible = "El cuerpo de la petición falta o no es un JSON válido.";
    private readonly HttpClient _cliente = api.CreateClient();

    private static async Task ComprobarDatoIlegible(HttpResponseMessage respuesta, string detalle)
    {
        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
        var problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(("Datos no válidos", detalle), (problema!.Title, problema.Detail));

        // Ni nombres internos ni los mensajes en inglés de la validación automática
        var texto = await respuesta.Content.ReadAsStringAsync();
        Assert.DoesNotContain("GestionTurnos", texto);
        Assert.DoesNotContain("\"errors\"", texto);
    }

    [Theory]
    [InlineData("""{"fecha":"25/12/2026"}""", "La fecha debe tener el formato aaaa-MM-dd.")]
    [InlineData("""{"horaInicio":"9h"}""", "La hora de inicio debe tener el formato HH:mm.")]
    [InlineData("""{"horaFin":"24:00"}""", "La hora de fin debe tener el formato HH:mm.")]
    [InlineData("""{"colaboradorId":"ana"}""", "El identificador del colaborador debe ser un GUID.")]
    [InlineData("""{"fecha":""", CuerpoIlegible)]
    [InlineData("[]", CuerpoIlegible)]
    [InlineData("", CuerpoIlegible)]
    public async Task Un_turno_con_datos_ilegibles_devuelve_400_en_terminos_del_negocio(string cuerpo, string detalle)
    {
        // Arrange
        var peticion = new StringContent(cuerpo, Encoding.UTF8, "application/json");

        // Act
        var respuesta = await _cliente.PostAsync("/api/turnos", peticion);

        // Assert
        await ComprobarDatoIlegible(respuesta, detalle);
    }

    [Fact]
    public async Task Un_colaborador_con_un_dato_que_no_es_texto_devuelve_400()
    {
        // Arrange
        var peticion = new { nombre = 5, email = "ana@ejemplo.com", pais = "ES" };

        // Act
        var respuesta = await _cliente.PostAsJsonAsync("/api/colaboradores", peticion);

        // Assert
        await ComprobarDatoIlegible(respuesta, "El campo 'nombre' debe ser un texto.");
    }

    [Theory]
    [InlineData("desde=ayer&hasta=2027-03-12", "La fecha 'desde' debe tener el formato aaaa-MM-dd.")]
    [InlineData("desde=2027-03-10&hasta=31/03/2027", "La fecha 'hasta' debe tener el formato aaaa-MM-dd.")]
    public async Task Exportar_con_una_fecha_ilegible_devuelve_400(string parametros, string detalle)
    {
        // Arrange
        var ruta = $"/api/turnos/exportacion?{parametros}";

        // Act
        var respuesta = await _cliente.GetAsync(ruta);

        // Assert
        await ComprobarDatoIlegible(respuesta, detalle);
    }

    [Fact]
    public async Task Importar_un_formulario_ilegible_devuelve_400()
    {
        // Arrange
        var peticion = new ByteArrayContent("sin partes"u8.ToArray());
        peticion.Headers.ContentType = MediaTypeHeaderValue.Parse("multipart/form-data; boundary=corte");

        // Act
        var respuesta = await _cliente.PostAsync("/api/turnos/importacion", peticion);

        // Assert
        await ComprobarDatoIlegible(respuesta, "No se pudo leer el formulario adjunto.");
    }
}
