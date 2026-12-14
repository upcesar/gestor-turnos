using System.Diagnostics;
using GestionTurnos.Dominio;
using GestionTurnos.WebApi;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;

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
