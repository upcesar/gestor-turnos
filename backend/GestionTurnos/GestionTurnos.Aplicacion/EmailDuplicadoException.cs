namespace GestionTurnos.Aplicacion;

public class EmailDuplicadoException(string email)
    : Exception($"Ya existe un colaborador con el email {email}.");
