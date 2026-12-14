using GestionTurnos.Dominio;
using GestionTurnos.Dominio.Entities;

namespace GestionTurnos.UnitTest;

public class ColaboradorTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Un_colaborador_sin_nombre_se_rechaza(string nombre)
    {
        // Arrange
        const string email = "ana@ejemplo.com";

        // Act
        var resultado = Colaborador.Crear(nombre, email, "ES");

        // Assert
        Assert.Equal(ErrorType.Validation, resultado.Error?.Type);
        Assert.Contains("nombre", resultado.Error!.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ana")]
    [InlineData("ana@")]
    [InlineData("@ejemplo.com")]
    [InlineData("Ana <ana@ejemplo.com>")]
    public void Un_colaborador_con_email_no_valido_se_rechaza(string email)
    {
        // Arrange
        const string nombre = "Ana";

        // Act
        var resultado = Colaborador.Crear(nombre, email, "ES");

        // Assert
        Assert.Equal(ErrorType.Validation, resultado.Error?.Type);
        Assert.Contains("email", resultado.Error!.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("E")]
    [InlineData("ESP")]
    [InlineData("E1")]
    public void Un_pais_que_no_es_un_codigo_de_dos_letras_se_rechaza(string pais)
    {
        // Arrange
        const string email = "ana@ejemplo.com";

        // Act
        var resultado = Colaborador.Crear("Ana", email, pais);

        // Assert
        Assert.Equal(ErrorType.Validation, resultado.Error?.Type);
        Assert.Contains("país", resultado.Error!.Message);
    }

    [Fact]
    public void El_email_se_guarda_en_minusculas_y_el_pais_en_mayusculas()
    {
        // Arrange
        const string email = "  Ana.Ruiz@Ejemplo.COM ";

        // Act
        var colaborador = Colaborador.Crear(" Ana ", email, "es").Value;

        // Assert
        Assert.Equal("Ana", colaborador.Nombre);
        Assert.Equal("ana.ruiz@ejemplo.com", colaborador.Email);
        Assert.Equal("ES", colaborador.Pais.Codigo);
    }

    [Fact]
    public void Una_modificacion_no_valida_deja_al_colaborador_como_estaba()
    {
        // Arrange
        var colaborador = Colaborador.Crear("Ana", "ana@ejemplo.com", "ES").Value;

        // Act
        var resultado = colaborador.Modificar("Eva", "eva@ejemplo.com", "ESP");

        // Assert
        Assert.Equal(ErrorType.Validation, resultado.Error?.Type);
        Assert.Equal("Ana", colaborador.Nombre);
        Assert.Equal("ana@ejemplo.com", colaborador.Email);
    }

    [Fact]
    public void Un_alta_rechazada_no_entrega_ningun_colaborador()
    {
        // Arrange
        var resultado = Colaborador.Crear("", "ana@ejemplo.com", "ES");

        // Act
        Action leer = () => _ = resultado.Value;

        // Assert
        Assert.False(resultado.IsSuccess);
        Assert.Throws<InvalidOperationException>(leer);
    }
}
