using ClosedXML.Excel;
using GestionTurnos.Dominio;
using GestionTurnos.Dominio.Interfaces.Files;
using GestionTurnos.Infra.Files.Excel;
using Microsoft.Extensions.Logging;

namespace GestionTurnos.UnitTest;

public class ExcelTurnoReaderTests
{
    private static readonly object[] Encabezados = ["Email", "Fecha", "HoraInicio", "HoraFin"];
    private readonly LoggerDePrueba _logger = new();

    private Result<List<FilaDeImportacion>> Leer(params object?[][] filas)
    {
        using var libro = new XLWorkbook();
        var hoja = libro.AddWorksheet("Turnos");
        for (var f = 0; f < filas.Length; f++)
            for (var c = 0; c < filas[f].Length; c++)
                hoja.Cell(f + 1, c + 1).Value = XLCellValue.FromObject(filas[f][c]);

        var archivo = new MemoryStream();
        libro.SaveAs(archivo);
        archivo.Position = 0;
        return new ExcelTurnoReader(_logger).Leer(archivo);
    }

    private static FilaDeImportacion Esperada(int numero) =>
        new(numero, "ana@ejemplo.com", new DateOnly(2026, 12, 15), new TimeOnly(9, 0), new TimeOnly(14, 0));

    [Theory]
    [InlineData("2026-12-15")]
    [InlineData("15/12/2026")]
    public void Se_leen_la_fecha_y_las_horas_escritas_como_texto(string fecha)
    {
        // Arrange
        object?[] fila = ["ana@ejemplo.com", fecha, "09:00", "14:00"];

        // Act
        var filas = Leer(Encabezados, fila).Value;

        // Assert
        Assert.Equal(Esperada(2), Assert.Single(filas));
    }

    [Fact]
    public void Se_leen_las_celdas_de_fecha_y_hora_de_Excel()
    {
        // Arrange
        object?[] fila = ["ana@ejemplo.com", new DateTime(2026, 12, 15), TimeSpan.FromHours(9), TimeSpan.FromHours(14)];

        // Act
        var filas = Leer(Encabezados, fila).Value;

        // Assert
        Assert.Equal(Esperada(2), Assert.Single(filas));
    }

    [Fact]
    public void Las_columnas_se_reconocen_en_cualquier_orden_y_las_filas_vacias_se_ignoran()
    {
        // Arrange
        object?[] encabezados = ["horafin", "Notas", "EMAIL", "HoraInicio", "Fecha"];
        object?[] vacia = [null, "solo una nota"];
        object?[] fila = ["14:00", "x", "ana@ejemplo.com", "09:00", "2026-12-15"];

        // Act
        var filas = Leer(encabezados, vacia, fila).Value;

        // Assert
        Assert.Equal(Esperada(3), Assert.Single(filas));
    }

    [Theory]
    [InlineData("15-12-2026", "09:00", "14:00", "fecha")]
    [InlineData("2026-12-15", "9 h", "14:00", "hora de inicio")]
    [InlineData("2026-12-15", "09:00", "25:00", "hora de fin")]
    public void Un_valor_ilegible_hace_fallar_su_fila(string fecha, string inicio, string fin, string dato)
    {
        // Arrange
        object?[] fila = ["ana@ejemplo.com", fecha, inicio, fin];

        // Act
        var filas = Leer(Encabezados, fila).Value;

        // Assert
        Assert.StartsWith($"La {dato} no tiene un formato válido", Assert.Single(filas).Error!.Message);
    }

    [Fact]
    public void Un_dato_vacio_llega_sin_valor_para_que_lo_explique_el_dominio()
    {
        // Arrange
        object?[] fila = ["ana@ejemplo.com", null, "09:00", "14:00"];

        // Act
        var leida = Assert.Single(Leer(Encabezados, fila).Value);

        // Assert
        Assert.Null(leida.Fecha);
        Assert.Null(leida.Error);
    }

    [Fact]
    public void Un_archivo_sin_alguna_columna_se_rechaza_nombrandola()
    {
        // Arrange
        object?[] encabezados = ["Email", "Fecha"];

        // Act
        var resultado = Leer(encabezados);

        // Assert
        Assert.Equal("Faltan columnas en el archivo: HoraInicio, HoraFin.", resultado.Error?.Message);
    }

    [Fact]
    public void Un_archivo_que_no_es_xlsx_se_rechaza_y_queda_registrado()
    {
        // Arrange
        var archivo = new MemoryStream("Email;Fecha"u8.ToArray());

        // Act
        var resultado = new ExcelTurnoReader(_logger).Leer(archivo);

        // Assert
        Assert.Equal(ErrorType.Validation, resultado.Error?.Type);
        Assert.NotNull(Assert.Single(_logger.Excepciones));
    }

    [Fact]
    public void Una_fila_sin_email_llega_sin_el_para_que_lo_explique_la_importacion()
    {
        // Arrange
        object?[] fila = [null, "2026-12-15", "09:00", "14:00"];

        // Act
        var leida = Assert.Single(Leer(Encabezados, fila).Value);

        // Assert
        Assert.Null(leida.Email);
        Assert.Null(leida.Error);
    }

    [Fact]
    public void Se_lee_la_hora_de_una_celda_con_fecha_y_hora()
    {
        // Arrange
        object?[] fila = ["ana@ejemplo.com", "2026-12-15",
            new DateTime(2026, 12, 15, 9, 0, 0), new DateTime(2026, 12, 15, 14, 0, 0)];

        // Act
        var filas = Leer(Encabezados, fila).Value;

        // Assert
        Assert.Equal(Esperada(2), Assert.Single(filas));
    }

    [Theory]
    [InlineData(25)]
    [InlineData(-1)]
    public void Una_duracion_que_no_es_una_hora_del_dia_hace_fallar_su_fila(int horas)
    {
        // Arrange
        object?[] fila = ["ana@ejemplo.com", "2026-12-15", TimeSpan.FromHours(horas), "14:00"];

        // Act
        var leida = Assert.Single(Leer(Encabezados, fila).Value);

        // Assert
        Assert.StartsWith("La hora de inicio no tiene un formato válido", leida.Error!.Message);
    }

    [Fact]
    public void De_una_formula_se_toma_el_resultado_guardado()
    {
        // Arrange
        using var libro = new XLWorkbook();
        var hoja = libro.AddWorksheet("Turnos");
        hoja.Cell("A1").InsertData(new[] { Encabezados });
        hoja.Cell("A2").FormulaA1 = "LOWER(\"ANA@EJEMPLO.COM\")";
        hoja.Cell("B2").Value = "2026-12-15";
        hoja.Cell("C2").Value = "09:00";
        hoja.Cell("D2").Value = "14:00";
        var archivo = new MemoryStream();
        libro.SaveAs(archivo, new SaveOptions { EvaluateFormulasBeforeSaving = true });
        archivo.Position = 0;

        // Act
        var filas = new ExcelTurnoReader(_logger).Leer(archivo).Value;

        // Assert
        Assert.Equal(Esperada(2), Assert.Single(filas));
    }

    private sealed class LoggerDePrueba : ILogger<ExcelTurnoReader>
    {
        public List<Exception?> Excepciones { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Excepciones.Add(exception);
    }
}
