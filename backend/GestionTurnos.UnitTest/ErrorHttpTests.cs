using System.Diagnostics;
using GestionTurnos.Dominio;
using GestionTurnos.WebApi;
using Microsoft.AspNetCore.Mvc;

namespace GestionTurnos.UnitTest;

public class ErrorHttpTests
{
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
}
