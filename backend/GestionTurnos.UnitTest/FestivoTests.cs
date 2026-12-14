using GestionTurnos.Dominio.Entities;
using GestionTurnos.Dominio.ValueObjects;

namespace GestionTurnos.UnitTest;

public class FestivoTests
{
    private static readonly Festivo Navidad = new(new DateOnly(2026, 12, 25));

    [Theory]
    [InlineData("2026-12-25", "09:00", "14:00", true)]
    [InlineData("2026-12-24", "22:00", "06:00", true)]
    [InlineData("2026-12-25", "22:00", "06:00", true)]
    [InlineData("2026-12-24", "18:00", "00:00", false)]
    [InlineData("2026-12-24", "09:00", "14:00", false)]
    [InlineData("2026-12-26", "00:00", "08:00", false)]
    public void Un_turno_coincide_con_el_festivo_si_ocupa_alguna_hora_de_ese_dia(
        string fecha, string inicio, string fin, bool coincide)
    {
        // Arrange
        var turno = Turno.Crear(Guid.NewGuid(), DateOnly.Parse(fecha), TimeOnly.Parse(inicio), TimeOnly.Parse(fin)).Value;

        // Act
        var resultado = turno.CoincideCon(Navidad);

        // Assert
        Assert.Equal(coincide, resultado);
    }
}
