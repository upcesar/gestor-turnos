using GestionTurnos.Dominio;

namespace GestionTurnos.Aplicacion;

/// <summary>Reglas de colaboradores que dependen de lo almacenado.</summary>
public static class ColaboradorErrors
{
    public static readonly Error NoExiste = new(ErrorType.NotFound, "No existe el colaborador.");

    public static readonly Error ConTurnos = new(
        ErrorType.Conflict, "No se puede borrar un colaborador con turnos.", "Colaborador con turnos");

    public static Error EmailDuplicado(string email) =>
        new(ErrorType.Conflict, $"Ya existe un colaborador con el email {email}.");
}
