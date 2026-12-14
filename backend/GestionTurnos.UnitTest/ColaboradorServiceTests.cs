using GestionTurnos.Aplicacion;
using GestionTurnos.Dominio;
using GestionTurnos.Dominio.Entities;
using GestionTurnos.Dominio.Errors;

namespace GestionTurnos.UnitTest;

public class ColaboradorServiceTests
{
    private readonly Colaborador _ana = Colaborador.Crear("Ana", "ana@ejemplo.com", "ES").Value;
    private readonly ColaboradoresGuardados _colaboradores;
    private readonly ColaboradorService _servicio;

    public ColaboradorServiceTests()
    {
        _colaboradores = new ColaboradoresGuardados(_ana);
        _servicio = new ColaboradorService(_colaboradores);
    }

    [Fact]
    public async Task Un_alta_valida_queda_guardada_y_se_puede_consultar()
    {
        // Arrange
        const string email = "eva@ejemplo.com";

        // Act
        var alta = await _servicio.CrearAsync("Eva", email, "PT", CancellationToken.None);

        // Assert
        Assert.Same(alta.Value, await _servicio.BuscarAsync(alta.Value.Id, CancellationToken.None));
        Assert.Contains(alta.Value, await _servicio.ListarAsync(CancellationToken.None));
    }

    [Theory]
    [InlineData("", "eva@ejemplo.com", ErrorType.Validation)]
    [InlineData("Eva", "ANA@ejemplo.com", ErrorType.Conflict)]
    public async Task Un_alta_que_incumple_una_regla_no_guarda_nada(string nombre, string email, ErrorType motivo)
    {
        // Arrange
        var antes = _colaboradores.Todos.Count;

        // Act
        var alta = await _servicio.CrearAsync(nombre, email, "ES", CancellationToken.None);

        // Assert
        Assert.Equal(motivo, alta.Error?.Type);
        Assert.Equal(antes, _colaboradores.Todos.Count);
    }

    [Fact]
    public async Task Modificar_un_colaborador_cambia_sus_datos()
    {
        // Arrange
        const string nombre = "Ana Maria";

        // Act
        var cambios = await _servicio.ModificarAsync(_ana.Id, nombre, _ana.Email, "PT", CancellationToken.None);

        // Assert
        Assert.True(cambios.IsSuccess);
        Assert.Equal((nombre, "PT"), (_ana.Nombre, _ana.Pais.Codigo));
    }

    [Fact]
    public async Task No_se_modifica_un_colaborador_que_no_existe()
    {
        // Arrange
        var id = Guid.NewGuid();

        // Act
        var cambios = await _servicio.ModificarAsync(id, "Eva", "eva@ejemplo.com", "ES", CancellationToken.None);

        // Assert
        Assert.Equal(ColaboradorErrors.NoExiste, cambios.Error);
    }

    [Fact]
    public async Task No_se_modifica_con_datos_no_validos()
    {
        // Arrange
        const string email = "no-es-un-email";

        // Act
        var cambios = await _servicio.ModificarAsync(_ana.Id, "Ana", email, "ES", CancellationToken.None);

        // Assert
        Assert.Equal(ErrorType.Validation, cambios.Error?.Type);
        Assert.Equal("ana@ejemplo.com", _ana.Email);
    }

    [Fact]
    public async Task No_se_puede_tomar_el_email_de_otro_colaborador()
    {
        // Arrange
        _colaboradores.Agregar(Colaborador.Crear("Eva", "eva@ejemplo.com", "ES").Value);

        // Act
        var cambios = await _servicio.ModificarAsync(_ana.Id, "Ana", "eva@ejemplo.com", "ES", CancellationToken.None);

        // Assert
        Assert.Equal(ColaboradorErrors.EmailDuplicado("eva@ejemplo.com"), cambios.Error);
    }

    [Fact]
    public async Task Borrar_un_colaborador_sin_turnos_lo_elimina()
    {
        // Arrange
        var id = _ana.Id;

        // Act
        var baja = await _servicio.BorrarAsync(id, CancellationToken.None);

        // Assert
        Assert.True(baja.IsSuccess);
        Assert.Empty(_colaboradores.Todos);
    }

    [Fact]
    public async Task No_se_borra_un_colaborador_con_turnos()
    {
        // Arrange
        _colaboradores.ConTurnos.Add(_ana.Id);

        // Act
        var baja = await _servicio.BorrarAsync(_ana.Id, CancellationToken.None);

        // Assert
        Assert.Equal(ColaboradorErrors.ConTurnos, baja.Error);
        Assert.Contains(_ana, _colaboradores.Todos);
    }

    [Fact]
    public async Task No_se_borra_un_colaborador_que_no_existe()
    {
        // Arrange
        var id = Guid.NewGuid();

        // Act
        var baja = await _servicio.BorrarAsync(id, CancellationToken.None);

        // Assert
        Assert.Equal(ColaboradorErrors.NoExiste, baja.Error);
    }
}
