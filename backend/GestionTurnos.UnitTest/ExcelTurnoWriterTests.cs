using ClosedXML.Excel;
using GestionTurnos.Aplicacion;
using GestionTurnos.Dominio.Interfaces.Files;
using GestionTurnos.Infra.Files.Excel;
using Microsoft.Extensions.Logging.Abstractions;

namespace GestionTurnos.UnitTest;

public class ExcelTurnoWriterTests
{
    private static FilaDeExportacion Fila(string email = "ana@ejemplo.com", int anio = 2026) =>
        new(email, new DateOnly(anio, 12, 15), new TimeOnly(22, 0), new TimeOnly(6, 0));

    private static IXLWorksheet Abrir(byte[] archivo) => new XLWorkbook(new MemoryStream(archivo)).Worksheet(1);

    private static List<FilaDeImportacion> Releer(byte[] archivo) =>
        new ExcelTurnoReader(NullLogger<ExcelTurnoReader>.Instance).Leer(new MemoryStream(archivo)).Value;

    [Fact]
    public void Una_exportacion_sin_turnos_solo_tiene_los_encabezados()
    {
        // Arrange
        var writer = new ExcelTurnoWriter();

        // Act
        var hoja = Abrir(writer.Escribir([]));

        // Assert
        Assert.Equal(["Email", "Fecha", "HoraInicio", "HoraFin"], hoja.Row(1).CellsUsed().Select(c => c.GetString()));
        Assert.Equal(1, hoja.LastRowUsed()!.RowNumber());
    }

    [Fact]
    public void La_fecha_y_las_horas_se_escriben_como_celdas_de_Excel()
    {
        // Arrange
        var writer = new ExcelTurnoWriter();

        // Act
        var hoja = Abrir(writer.Escribir([Fila()]));

        // Assert
        Assert.Equal(new DateTime(2026, 12, 15), hoja.Cell(2, 2).GetDateTime());
        Assert.NotEqual(XLDataType.Text, hoja.Cell(2, 3).DataType);
        Assert.NotEqual(XLDataType.Text, hoja.Cell(2, 4).DataType);
    }

    [Fact]
    public void Un_email_que_empieza_por_igual_se_escribe_como_texto()
    {
        // Arrange
        var writer = new ExcelTurnoWriter();

        // Act
        var celda = Abrir(writer.Escribir([Fila("=1+1@ejemplo.com")])).Cell(2, 1);

        // Assert
        Assert.False(celda.HasFormula);
        Assert.Equal("=1+1@ejemplo.com", celda.GetString());
    }

    [Theory]
    [InlineData(2026)]
    [InlineData(1899)] // Excel no tiene fechas tan antiguas
    public void Lo_exportado_se_puede_volver_a_leer(int anio)
    {
        // Arrange
        var fila = Fila(anio: anio);

        // Act
        var leida = Assert.Single(Releer(new ExcelTurnoWriter().Escribir([fila])));

        // Assert
        Assert.Equal(
            new FilaDeImportacion(2, fila.Email, fila.Fecha, fila.HoraInicio, fila.HoraFin), leida);
    }

    [Fact]
    public void Una_exportacion_del_maximo_de_filas_cabe_en_la_importacion()
    {
        // Arrange
        var filas = Enumerable.Range(0, ImportacionDeTurnos.MaximoDeFilas)
            .Select(i => Fila($"colaborador{i}@ejemplo.com")).ToList();

        // Act
        var archivo = new ExcelTurnoWriter().Escribir(filas);

        // Assert
        Assert.True(archivo.Length <= ImportacionDeTurnos.MaximoDeBytes, $"Pesa {archivo.Length} bytes.");
        Assert.Equal(filas.Count, Releer(archivo).Count);
    }
}
