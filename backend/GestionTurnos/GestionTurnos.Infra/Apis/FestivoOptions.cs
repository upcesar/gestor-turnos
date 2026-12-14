namespace GestionTurnos.Infra.Apis;

/// <summary>Sección «Festivos» de la configuración (ADR 000018).</summary>
public class FestivoOptions
{
    public const string Seccion = "Festivos";

    public Uri? BaseUrl { get; set; } = new("https://nagerholidays.com/api/v4/");
    public int TiempoLimiteSegundos { get; set; } = 3;

    /// <summary>Intentos por consulta, contando el primero, y fallos que abren el circuito.</summary>
    public int IntentosAntesDeAbrir { get; set; } = 3;

    public int SegundosAbierto { get; set; } = 30;
}
