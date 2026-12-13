using System.Net.Mail;

namespace GestionTurnos.Dominio;

/// <summary>Persona con nombre, email y país a la que se asignan turnos.</summary>
public class Colaborador
{
    public Colaborador(string nombre, string email, string pais)
    {
        Id = Guid.NewGuid();
        Modificar(nombre, email, pais);
    }

    // Constructor para la persistencia
    private Colaborador() { }

    public Guid Id { get; private set; }
    public string Nombre { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public Pais Pais { get; private set; } = null!;

    public void Modificar(string nombre, string email, string pais)
    {
        // Se valida todo antes de asignar, para no dejar al colaborador a medias
        var nombreValido = ValidarNombre(nombre);
        var emailValido = NormalizarEmail(email);
        var paisValido = new Pais(pais);

        Nombre = nombreValido;
        Email = emailValido;
        Pais = paisValido;
    }

    private static string ValidarNombre(string nombre) =>
        string.IsNullOrWhiteSpace(nombre)
            ? throw new DominioException("El nombre del colaborador es obligatorio.")
            : nombre.Trim();

    // ADR 000007: el email se compara sin distinguir mayúsculas
    private static string NormalizarEmail(string email)
    {
        var limpio = email.Trim();
        if (!MailAddress.TryCreate(limpio, out var direccion) || direccion.Address != limpio)
            throw new DominioException("El email del colaborador no es válido.");

        return limpio.ToLowerInvariant();
    }
}
