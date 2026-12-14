using System.Diagnostics;
using System.Text.Json;
using GestionTurnos.Dominio;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace GestionTurnos.WebApi;

/// <summary>Traduce una regla incumplida o un dato ilegible a <see cref="ProblemDetails"/>.</summary>
public static class ErrorHttp
{
    private const string TituloDeValidacion = "Datos no válidos";

    // Por el nombre del campo en el cuerpo o en la consulta
    private static readonly Dictionary<string, string> Formatos = new(StringComparer.OrdinalIgnoreCase)
    {
        ["fecha"] = "La fecha debe tener el formato aaaa-MM-dd.",
        ["desde"] = "La fecha 'desde' debe tener el formato aaaa-MM-dd.",
        ["hasta"] = "La fecha 'hasta' debe tener el formato aaaa-MM-dd.",
        ["horaInicio"] = "La hora de inicio debe tener el formato HH:mm.",
        ["horaFin"] = "La hora de fin debe tener el formato HH:mm.",
        ["colaboradorId"] = "El identificador del colaborador debe ser un GUID.",
        ["nombre"] = "El campo 'nombre' debe ser un texto.",
        ["email"] = "El campo 'email' debe ser un texto.",
        ["pais"] = "El campo 'pais' debe ser un texto."
    };

    public static JsonResult Problema(this ControllerBase controller, Error error)
    {
        var (estado, titulo) = error.Type switch
        {
            ErrorType.Validation => (StatusCodes.Status400BadRequest, TituloDeValidacion),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, "Email ya en uso"),
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "No encontrado"),
            _ => throw new UnreachableException()
        };

        return Respuesta(
            controller.ProblemDetailsFactory, controller.HttpContext, estado, error.Title ?? titulo, error.Message);
    }

    /// <summary>Sustituye la respuesta automática, que sale en inglés y con nombres internos.</summary>
    public static IActionResult DatoIlegible(ActionContext contexto)
    {
        // Las claves del cuerpo llegan como «$.fecha» y las de la consulta, como «desde»
        var campo = contexto.ModelState
            .Where(entrada => entrada.Value!.Errors.Count > 0 && !entrada.Value.Errors.Any(EsJsonRoto))
            .Select(entrada => entrada.Key.TrimStart('$', '.'))
            .FirstOrDefault(Formatos.ContainsKey);

        var mensaje = campo is not null ? Formatos[campo]
            : contexto.HttpContext.Request.HasFormContentType ? "No se pudo leer el formulario adjunto."
            : "El cuerpo de la petición falta o no es un JSON válido.";

        var fabrica = contexto.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
        return Respuesta(
            fabrica, contexto.HttpContext, StatusCodes.Status400BadRequest, TituloDeValidacion, mensaje);
    }

    // Un error de sintaxis llega con la ruta del campo en el que se cortó la lectura, pero el dato no es el culpable
    private static bool EsJsonRoto(ModelError error) =>
        error.Exception is JsonException { InnerException: JsonException };

    private static JsonResult Respuesta(
        ProblemDetailsFactory fabrica, HttpContext contexto, int estado, string titulo, string detalle)
    {
        var problema = fabrica.CreateProblemDetails(contexto, estado, titulo, detail: detalle);

        // Con ObjectResult, el [Produces] del controlador cambiaría el tipo a application/json
        return new JsonResult(problema) { StatusCode = estado, ContentType = "application/problem+json" };
    }
}
