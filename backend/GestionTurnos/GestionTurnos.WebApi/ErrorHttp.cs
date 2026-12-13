using System.Diagnostics;
using GestionTurnos.Dominio;
using Microsoft.AspNetCore.Mvc;

namespace GestionTurnos.WebApi;

/// <summary>Traduce una regla incumplida a <see cref="ProblemDetails"/>.</summary>
public static class ErrorHttp
{
    public static JsonResult Problema(this ControllerBase controller, Error error)
    {
        var (estado, titulo) = error.Type switch
        {
            ErrorType.Validation => (StatusCodes.Status400BadRequest, "Datos no válidos"),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, "Email ya en uso"),
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "No encontrado"),
            _ => throw new UnreachableException()
        };

        var problema = controller.ProblemDetailsFactory.CreateProblemDetails(
            controller.HttpContext, estado, error.Title ?? titulo, detail: error.Message);

        // Con ObjectResult, el [Produces] del controlador cambiaría el tipo a application/json
        return new JsonResult(problema) { StatusCode = estado, ContentType = "application/problem+json" };
    }
}
