namespace GestionTurnos.Dominio;

/// <summary>Una regla del negocio no se cumple.</summary>
public class DominioException(string mensaje) : Exception(mensaje);
