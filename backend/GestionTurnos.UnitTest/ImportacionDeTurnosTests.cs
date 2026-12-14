using GestionTurnos.Aplicacion;
using GestionTurnos.Dominio;
using GestionTurnos.Dominio.Entities;
using GestionTurnos.Dominio.Errors;
using GestionTurnos.Dominio.Interfaces.Files;
using GestionTurnos.Dominio.Interfaces.Repositories;
using GestionTurnos.Dominio.ValueObjects;

namespace GestionTurnos.UnitTest;

public class ImportacionDeTurnosTests
{
    private static readonly DateOnly Dia = new(2026, 12, 15);
    private readonly Colaborador _ana = Colaborador.Crear("Ana", "ana@ejemplo.com", "ES").Value;
    private readonly TurnosEnMemoria _turnos = new();

    private static FilaDeImportacion Fila(int numero, string? email, string inicio, string fin) =>
        new(numero, email, Dia, TimeOnly.Parse(inicio), TimeOnly.Parse(fin));

    private async Task<Result<InformeDeImportacion>> Importar(params FilaDeImportacion[] filas)
    {
        var colaboradores = new ColaboradoresEnMemoria(_ana);
        var importacion = new ImportacionDeTurnos(
            new ReaderFijo(filas), new TurnoService(_turnos, colaboradores), colaboradores);
        return await importacion.ImportarAsync(Stream.Null, CancellationToken.None);
    }

    [Fact]
    public async Task Las_filas_validas_se_importan_aunque_otras_fallen()
    {
        // Arrange
        var sinFecha = new FilaDeImportacion(3, _ana.Email, null, new TimeOnly(15, 0), new TimeOnly(16, 0));

        // Act
        var informe = (await Importar(Fila(2, _ana.Email, "09:00", "14:00"), sinFecha)).Value;

        // Assert
        Assert.Equal(2, Assert.Single(informe.Importadas).Fila);
        Assert.Equal(new FilaFallida(3, "La fecha del turno es obligatoria."), Assert.Single(informe.Fallidas));
        Assert.Single(_turnos.Guardados);
    }

    [Fact]
    public async Task De_dos_filas_que_se_solapan_entra_la_primera()
    {
        // Arrange
        var primera = Fila(2, _ana.Email, "22:00", "06:00");
        var segunda = Fila(3, _ana.Email, "23:00", "23:30");

        // Act
        var informe = (await Importar(primera, segunda)).Value;

        // Assert
        Assert.Equal(2, Assert.Single(informe.Importadas).Fila);
        Assert.Equal(3, Assert.Single(informe.Fallidas).Fila);
    }

    [Fact]
    public async Task Una_fila_que_se_solapa_con_un_turno_guardado_falla()
    {
        // Arrange
        _turnos.Guardados.Add(Turno.Crear(_ana.Id, Dia, new TimeOnly(9, 0), new TimeOnly(14, 0)).Value);

        // Act
        var informe = (await Importar(Fila(2, _ana.Email, "13:00", "15:00"))).Value;

        // Assert
        Assert.Equal(TurnoErrors.Solape.Message, Assert.Single(informe.Fallidas).Motivo);
    }

    [Fact]
    public async Task El_email_del_archivo_se_compara_sin_distinguir_mayusculas()
    {
        // Arrange
        var fila = Fila(2, " ANA@Ejemplo.com ", "09:00", "14:00");

        // Act
        var informe = (await Importar(fila)).Value;

        // Assert
        Assert.Single(informe.Importadas);
    }

    [Fact]
    public async Task Una_fila_con_un_dato_ilegible_falla_con_el_motivo_de_la_lectura()
    {
        // Arrange
        var motivo = new Error(ErrorType.Validation, "La fecha no tiene un formato válido.");
        var fila = new FilaDeImportacion(2, _ana.Email, null, new TimeOnly(9, 0), new TimeOnly(14, 0), motivo);

        // Act
        var informe = (await Importar(fila)).Value;

        // Assert
        Assert.Equal(new FilaFallida(2, motivo.Message), Assert.Single(informe.Fallidas));
    }

    [Theory]
    [InlineData(null, "El email del colaborador es obligatorio.")]
    [InlineData("eva@ejemplo.com", "No existe un colaborador con el email eva@ejemplo.com.")]
    public async Task Una_fila_sin_un_colaborador_conocido_falla(string? email, string motivo)
    {
        // Arrange
        var fila = Fila(2, email, "09:00", "14:00");

        // Act
        var informe = (await Importar(fila)).Value;

        // Assert
        Assert.Equal(motivo, Assert.Single(informe.Fallidas).Motivo);
    }

    [Fact]
    public async Task Un_archivo_con_demasiadas_filas_no_importa_ninguna()
    {
        // Arrange
        var filas = Enumerable.Range(2, ImportacionDeTurnos.MaximoDeFilas + 1)
            .Select(numero => Fila(numero, _ana.Email, "09:00", "14:00")).ToArray();

        // Act
        var resultado = await Importar(filas);

        // Assert
        Assert.Equal(ErrorType.Validation, resultado.Error?.Type);
        Assert.Empty(_turnos.Guardados);
    }

    [Theory]
    [InlineData(1001, true)]
    [InlineData(10_000, true)]
    [InlineData(10_001, false)]
    public async Task Se_admiten_hasta_10000_filas(int cuantas, bool admitido)
    {
        // Arrange
        var filas = Enumerable.Range(2, cuantas)
            .Select(numero => Fila(numero, _ana.Email, "09:00", "14:00")).ToArray();

        // Act
        var resultado = await Importar(filas);

        // Assert
        Assert.Equal(admitido, resultado.IsSuccess);
    }

    [Fact]
    public async Task Un_archivo_ilegible_se_rechaza_con_el_motivo_de_la_lectura()
    {
        // Arrange
        var motivo = new Error(ErrorType.Validation, "El archivo no es un Excel (.xlsx) válido.");
        var colaboradores = new ColaboradoresGuardados(_ana);
        var importacion = new ImportacionDeTurnos(
            new ReaderQueFalla(motivo), new TurnoService(_turnos, colaboradores), colaboradores);

        // Act
        var resultado = await importacion.ImportarAsync(Stream.Null, CancellationToken.None);

        // Assert
        Assert.Equal(motivo, resultado.Error);
    }

    private sealed class ReaderQueFalla(Error motivo) : ITurnoReader
    {
        public Result<List<FilaDeImportacion>> Leer(Stream archivo) => motivo;
    }

    private sealed class ReaderFijo(FilaDeImportacion[] filas) : ITurnoReader
    {
        public Result<List<FilaDeImportacion>> Leer(Stream archivo) => filas.ToList();
    }

    private sealed class TurnosEnMemoria : ITurnoRepository
    {
        public List<Turno> Guardados { get; } = [];
        private readonly List<Turno> _pendientes = [];

        public Task<IReadOnlyList<Turno>> ListarAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Turno>>(Guardados);
        public Task<Turno?> BuscarAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(Guardados.SingleOrDefault(t => t.Id == id));
        public Task<IReadOnlyList<Turno>> ListarCercanosAsync(Turno turno, CancellationToken ct) =>
            ListarAsync(ct);
        public Task<IReadOnlyList<Turno>> ListarCandidatosAsync(RangoDeFechas rango, CancellationToken ct) =>
            ListarAsync(ct);
        public void Agregar(Turno turno) => _pendientes.Add(turno);
        public void Borrar(Turno turno) => Guardados.Remove(turno);

        public Task<Result> GuardarAsync(CancellationToken ct)
        {
            Guardados.AddRange(_pendientes);
            _pendientes.Clear();
            return Task.FromResult(Result.Success());
        }
    }

    private sealed class ColaboradoresEnMemoria(params Colaborador[] colaboradores) : IColaboradorRepository
    {
        public Task<Colaborador?> BuscarAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(colaboradores.SingleOrDefault(c => c.Id == id));
        public Task<Colaborador?> BuscarPorEmailAsync(string email, CancellationToken ct) =>
            Task.FromResult(colaboradores.SingleOrDefault(c => c.Email == email));

        // La importación no usa el resto
        public Task<IReadOnlyList<Colaborador>> ListarAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> ExisteEmailAsync(string email, Guid idExcluido, CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> TieneTurnosAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
        public void Agregar(Colaborador colaborador) => throw new NotSupportedException();
        public void Borrar(Colaborador colaborador) => throw new NotSupportedException();
        public Task<Result> GuardarAsync(CancellationToken ct) => throw new NotSupportedException();
    }
}
