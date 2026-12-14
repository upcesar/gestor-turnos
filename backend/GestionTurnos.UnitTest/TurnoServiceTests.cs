using GestionTurnos.Aplicacion;
using GestionTurnos.Dominio;
using GestionTurnos.Dominio.Entities;
using GestionTurnos.Dominio.Errors;

namespace GestionTurnos.UnitTest;

public class TurnoServiceTests
{
    private static readonly DateOnly Dia = new(2026, 12, 15);
    private readonly Colaborador _ana = Colaborador.Crear("Ana", "ana@ejemplo.com", "ES").Value;
    private readonly TurnosGuardados _turnos;
    private readonly TurnoService _servicio;
    private readonly Turno _manana;

    public TurnoServiceTests()
    {
        _manana = Turno.Crear(_ana.Id, Dia, new TimeOnly(9, 0), new TimeOnly(14, 0)).Value;
        _turnos = new TurnosGuardados(_manana);
        _servicio = new TurnoService(_turnos, new ColaboradoresGuardados(_ana));
    }

    private Task<Result<Turno>> Crear(Guid colaborador, int desde, int hasta) =>
        _servicio.CrearAsync(colaborador, Dia, new TimeOnly(desde, 0), new TimeOnly(hasta, 0), CancellationToken.None);

    private Task<Result<Turno>> Modificar(Guid id, Guid colaborador, int desde, int hasta) =>
        _servicio.ModificarAsync(
            id, colaborador, Dia, new TimeOnly(desde, 0), new TimeOnly(hasta, 0), CancellationToken.None);

    [Fact]
    public async Task Un_turno_contiguo_queda_guardado_y_se_puede_consultar()
    {
        // Arrange
        var colaborador = _ana.Id;

        // Act
        var alta = await Crear(colaborador, 14, 18);

        // Assert
        Assert.Same(alta.Value, await _servicio.BuscarAsync(alta.Value.Id, CancellationToken.None));
    }

    [Fact]
    public async Task No_se_crea_un_turno_que_se_solapa()
    {
        // Arrange
        var colaborador = _ana.Id;

        // Act
        var alta = await Crear(colaborador, 13, 15);

        // Assert
        Assert.Equal(TurnoErrors.Solape, alta.Error);
        Assert.Single(_turnos.Todos);
    }

    [Fact]
    public async Task No_se_crea_un_turno_de_un_colaborador_que_no_existe()
    {
        // Arrange
        var desconocido = Guid.NewGuid();

        // Act
        var alta = await Crear(desconocido, 15, 18);

        // Assert
        Assert.Equal(TurnoErrors.ColaboradorNoExiste, alta.Error);
        Assert.Single(_turnos.Todos);
    }

    [Fact]
    public async Task No_se_crea_un_turno_con_datos_no_validos()
    {
        // Arrange
        var colaborador = _ana.Id;

        // Act
        var alta = await Crear(colaborador, 9, 9);

        // Assert
        Assert.Equal(ErrorType.Validation, alta.Error?.Type);
        Assert.Single(_turnos.Todos);
    }

    [Fact]
    public async Task Un_turno_no_se_solapa_consigo_mismo_al_modificarlo()
    {
        // Arrange
        var id = _manana.Id;

        // Act
        var cambios = await Modificar(id, _ana.Id, 10, 15);

        // Assert
        Assert.True(cambios.IsSuccess);
        Assert.Equal(new TimeOnly(10, 0), _manana.HoraInicio);
    }

    [Fact]
    public async Task No_se_modifica_un_turno_que_no_existe()
    {
        // Arrange
        var id = Guid.NewGuid();

        // Act
        var cambios = await Modificar(id, _ana.Id, 10, 15);

        // Assert
        Assert.Equal(TurnoErrors.NoExiste, cambios.Error);
    }

    [Fact]
    public async Task No_se_modifica_con_datos_no_validos()
    {
        // Arrange
        var id = _manana.Id;

        // Act
        var cambios = await Modificar(id, _ana.Id, 10, 10);

        // Assert
        Assert.Equal(ErrorType.Validation, cambios.Error?.Type);
        Assert.Equal(new TimeOnly(9, 0), _manana.HoraInicio);
    }

    [Fact]
    public async Task No_se_reasigna_a_un_colaborador_que_no_existe()
    {
        // Arrange
        var desconocido = Guid.NewGuid();

        // Act
        var cambios = await Modificar(_manana.Id, desconocido, 9, 14);

        // Assert
        Assert.Equal(TurnoErrors.ColaboradorNoExiste, cambios.Error);
    }

    [Fact]
    public async Task No_se_modifica_hasta_solaparse_con_otro()
    {
        // Arrange
        var tarde = (await Crear(_ana.Id, 15, 18)).Value;

        // Act
        var cambios = await Modificar(tarde.Id, _ana.Id, 13, 18);

        // Assert
        Assert.Equal(TurnoErrors.Solape, cambios.Error);
    }

    [Fact]
    public async Task Borrar_un_turno_lo_elimina()
    {
        // Arrange
        var id = _manana.Id;

        // Act
        var baja = await _servicio.BorrarAsync(id, CancellationToken.None);

        // Assert
        Assert.True(baja.IsSuccess);
        Assert.Empty(_turnos.Todos);
    }

    [Fact]
    public async Task No_se_borra_un_turno_que_no_existe()
    {
        // Arrange
        var id = Guid.NewGuid();

        // Act
        var baja = await _servicio.BorrarAsync(id, CancellationToken.None);

        // Assert
        Assert.Equal(TurnoErrors.NoExiste, baja.Error);
    }
}
