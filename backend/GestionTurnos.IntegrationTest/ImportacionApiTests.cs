using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ClosedXML.Excel;
using GestionTurnos.Aplicacion;
using GestionTurnos.Dominio.Entities;
using GestionTurnos.Dominio.Errors;
using GestionTurnos.Dominio.Interfaces.Repositories;
using GestionTurnos.WebApi;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace GestionTurnos.IntegrationTest;

public class ImportacionApiTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private const string Ruta = "/api/turnos/importacion";
    private readonly HttpClient _cliente = api.CreateClient();

    private async Task<ColaboradorResponse> NuevoColaborador()
    {
        var respuesta = await _cliente.PostAsJsonAsync(
            "/api/colaboradores", new ColaboradorRequest("Ana", $"{Guid.NewGuid():N}@ejemplo.com", "ES"));
        respuesta.EnsureSuccessStatusCode();
        return (await respuesta.Content.ReadFromJsonAsync<ColaboradorResponse>())!;
    }

    private static byte[] Excel(params (string Email, string Inicio, string Fin)[] filas)
    {
        using var libro = new XLWorkbook();
        var hoja = libro.AddWorksheet("Turnos");
        hoja.Cell(1, 1).InsertData(new[] { new[] { "Email", "Fecha", "HoraInicio", "HoraFin" } });
        for (var i = 0; i < filas.Length; i++)
            hoja.Cell(i + 2, 1).InsertData(
                new[] { new[] { filas[i].Email, "2026-12-15", filas[i].Inicio, filas[i].Fin } });

        using var archivo = new MemoryStream();
        libro.SaveAs(archivo);
        return archivo.ToArray();
    }

    private Task<HttpResponseMessage> Subir(byte[] contenido, string campo = "archivo") =>
        _cliente.PostAsync(Ruta, new MultipartFormDataContent
        {
            { new ByteArrayContent(contenido), campo, "turnos.xlsx" }
        });

    private async Task<InformeDeImportacion> Importar(byte[] contenido)
    {
        var respuesta = await Subir(contenido);
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        return (await respuesta.Content.ReadFromJsonAsync<InformeDeImportacion>())!;
    }

    private async Task<List<TurnoResponse>> TurnosDe(Guid colaboradorId) =>
        (await _cliente.GetFromJsonAsync<List<TurnoResponse>>("/api/turnos"))!
            .Where(t => t.ColaboradorId == colaboradorId).ToList();

    private static async Task ComprobarProblema(HttpResponseMessage respuesta, string detalle)
    {
        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);
        var problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(("Datos no válidos", detalle), (problema!.Title, problema.Detail));
    }

    [Fact]
    public async Task Importar_guarda_las_filas_validas_e_informa_de_las_fallidas()
    {
        // Arrange
        var ana = await NuevoColaborador();
        var archivo = Excel(
            (ana.Email.ToUpperInvariant(), "09:00", "14:00"),
            (ana.Email, "13:00", "15:00"),
            ("nadie@ejemplo.com", "09:00", "14:00"),
            (ana.Email, "14:00", "18:00"));

        // Act
        var informe = await Importar(archivo);

        // Assert
        Assert.Equal([2, 5], informe.Importadas.Select(f => f.Fila));
        Assert.Equal(
            [new FilaFallida(3, "El turno se solapa con otro turno del colaborador."),
             new FilaFallida(4, "No existe un colaborador con el email nadie@ejemplo.com.")],
            informe.Fallidas);
        Assert.Equal(informe.Importadas.Select(f => f.TurnoId), (await TurnosDe(ana.Id)).Select(t => t.Id));
    }

    [Fact]
    public async Task Repetir_un_archivo_no_duplica_turnos()
    {
        // Arrange
        var ana = await NuevoColaborador();
        var archivo = Excel((ana.Email, "09:00", "14:00"));
        await Importar(archivo);

        // Act
        var informe = await Importar(archivo);

        // Assert
        Assert.Empty(informe.Importadas);
        Assert.Single(await TurnosDe(ana.Id));
    }

    [Fact]
    public async Task Sin_archivo_devuelve_400()
    {
        // Arrange
        var contenido = Excel();

        // Act
        var respuesta = await Subir(contenido, campo: "otro");

        // Assert
        await ComprobarProblema(respuesta, "Hay que adjuntar un archivo .xlsx en el campo 'archivo'.");
    }

    [Fact]
    public async Task Un_archivo_demasiado_grande_devuelve_400()
    {
        // Arrange
        var contenido = new byte[ImportacionDeTurnos.MaximoDeBytes + 1];

        // Act
        var respuesta = await Subir(contenido);

        // Assert
        await ComprobarProblema(respuesta, "El archivo supera el tamaño máximo de 2 MB.");
    }

    [Fact]
    public async Task Un_archivo_que_no_es_xlsx_devuelve_400()
    {
        // Arrange
        var contenido = "Email;Fecha"u8.ToArray();

        // Act
        var respuesta = await Subir(contenido);

        // Assert
        await ComprobarProblema(respuesta, "El archivo no es un Excel (.xlsx) válido.");
    }

    [Fact]
    public async Task Las_filas_sin_email_o_con_un_dato_ilegible_figuran_como_fallidas()
    {
        // Arrange
        var ana = await NuevoColaborador();
        var archivo = Excel(("", "09:00", "14:00"), (ana.Email, "9 h", "14:00"));

        // Act
        var informe = await Importar(archivo);

        // Assert
        Assert.Equal(
            [new FilaFallida(2, "El email del colaborador es obligatorio."),
             new FilaFallida(3, "La hora de inicio no tiene un formato válido: usa HH:mm.")],
            informe.Fallidas);
    }

    [Fact]
    public async Task Un_archivo_con_demasiadas_filas_devuelve_400()
    {
        // Arrange
        var fila = ("ana@ejemplo.com", "09:00", "14:00");
        var contenido = Excel(Enumerable.Repeat(fila, ImportacionDeTurnos.MaximoDeFilas + 1).ToArray());

        // Act
        var respuesta = await Subir(contenido);

        // Assert
        await ComprobarProblema(respuesta, "El archivo supera el máximo de 10000 filas.");
    }

    [Fact]
    public async Task Tras_un_turno_rechazado_por_la_base_de_datos_se_guarda_el_siguiente()
    {
        // Arrange: el primero se guarda sin comprobar antes el solape, como dos altas simultáneas
        var ana = await NuevoColaborador();
        await Importar(Excel((ana.Email, "09:00", "14:00")));
        await using var scope = api.Services.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<ITurnoRepository>();
        Turno Nuevo(int desde, int hasta) => Turno.Crear(
            ana.Id, new DateOnly(2026, 12, 15), new TimeOnly(desde, 0), new TimeOnly(hasta, 0)).Value;
        repository.Agregar(Nuevo(13, 15));
        var rechazado = await repository.GuardarAsync(CancellationToken.None);

        // Act
        repository.Agregar(Nuevo(16, 18));
        var resultado = await repository.GuardarAsync(CancellationToken.None);

        // Assert
        Assert.Equal(TurnoErrors.Solape, rechazado.Error);
        Assert.True(resultado.IsSuccess);
        Assert.Equal(2, (await TurnosDe(ana.Id)).Count);
    }

    [Fact]
    public async Task El_documento_OpenAPI_publica_la_importacion()
    {
        // Arrange
        const string documento = "/openapi/v1.json";

        // Act
        var openApi = await _cliente.GetFromJsonAsync<JsonElement>(documento);

        // Assert
        Assert.True(openApi.GetProperty("paths").GetProperty(Ruta).TryGetProperty("post", out _));
    }
}
