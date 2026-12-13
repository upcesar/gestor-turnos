using Npgsql;

namespace GestionTurnos.Infra;

internal static class PostgresErrors
{
    // EF Core envuelve el error de PostgreSQL en más o menos capas según si lo considera transitorio
    public static string? SqlState(this Exception? excepcion) => excepcion switch
    {
        null => null,
        PostgresException postgres => postgres.SqlState,
        _ => excepcion.InnerException.SqlState()
    };
}
