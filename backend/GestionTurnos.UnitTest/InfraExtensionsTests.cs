using GestionTurnos.Infra;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GestionTurnos.UnitTest;

public class InfraExtensionsTests
{
    [Fact]
    public void Sin_cadena_de_conexion_el_acceso_a_datos_falla_nombrandola()
    {
        // Arrange
        using var proveedor = new ServiceCollection()
            .AddLogging()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddInfra()
            .BuildServiceProvider();
        using var scope = proveedor.CreateScope();

        // Act
        var fallo = Assert.Throws<InvalidOperationException>(
            () => scope.ServiceProvider.GetRequiredService<GestionTurnosDbContext>());

        // Assert
        Assert.Equal("Falta la cadena de conexión 'GestionTurnos'.", fallo.Message);
    }
}
