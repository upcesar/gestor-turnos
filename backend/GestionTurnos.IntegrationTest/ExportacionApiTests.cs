using System.Net;
using System.Net.Http.Json;
using ClosedXML.Excel;
using GestionTurnos.WebApi;
using Microsoft.AspNetCore.Mvc;

namespace GestionTurnos.IntegrationTest;

public class ExportacionApiTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private const string Ruta = "/api/turnos/exportacion";
    private readonly HttpClient _cliente = api.CreateClient();

    private async Task<ColaboradorResponse> NuevoColaborador()
    {
        var respuesta = await _cliente.PostAsJsonAsync(
            "/api/colaboradores", new ColaboradorRequest("Ana", $"{Guid.NewGuid():N}@ejemplo.com", "ES"));
        respuesta.EnsureSuccessStatusCode();
        return (await respuesta.Content.ReadFromJsonAsync<ColaboradorResponse>())!;
    }

    private async Task CrearTurno(Guid colaboradorId, string fecha, string inicio, string fin)
    {
        var respuesta = await _cliente.PostAsJsonAsync(
            "/api/turnos", new { colaboradorId, fecha, horaInicio = inicio, horaFin = fin });
        respuesta.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Exportar_descarga_los_turnos_del_rango_ordenados_por_inicio()
    {
        // Arrange: cada prueba usa sus propias fechas, porque la exportación es de todos los colaboradores
        var ana = await NuevoColaborador();
        await CrearTurno(ana.Id, "2027-03-12", "22:00", "06:00");
        await CrearTurno(ana.Id, "2027-03-09", "22:00", "06:00");
        await CrearTurno(ana.Id, "2027-03-09", "09:00", "14:00");
        await CrearTurno(ana.Id, "2027-03-13", "09:00", "14:00");

        // Act
        var respuesta = await _cliente.GetAsync($"{Ruta}?desde=2027-03-10&hasta=2027-03-12");

        // Assert
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            respuesta.Content.Headers.ContentType?.MediaType);
        Assert.Equal("turnos_2027-03-10_2027-03-12.xlsx", respuesta.Content.Headers.ContentDisposition?.FileName);
        using var libro = new XLWorkbook(await respuesta.Content.ReadAsStreamAsync());
        var filas = libro.Worksheet(1).RowsUsed().Skip(1)
            .Select(f => (f.Cell(1).GetString(), DateOnly.FromDateTime(f.Cell(2).GetDateTime())));
        Assert.Equal([(ana.Email, new DateOnly(2027, 3, 9)), (ana.Email, new DateOnly(2027, 3, 12))], filas);
    }

    [Theory]
    [InlineData("?hasta=2027-03-12", "La fecha 'desde' es obligatoria.")]
    [InlineData("?desde=2027-03-10", "La fecha 'hasta' es obligatoria.")]
    [InlineData("?desde=2027-03-12&hasta=2027-03-10", "La fecha 'hasta' no puede ser anterior a la fecha 'desde'.")]
    public async Task Exportar_sin_un_rango_valido_devuelve_400(string parametros, string detalle)
    {
        // Arrange
        var ruta = Ruta + parametros;

        // Act
        var respuesta = await _cliente.GetAsync(ruta);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
        var problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(("Datos no válidos", detalle), (problema!.Title, problema.Detail));
    }
}
