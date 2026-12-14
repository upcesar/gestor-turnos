using System.Net;
using System.Text;

namespace GestionTurnos.IntegrationTest;

/// <summary>La API de festivos, simulada en su frontera HTTP.</summary>
public class NagerSimulado : HttpMessageHandler
{
    private readonly Dictionary<string, string> _festivos = [];

    public bool Caida { get; set; }

    public void Festivo(string pais, DateOnly fecha, bool nacional = true)
    {
        var clave = $"{pais}/{fecha.Year}";
        var esNacional = nacional ? "true" : "false";
        var festivo = FormattableString.Invariant(
            $$"""{"date":"{{fecha:yyyy-MM-dd}}","name":"Festivo","countryCode":"{{pais}}","nationalHoliday":{{esNacional}},"subdivisionCodes":null,"holidayTypes":["Public"]}""");
        _festivos[clave] = _festivos.TryGetValue(clave, out var otros) ? $"{otros},{festivo}" : festivo;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        if (Caida) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));

        // .../Holidays/{pais}/{anio}
        var partes = request.RequestUri!.AbsolutePath.Split('/');
        var cuerpo = $"[{_festivos.GetValueOrDefault($"{partes[^2]}/{partes[^1]}")}]";
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(cuerpo, Encoding.UTF8, "application/json")
        });
    }
}
