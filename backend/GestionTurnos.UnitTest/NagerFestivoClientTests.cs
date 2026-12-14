using System.Net;
using System.Text;
using GestionTurnos.Dominio.Interfaces.Apis;
using GestionTurnos.Dominio.ValueObjects;
using GestionTurnos.Infra;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GestionTurnos.UnitTest;

/// <summary>El cliente con su registro real (Polly incluido); solo la red está simulada.</summary>
public class NagerFestivoClientTests
{
    private const string Festivos = """
        [{"date":"2026-01-01","nationalHoliday":true,"holidayTypes":["Public"]},
         {"date":"2026-02-28","nationalHoliday":false,"holidayTypes":["Public"]},
         {"date":"2026-03-19","nationalHoliday":true,"holidayTypes":["Bank"]}]
        """;

    private static readonly Pais Espana = Pais.Crear("ES").Value;

    private static IFestivoClient Cliente(Red red, params (string Clave, string Valor)[] ajustes)
    {
        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(ajustes.ToDictionary(a => $"Festivos:{a.Clave}", a => (string?)a.Valor))
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuracion);
        services.AddInfra();
        services.ConfigureHttpClientDefaults(c => c.ConfigurePrimaryHttpMessageHandler(() => red));
        return services.BuildServiceProvider().GetRequiredService<IFestivoClient>();
    }

    private static Task<IReadOnlyList<Festivo>?> Consultar(IFestivoClient cliente, int anio = 2026) =>
        cliente.ObtenerAsync(Espana, anio, CancellationToken.None);

    [Fact]
    public async Task Solo_cuentan_los_festivos_nacionales_de_tipo_Public()
    {
        // Arrange
        var red = new Red(_ => Red.Responde(Festivos));

        // Act
        var festivos = await Consultar(Cliente(red));

        // Assert
        Assert.Equal([new Festivo(new DateOnly(2026, 1, 1))], festivos!);
        Assert.Equal("https://nagerholidays.com/api/v4/Holidays/ES/2026", Assert.Single(red.Llamadas));
    }

    [Fact]
    public async Task La_segunda_consulta_del_mismo_pais_y_anio_sale_de_la_cache()
    {
        // Arrange
        var red = new Red(_ => Red.Responde(Festivos));
        var cliente = Cliente(red);
        await Consultar(cliente);

        // Act
        var festivos = await Consultar(cliente);

        // Assert
        Assert.Single(festivos!);
        Assert.Single(red.Llamadas);
    }

    [Fact]
    public async Task Un_fallo_pasajero_se_recupera_al_reintentar()
    {
        // Arrange
        var red = new Red(llamada => llamada == 1
            ? Red.Responde("", HttpStatusCode.InternalServerError)
            : Red.Responde(Festivos));

        // Act
        var festivos = await Consultar(Cliente(red));

        // Assert
        Assert.Single(festivos!);
        Assert.Equal(2, red.Llamadas.Count);
    }

    [Theory]
    [InlineData("2")]
    [InlineData("4")]
    public async Task Tras_X_fallos_el_circuito_se_abre_y_no_se_vuelve_a_llamar(string intentos)
    {
        // Arrange
        var red = new Red(_ => Red.Responde("", HttpStatusCode.InternalServerError));
        var cliente = Cliente(red, ("IntentosAntesDeAbrir", intentos));

        // Act
        var primera = await Consultar(cliente);
        var segunda = await Consultar(cliente, 2027);

        // Assert
        Assert.Null(primera);
        Assert.Null(segunda);
        Assert.Equal(int.Parse(intentos), red.Llamadas.Count);
    }

    [Fact]
    public async Task Pasado_el_plazo_el_circuito_vuelve_a_probar()
    {
        // Arrange
        var caida = true;
        var red = new Red(_ => caida
            ? Red.Responde("", HttpStatusCode.ServiceUnavailable)
            : Red.Responde(Festivos));
        var cliente = Cliente(red, ("IntentosAntesDeAbrir", "2"), ("SegundosAbierto", "1"));
        await Consultar(cliente);
        caida = false;

        // Act
        await Task.Delay(TimeSpan.FromSeconds(1.2));
        var festivos = await Consultar(cliente);

        // Assert
        Assert.Single(festivos!);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, """{"title":"Unknown country code"}""")]
    [InlineData(HttpStatusCode.OK, "esto no es JSON")]
    [InlineData(HttpStatusCode.OK, """[{"date":"2026-01-01"}]""")]
    [InlineData(HttpStatusCode.OK, "null")]
    public async Task Un_pais_desconocido_o_una_respuesta_ilegible_no_se_reintentan(
        HttpStatusCode estado, string cuerpo)
    {
        // Arrange
        var red = new Red(_ => Red.Responde(cuerpo, estado));

        // Act
        var festivos = await Consultar(Cliente(red));

        // Assert
        Assert.Null(festivos);
        Assert.Single(red.Llamadas);
    }

    [Fact]
    public async Task Si_la_API_no_contesta_a_tiempo_no_se_sabe()
    {
        // Arrange
        var red = new Red(_ => Red.Responde(Festivos)) { Espera = TimeSpan.FromSeconds(30) };
        var cliente = Cliente(red, ("TiempoLimiteSegundos", "1"), ("IntentosAntesDeAbrir", "2"));

        // Act
        var festivos = await Consultar(cliente);

        // Assert
        Assert.Null(festivos);
        Assert.Equal(2, red.Llamadas.Count);
    }

    private sealed class Red(Func<int, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public List<string> Llamadas { get; } = [];
        public TimeSpan Espera { get; init; }

        public static HttpResponseMessage Responde(string cuerpo, HttpStatusCode estado = HttpStatusCode.OK) =>
            new(estado) { Content = new StringContent(cuerpo, Encoding.UTF8, "application/json") };

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Llamadas.Add(request.RequestUri!.AbsoluteUri);
            await Task.Delay(Espera, ct);
            return responder(Llamadas.Count);
        }
    }
}
