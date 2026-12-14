using GestionTurnos.Aplicacion;
using GestionTurnos.Dominio;
using GestionTurnos.Dominio.Entities;
using GestionTurnos.Dominio.Interfaces.Repositories;
using GestionTurnos.Dominio.ValueObjects;

namespace GestionTurnos.UnitTest;

/// <summary>Dos peticiones simultáneas superan la comprobación previa y la regla se decide al guardar.</summary>
public class ReglasAlGuardarTests
{
    private static readonly DateOnly Dia = new(2026, 12, 15);
    private static readonly Error Rechazo = new(ErrorType.Conflict, "Rechazado al guardar.");
    private readonly Colaborador _ana = Colaborador.Crear("Ana", "ana@ejemplo.com", "ES").Value;

    [Fact]
    public async Task El_alta_de_un_colaborador_rechazada_al_guardar_devuelve_la_regla_incumplida()
    {
        // Arrange
        var servicio = new ColaboradorService(new ColaboradoresQueRechazan(_ana));

        // Act
        var alta = await servicio.CrearAsync("Eva", "eva@ejemplo.com", "ES", CancellationToken.None);

        // Assert
        Assert.Equal(Rechazo, alta.Error);
    }

    [Fact]
    public async Task El_cambio_de_un_colaborador_rechazado_al_guardar_devuelve_la_regla_incumplida()
    {
        // Arrange
        var servicio = new ColaboradorService(new ColaboradoresQueRechazan(_ana));

        // Act
        var cambios = await servicio.ModificarAsync(
            _ana.Id, "Ana", "otro@ejemplo.com", "ES", CancellationToken.None);

        // Assert
        Assert.Equal(Rechazo, cambios.Error);
    }

    [Fact]
    public async Task El_cambio_de_un_turno_rechazado_al_guardar_devuelve_la_regla_incumplida()
    {
        // Arrange
        var turno = Turno.Crear(_ana.Id, Dia, new TimeOnly(9, 0), new TimeOnly(14, 0)).Value;
        var servicio = new TurnoService(new TurnosQueRechazan(turno), new ColaboradoresQueRechazan(_ana));

        // Act
        var cambios = await servicio.ModificarAsync(
            turno.Id, _ana.Id, Dia, new TimeOnly(10, 0), new TimeOnly(15, 0), CancellationToken.None);

        // Assert
        Assert.Equal(Rechazo, cambios.Error);
    }

    [Fact]
    public async Task El_alta_de_un_turno_rechazada_al_guardar_devuelve_la_regla_incumplida()
    {
        // Arrange
        var turno = Turno.Crear(_ana.Id, Dia, new TimeOnly(9, 0), new TimeOnly(14, 0)).Value;
        var servicio = new TurnoService(new TurnosQueRechazan(turno), new ColaboradoresQueRechazan(_ana));

        // Act
        var alta = await servicio.CrearAsync(
            _ana.Id, Dia, new TimeOnly(15, 0), new TimeOnly(18, 0), CancellationToken.None);

        // Assert
        Assert.Equal(Rechazo, alta.Error);
    }

    private sealed class ColaboradoresQueRechazan(Colaborador existente) : IColaboradorRepository
    {
        public Task<Colaborador?> BuscarAsync(Guid id, CancellationToken ct) =>
            Task.FromResult<Colaborador?>(existente);
        public Task<bool> ExisteEmailAsync(string email, Guid idExcluido, CancellationToken ct) =>
            Task.FromResult(false);
        public void Agregar(Colaborador colaborador) { }
        public Task<Result> GuardarAsync(CancellationToken ct) => Task.FromResult<Result>(Rechazo);

        // Las pruebas no usan el resto
        public Task<IReadOnlyList<Colaborador>> ListarAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<Colaborador?> BuscarPorEmailAsync(string email, CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> TieneTurnosAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
        public void Borrar(Colaborador colaborador) => throw new NotSupportedException();
    }

    private sealed class TurnosQueRechazan(Turno existente) : ITurnoRepository
    {
        public Task<Turno?> BuscarAsync(Guid id, CancellationToken ct) => Task.FromResult<Turno?>(existente);
        public Task<IReadOnlyList<Turno>> ListarCercanosAsync(Turno turno, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Turno>>([]);
        public Task<Result> GuardarAsync(CancellationToken ct) => Task.FromResult<Result>(Rechazo);

        // Las pruebas no usan el resto
        public Task<IReadOnlyList<Turno>> ListarAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Turno>> ListarCandidatosAsync(RangoDeFechas rango, CancellationToken ct) => throw new NotSupportedException();
        public void Agregar(Turno turno) { }
        public void Borrar(Turno turno) => throw new NotSupportedException();
    }
}
