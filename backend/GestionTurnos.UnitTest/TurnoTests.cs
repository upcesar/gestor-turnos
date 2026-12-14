using GestionTurnos.Dominio;
using GestionTurnos.Dominio.Entities;

namespace GestionTurnos.UnitTest;

public class TurnoTests
{
    private static readonly Guid Ana = Guid.NewGuid();
    private static readonly DateOnly Dia = new(2026, 12, 15);

    private static TimeOnly Hora(string hora) => TimeOnly.Parse(hora);

    private static Turno UnTurno(string inicio, string fin, Guid? colaborador = null, int dias = 0) =>
        Turno.Crear(colaborador ?? Ana, Dia.AddDays(dias), Hora(inicio), Hora(fin)).Value;

    [Fact]
    public void Un_turno_guarda_su_colaborador_fecha_y_horas()
    {
        // Arrange
        var inicio = Hora("09:00");
        var fin = Hora("14:00");

        // Act
        var turno = Turno.Crear(Ana, Dia, inicio, fin).Value;

        // Assert
        Assert.Equal((Ana, Dia, inicio, fin), (turno.ColaboradorId, turno.Fecha, turno.HoraInicio, turno.HoraFin));
    }

    [Fact]
    public void Un_turno_de_noche_termina_al_dia_siguiente()
    {
        // Arrange
        var inicio = Hora("22:00");

        // Act
        var turno = Turno.Crear(Ana, Dia, inicio, Hora("06:00")).Value;

        // Assert
        Assert.Equal(Dia.ToDateTime(inicio), turno.Inicio);
        Assert.Equal(Dia.AddDays(1).ToDateTime(Hora("06:00")), turno.Fin);
    }

    [Theory]
    [InlineData(false, true, true, true, "El colaborador del turno es obligatorio.")]
    [InlineData(true, false, true, true, "La fecha del turno es obligatoria.")]
    [InlineData(true, true, false, true, "La hora de inicio del turno es obligatoria.")]
    [InlineData(true, true, true, false, "La hora de fin del turno es obligatoria.")]
    public void Un_turno_sin_algun_dato_se_rechaza(
        bool conColaborador, bool conFecha, bool conInicio, bool conFin, string motivo)
    {
        // Arrange
        var colaborador = conColaborador ? Ana : (Guid?)null;
        var fecha = conFecha ? Dia : (DateOnly?)null;
        var inicio = conInicio ? Hora("09:00") : (TimeOnly?)null;
        var fin = conFin ? Hora("14:00") : (TimeOnly?)null;

        // Act
        var resultado = Turno.Crear(colaborador, fecha, inicio, fin);

        // Assert
        Assert.Equal((ErrorType.Validation, motivo), (resultado.Error!.Type, resultado.Error.Message));
    }

    [Fact]
    public void Un_turno_que_empieza_y_termina_a_la_misma_hora_se_rechaza()
    {
        // Arrange
        var hora = Hora("09:00");

        // Act
        var resultado = Turno.Crear(Ana, Dia, hora, hora);

        // Assert
        Assert.Equal(ErrorType.Validation, resultado.Error?.Type);
    }

    [Theory]
    [InlineData(1, 1, 1)]
    [InlineData(9999, 12, 31)]
    public void Un_turno_en_una_fecha_fuera_del_calendario_admitido_se_rechaza(int anio, int mes, int dia)
    {
        // Arrange
        var fecha = new DateOnly(anio, mes, dia);

        // Act
        var resultado = Turno.Crear(Ana, fecha, Hora("22:00"), Hora("06:00"));

        // Assert
        Assert.Equal(ErrorType.Validation, resultado.Error?.Type);
    }

    [Theory]
    [InlineData("08:00", "10:00")] // solape al principio
    [InlineData("13:00", "15:00")] // solape al final
    [InlineData("10:00", "11:00")] // contenido
    [InlineData("08:00", "15:00")] // lo contiene
    [InlineData("09:00", "14:00")] // idéntico
    public void Dos_turnos_del_mismo_colaborador_que_comparten_tiempo_se_solapan(string inicio, string fin)
    {
        // Arrange
        var turno = UnTurno("09:00", "14:00");
        var otro = UnTurno(inicio, fin);

        // Act
        var solape = turno.SeSolapaCon(otro) && otro.SeSolapaCon(turno);

        // Assert
        Assert.True(solape);
    }

    [Theory]
    [InlineData("07:00", "09:00")]
    [InlineData("14:00", "18:00")]
    public void Dos_turnos_contiguos_no_se_solapan(string inicio, string fin)
    {
        // Arrange
        var turno = UnTurno("09:00", "14:00");
        var contiguo = UnTurno(inicio, fin);

        // Act
        var solape = turno.SeSolapaCon(contiguo) || contiguo.SeSolapaCon(turno);

        // Assert
        Assert.False(solape);
    }

    [Fact]
    public void Un_turno_de_noche_se_solapa_con_el_de_la_madrugada_siguiente()
    {
        // Arrange
        var noche = UnTurno("22:00", "06:00");
        var madrugada = UnTurno("05:00", "09:00", dias: 1);

        // Act
        var solape = noche.SeSolapaCon(madrugada);

        // Assert
        Assert.True(solape);
    }

    [Fact]
    public void Los_turnos_de_colaboradores_distintos_no_se_solapan()
    {
        // Arrange
        var turno = UnTurno("09:00", "14:00");
        var deOtro = UnTurno("09:00", "14:00", colaborador: Guid.NewGuid());

        // Act
        var solape = turno.SeSolapaCon(deOtro);

        // Assert
        Assert.False(solape);
    }

    [Fact]
    public void Una_modificacion_no_valida_deja_el_turno_como_estaba()
    {
        // Arrange
        var turno = UnTurno("09:00", "14:00");

        // Act
        var resultado = turno.Modificar(Guid.NewGuid(), Dia.AddDays(1), Hora("10:00"), Hora("10:00"));

        // Assert
        Assert.False(resultado.IsSuccess);
        Assert.Equal((Ana, Dia, Hora("09:00"), Hora("14:00")),
            (turno.ColaboradorId, turno.Fecha, turno.HoraInicio, turno.HoraFin));
    }
}
