using GestionTurnos.Dominio;
using GestionTurnos.Dominio.Entities;
using GestionTurnos.Dominio.ValueObjects;

namespace GestionTurnos.UnitTest;

public class RangoDeFechasTests
{
    private static readonly DateOnly Desde = new(2026, 12, 10);
    private static readonly DateOnly Hasta = new(2026, 12, 12);

    [Theory]
    [InlineData(null, "2026-12-12", "La fecha 'desde' es obligatoria.")]
    [InlineData("2026-12-10", null, "La fecha 'hasta' es obligatoria.")]
    [InlineData("2026-12-12", "2026-12-10", "La fecha 'hasta' no puede ser anterior a la fecha 'desde'.")]
    [InlineData("0001-01-01", "2026-12-12", "El rango de fechas no es válido.")]
    [InlineData("2026-12-10", "9999-12-31", "El rango de fechas no es válido.")]
    public void Un_rango_incompleto_o_desordenado_se_rechaza(string? desde, string? hasta, string motivo)
    {
        // Arrange
        DateOnly? inicial = desde is null ? null : DateOnly.Parse(desde);
        DateOnly? final = hasta is null ? null : DateOnly.Parse(hasta);

        // Act
        var resultado = RangoDeFechas.Crear(inicial, final);

        // Assert
        Assert.Equal((ErrorType.Validation, motivo), (resultado.Error!.Type, resultado.Error.Message));
    }

    [Theory]
    [InlineData("2026-12-10", "00:00", "08:00", true)] // primer día
    [InlineData("2026-12-12", "15:00", "23:00", true)] // último día
    [InlineData("2026-12-09", "22:00", "06:00", true)] // de noche, empieza el día anterior
    [InlineData("2026-12-12", "22:00", "06:00", true)] // de noche, termina el día siguiente
    [InlineData("2026-12-09", "16:00", "00:00", false)] // termina justo al empezar el rango
    [InlineData("2026-12-09", "09:00", "14:00", false)]
    [InlineData("2026-12-13", "00:00", "08:00", false)]
    public void El_rango_incluye_los_turnos_que_ocupan_alguna_hora_de_sus_fechas(
        string fecha, string inicio, string fin, bool incluido)
    {
        // Arrange
        var rango = RangoDeFechas.Crear(Desde, Hasta).Value;
        var turno = Turno.Crear(Guid.NewGuid(), DateOnly.Parse(fecha), TimeOnly.Parse(inicio), TimeOnly.Parse(fin)).Value;

        // Act
        var resultado = rango.Incluye(turno);

        // Assert
        Assert.Equal(incluido, resultado);
    }

    [Fact]
    public void Un_rango_puede_ser_de_un_solo_dia()
    {
        // Arrange
        var dia = Desde;

        // Act
        var resultado = RangoDeFechas.Crear(dia, dia);

        // Assert
        Assert.True(resultado.IsSuccess);
    }
}
