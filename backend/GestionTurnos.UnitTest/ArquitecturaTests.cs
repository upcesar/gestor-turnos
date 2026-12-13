using GestionTurnos.Dominio;
using NetArchTest.Rules;

namespace GestionTurnos.UnitTest;

public class ArquitecturaTests
{
    private const string Dominio = "GestionTurnos.Dominio";
    private const string Aplicacion = "GestionTurnos.Aplicacion";
    private const string Infra = "GestionTurnos.Infra";
    private const string WebApi = "GestionTurnos.WebApi";

    [Theory]
    [InlineData(Dominio, new[] { Aplicacion, Infra, WebApi, "Microsoft.AspNetCore", "Microsoft.EntityFrameworkCore", "Microsoft.Extensions", "Npgsql" })]
    [InlineData(Aplicacion, new[] { Infra, WebApi, "Microsoft.AspNetCore", "Microsoft.EntityFrameworkCore", "Npgsql" })]
    [InlineData(Infra, new[] { WebApi })]
    // La raíz de composición (Program) no está en este espacio de nombres: es la única que usa Infra
    [InlineData(WebApi, new[] { Infra })]
    public void Las_dependencias_entre_capas_apuntan_hacia_el_dominio(string capa, string[] prohibidas)
    {
        // Arrange
        var tipos = Types.InAssembly(typeof(Colaborador).Assembly).That().ResideInNamespace(capa);

        // Act
        var resultado = tipos.ShouldNot().HaveDependencyOnAny(prohibidas).GetResult();

        // Assert
        Assert.NotEmpty(tipos.GetTypes());
        Assert.True(resultado.IsSuccessful,
            $"{capa} depende de lo que no debe: {string.Join(", ", resultado.FailingTypeNames ?? [])}");
    }
}
