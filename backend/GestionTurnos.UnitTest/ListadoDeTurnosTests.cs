using GestionTurnos.Aplicacion;
using GestionTurnos.Dominio;
using GestionTurnos.Dominio.Entities;
using GestionTurnos.Dominio.Interfaces.Apis;
using GestionTurnos.Dominio.Interfaces.Repositories;
using GestionTurnos.Dominio.ValueObjects;

namespace GestionTurnos.UnitTest;

public class ListadoDeTurnosTests
{
    private readonly Colaborador _ana = Colaborador.Crear("Ana", "ana@ejemplo.com", "ES").Value;

    /// <summary>Un turno de Nochevieja: ocupa dos años.</summary>
    private async Task<bool?> SenalDeNochevieja(Dictionary<int, IReadOnlyList<Festivo>?> porAnio)
    {
        var turno = Turno.Crear(_ana.Id, new DateOnly(2026, 12, 31), new TimeOnly(22, 0), new TimeOnly(6, 0)).Value;
        var listado = new ListadoDeTurnos(new Turnos(turno), new Colaboradores(_ana), new FestivosPorAnio(porAnio));
        return Assert.Single(await listado.ListarAsync(CancellationToken.None)).CoincideConFestivo;
    }

    [Fact]
    public async Task Un_festivo_conocido_basta_aunque_falte_el_otro_anio()
    {
        // Arrange
        var festivos = new Dictionary<int, IReadOnlyList<Festivo>?>
        {
            [2026] = null,
            [2027] = [new Festivo(new DateOnly(2027, 1, 1))]
        };

        // Act
        var senal = await SenalDeNochevieja(festivos);

        // Assert
        Assert.True(senal);
    }

    [Fact]
    public async Task Sin_los_festivos_de_algun_anio_no_se_puede_decir_que_no_coincide()
    {
        // Arrange
        var festivos = new Dictionary<int, IReadOnlyList<Festivo>?> { [2026] = [], [2027] = null };

        // Act
        var senal = await SenalDeNochevieja(festivos);

        // Assert
        Assert.Null(senal);
    }

    [Fact]
    public async Task De_un_turno_cuyo_colaborador_no_esta_no_se_sabe_si_coincide()
    {
        // Arrange: sin colaborador no hay país, así que no se consultan festivos
        var turno = Turno.Crear(_ana.Id, new DateOnly(2026, 12, 25), new TimeOnly(9, 0), new TimeOnly(14, 0)).Value;
        var listado = new ListadoDeTurnos(new Turnos(turno), new Colaboradores(), new FestivosPorAnio([]));

        // Act
        var listados = await listado.ListarAsync(CancellationToken.None);

        // Assert
        Assert.Null(Assert.Single(listados).CoincideConFestivo);
    }

    [Theory]
    [InlineData(25, true)]
    [InlineData(24, false)]
    public async Task Un_turno_coincide_solo_si_ocupa_un_festivo_de_su_pais(int dia, bool coincide)
    {
        // Arrange
        var turno = Turno.Crear(_ana.Id, new DateOnly(2026, 12, dia), new TimeOnly(9, 0), new TimeOnly(14, 0)).Value;
        var festivos = new FestivosPorAnio(new() { [2026] = [new Festivo(new DateOnly(2026, 12, 25))] });
        var listado = new ListadoDeTurnos(new Turnos(turno), new Colaboradores(_ana), festivos);

        // Act
        var listados = await listado.ListarAsync(CancellationToken.None);

        // Assert
        Assert.Equal(coincide, Assert.Single(listados).CoincideConFestivo);
    }

    private sealed class FestivosPorAnio(Dictionary<int, IReadOnlyList<Festivo>?> porAnio) : IFestivoClient
    {
        public Task<IReadOnlyList<Festivo>?> ObtenerAsync(Pais pais, int anio, CancellationToken ct) =>
            Task.FromResult(porAnio[anio]);
    }

    private sealed class Turnos(params Turno[] turnos) : ITurnoRepository
    {
        public Task<IReadOnlyList<Turno>> ListarAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Turno>>(turnos);

        // El listado no usa el resto
        public Task<Turno?> BuscarAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Turno>> ListarCercanosAsync(Turno turno, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Turno>> ListarCandidatosAsync(RangoDeFechas rango, CancellationToken ct) => throw new NotSupportedException();
        public void Agregar(Turno turno) => throw new NotSupportedException();
        public void Borrar(Turno turno) => throw new NotSupportedException();
        public Task<Result> GuardarAsync(CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class Colaboradores(params Colaborador[] colaboradores) : IColaboradorRepository
    {
        public Task<IReadOnlyList<Colaborador>> ListarAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Colaborador>>(colaboradores);

        // El listado no usa el resto
        public Task<Colaborador?> BuscarAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
        public Task<Colaborador?> BuscarPorEmailAsync(string email, CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> ExisteEmailAsync(string email, Guid idExcluido, CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> TieneTurnosAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
        public void Agregar(Colaborador colaborador) => throw new NotSupportedException();
        public void Borrar(Colaborador colaborador) => throw new NotSupportedException();
        public Task<Result> GuardarAsync(CancellationToken ct) => throw new NotSupportedException();
    }
}
