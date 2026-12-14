using GestionTurnos.Aplicacion;
using GestionTurnos.Dominio;
using GestionTurnos.Dominio.Entities;
using GestionTurnos.Dominio.Interfaces.Files;

namespace GestionTurnos.UnitTest;

public class ExportacionDeTurnosTests
{
    private static readonly DateOnly Dia = new(2026, 12, 15);
    private readonly Colaborador _ana = Colaborador.Crear("Ana", "ana@ejemplo.com", "ES").Value;
    private readonly Colaborador _eva = Colaborador.Crear("Eva", "eva@ejemplo.com", "PT").Value;
    private readonly WriterQueRecuerda _writer = new();

    private Turno Turno(Colaborador colaborador, DateOnly fecha, int desde, int hasta) =>
        Dominio.Entities.Turno.Crear(colaborador.Id, fecha, new TimeOnly(desde, 0), new TimeOnly(hasta, 0)).Value;

    private ExportacionDeTurnos Exportacion(params Turno[] turnos) =>
        new(new TurnosGuardados(turnos), new ColaboradoresGuardados(_ana, _eva), _writer);

    [Fact]
    public async Task Se_exportan_los_turnos_del_rango_ordenados_por_inicio_y_email()
    {
        // Arrange: el de la víspera termina antes de que empiece el rango
        var exportacion = Exportacion(
            Turno(_eva, Dia, 9, 14), Turno(_ana, Dia, 9, 14), Turno(_ana, Dia, 6, 8),
            Turno(_ana, Dia.AddDays(-1), 9, 14));

        // Act
        var archivo = await exportacion.ExportarAsync(Dia, Dia, CancellationToken.None);

        // Assert
        Assert.True(archivo.IsSuccess);
        Assert.Equal(
            [("ana@ejemplo.com", 6), ("ana@ejemplo.com", 9), ("eva@ejemplo.com", 9)],
            _writer.Filas!.Select(f => (f.Email, f.HoraInicio.Hour)));
    }

    [Fact]
    public async Task Un_rango_no_valido_no_genera_archivo()
    {
        // Arrange
        var exportacion = Exportacion();

        // Act
        var archivo = await exportacion.ExportarAsync(Dia, Dia.AddDays(-1), CancellationToken.None);

        // Assert
        Assert.Equal(ErrorType.Validation, archivo.Error?.Type);
        Assert.Null(_writer.Filas);
    }

    private sealed class WriterQueRecuerda : ITurnoWriter
    {
        public IReadOnlyList<FilaDeExportacion>? Filas { get; private set; }

        public byte[] Escribir(IReadOnlyList<FilaDeExportacion> filas)
        {
            Filas = filas;
            return [];
        }
    }
}
