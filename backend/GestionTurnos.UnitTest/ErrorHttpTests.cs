using System.Diagnostics;
using System.Text.Json;
using GestionTurnos.Dominio;
using GestionTurnos.WebApi;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.DependencyInjection;

namespace GestionTurnos.UnitTest;

public class ErrorHttpTests
{
    [Theory]
    [InlineData(ErrorType.Validation, null, 400, "Datos no válidos")]
    [InlineData(ErrorType.Conflict, null, 409, "Email ya en uso")]
    [InlineData(ErrorType.NotFound, null, 404, "No encontrado")]
    [InlineData(ErrorType.Conflict, "Turno solapado", 409, "Turno solapado")]
    public void Cada_regla_incumplida_se_traduce_a_su_estado_y_titulo(
        ErrorType tipo, string? tituloPropio, int estado, string titulo)
    {
        // Arrange
        var controlador = new Controlador { ProblemDetailsFactory = new FabricaDeProblemas() };
        var error = new Error(tipo, "El motivo.", tituloPropio);

        // Act
        var respuesta = controlador.Problema(error);

        // Assert
        var problema = Assert.IsType<ProblemDetails>(respuesta.Value);
        Assert.Equal((estado, "application/problem+json"), (respuesta.StatusCode, respuesta.ContentType));
        Assert.Equal((titulo, "El motivo."), (problema.Title, problema.Detail));
    }

    [Fact]
    public void Un_tipo_de_error_sin_traduccion_HTTP_falla_en_lugar_de_inventar_una_respuesta()
    {
        // Arrange
        var controlador = new Controlador();
        var error = new Error((ErrorType)99, "Tipo nuevo.");

        // Act
        Action traducir = () => controlador.Problema(error);

        // Assert
        Assert.Throws<UnreachableException>(traducir);
    }

    [Theory]
    [InlineData("$.fecha", "application/json", "La fecha debe tener el formato aaaa-MM-dd.")]
    [InlineData("desde", null, "La fecha 'desde' debe tener el formato aaaa-MM-dd.")]
    [InlineData("$", "application/json", "El cuerpo de la petición falta o no es un JSON válido.")]
    [InlineData("", "multipart/form-data; boundary=corte", "No se pudo leer el formulario adjunto.")]
    public void Un_dato_ilegible_se_explica_nombrando_lo_que_no_se_pudo_leer(
        string clave, string? tipoDeContenido, string mensaje)
    {
        // Arrange
        var contexto = Peticion(tipoDeContenido);
        contexto.ModelState.AddModelError(clave, "Mensaje interno en inglés.");

        // Act
        var respuesta = ErrorHttp.DatoIlegible(contexto);

        // Assert
        ComprobarDatoIlegible(respuesta, mensaje);
    }

    [Fact]
    public void Un_JSON_cortado_en_un_campo_no_se_explica_como_un_formato_incorrecto()
    {
        // Arrange: el lector deja la excepción de sintaxis dentro de la que lleva la ruta del campo
        var contexto = Peticion("application/json");
        contexto.ModelState.TryAddModelException("$.fecha", new JsonException("Sintaxis.", new JsonException()));

        // Act
        var respuesta = ErrorHttp.DatoIlegible(contexto);

        // Assert
        ComprobarDatoIlegible(respuesta, "El cuerpo de la petición falta o no es un JSON válido.");
    }

    [Fact]
    public void Un_campo_que_se_leyo_bien_no_se_culpa()
    {
        // Arrange
        var contexto = Peticion(null);
        contexto.ModelState.SetModelValue("desde", "2027-03-10", "2027-03-10");
        contexto.ModelState.AddModelError("hasta", "Mensaje interno en inglés.");

        // Act
        var respuesta = ErrorHttp.DatoIlegible(contexto);

        // Assert
        ComprobarDatoIlegible(respuesta, "La fecha 'hasta' debe tener el formato aaaa-MM-dd.");
    }

    private static ActionContext Peticion(string? tipoDeContenido)
    {
        var servicios = new ServiceCollection()
            .AddSingleton<ProblemDetailsFactory, FabricaDeProblemas>()
            .BuildServiceProvider();
        var contexto = new DefaultHttpContext { RequestServices = servicios };
        contexto.Request.ContentType = tipoDeContenido;

        return new ActionContext { HttpContext = contexto };
    }

    private static void ComprobarDatoIlegible(IActionResult respuesta, string mensaje)
    {
        var json = Assert.IsType<JsonResult>(respuesta);
        var problema = Assert.IsType<ProblemDetails>(json.Value);
        Assert.Equal((400, "application/problem+json"), (json.StatusCode, json.ContentType));
        Assert.Equal(("Datos no válidos", mensaje), (problema.Title, problema.Detail));
    }

    private sealed class Controlador : ControllerBase;

    private sealed class FabricaDeProblemas : ProblemDetailsFactory
    {
        public override ProblemDetails CreateProblemDetails(
            HttpContext httpContext, int? statusCode = null, string? title = null, string? type = null,
            string? detail = null, string? instance = null) =>
            new() { Status = statusCode, Title = title, Detail = detail };

        // ErrorHttp no lo usa
        public override ValidationProblemDetails CreateValidationProblemDetails(
            HttpContext httpContext, ModelStateDictionary modelStateDictionary, int? statusCode = null,
            string? title = null, string? type = null, string? detail = null, string? instance = null) =>
            throw new NotSupportedException();
    }
}
