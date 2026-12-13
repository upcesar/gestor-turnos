using GestionTurnos.Dominio;

namespace GestionTurnos.Aplicacion;

/// <summary>Reglas de turnos que dependen de lo almacenado.</summary>
public static class TurnoErrors
{
    public static readonly Error NoExiste = new(ErrorType.NotFound, "No existe el turno.");

    // Es un dato del cuerpo de la petición, no el recurso pedido: responde como una validación
    public static readonly Error ColaboradorNoExiste = new(ErrorType.Validation, "No existe el colaborador.");

    public static readonly Error Solape = new(
        ErrorType.Conflict, "El turno se solapa con otro turno del colaborador.", "Turno solapado");
}
