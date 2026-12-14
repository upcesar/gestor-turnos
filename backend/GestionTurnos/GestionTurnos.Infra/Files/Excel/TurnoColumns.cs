namespace GestionTurnos.Infra.Files.Excel;

/// <summary>Columnas del archivo de turnos, comunes a la importación y a la exportación.</summary>
internal static class TurnoColumns
{
    public const string Email = "Email";
    public const string Fecha = "Fecha";
    public const string HoraInicio = "HoraInicio";
    public const string HoraFin = "HoraFin";

    /// <summary>En el orden en que se escriben.</summary>
    public static readonly string[] All = [Email, Fecha, HoraInicio, HoraFin];
}
