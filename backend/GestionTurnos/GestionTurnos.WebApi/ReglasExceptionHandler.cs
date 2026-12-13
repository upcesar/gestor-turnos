using GestionTurnos.Aplicacion;
using GestionTurnos.Dominio;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace GestionTurnos.WebApi;

/// <summary>Traduce las reglas incumplidas a <see cref="ProblemDetails"/>.</summary>
public class ReglasExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        (int Estado, string Titulo)? respuesta = exception switch
        {
            DominioException => (StatusCodes.Status400BadRequest, "Datos no válidos"),
            EmailDuplicadoException => (StatusCodes.Status409Conflict, "Email ya en uso"),
            _ => null
        };
        if (respuesta is not { } error) return false;

        context.Response.StatusCode = error.Estado;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = error.Estado,
                Title = error.Titulo,
                Detail = exception.Message
            }
        });
    }
}
