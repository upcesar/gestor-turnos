using GestionTurnos.Dominio;

namespace GestionTurnos.UnitTest;

public class ColaboradorTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Un_colaborador_sin_nombre_se_rechaza(string nombre)
    {
        // Arrange
        Action crear = () => _ = new Colaborador(nombre, "ana@ejemplo.com", "ES");

        // Act
        var error = Assert.Throws<DominioException>(crear);

        // Assert
        Assert.Contains("nombre", error.Message);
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
        Action crear = () => _ = new Colaborador("Ana", email, "ES");

        // Act
        var error = Assert.Throws<DominioException>(crear);

        // Assert
        Assert.Contains("email", error.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("E")]
    [InlineData("ESP")]
    [InlineData("E1")]
    public void Un_pais_que_no_es_un_codigo_de_dos_letras_se_rechaza(string pais)
    {
        // Arrange
        Action crear = () => _ = new Colaborador("Ana", "ana@ejemplo.com", pais);

        // Act
        var error = Assert.Throws<DominioException>(crear);

        // Assert
        Assert.Contains("país", error.Message);
    }

    [Fact]
    public void El_email_se_guarda_en_minusculas_y_el_pais_en_mayusculas()
    {
        // Arrange
        const string email = "  Ana.Ruiz@Ejemplo.COM ";

        // Act
        var colaborador = new Colaborador(" Ana ", email, "es");

        // Assert
        Assert.Equal("Ana", colaborador.Nombre);
        Assert.Equal("ana.ruiz@ejemplo.com", colaborador.Email);
        Assert.Equal("ES", colaborador.Pais.Codigo);
    }

    [Fact]
    public void Una_modificacion_no_valida_deja_al_colaborador_como_estaba()
    {
        // Arrange
        var colaborador = new Colaborador("Ana", "ana@ejemplo.com", "ES");

        // Act
        Action modificar = () => colaborador.Modificar("Eva", "eva@ejemplo.com", "ESP");

        // Assert
        Assert.Throws<DominioException>(modificar);
        Assert.Equal("Ana", colaborador.Nombre);
        Assert.Equal("ana@ejemplo.com", colaborador.Email);
    }
}
