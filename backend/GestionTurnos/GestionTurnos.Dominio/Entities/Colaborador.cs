using System.Net.Mail;
using GestionTurnos.Dominio.ValueObjects;

namespace GestionTurnos.Dominio.Entities;

/// <summary>Persona con nombre, email y país a la que se asignan turnos.</summary>
public class Colaborador
{
    public const int MaximoDelNombre = 100;

    /// <summary>El máximo de una dirección de correo (ADR 000035).</summary>
    public const int MaximoDelEmail = 254;

    // Para Crear y para la persistencia
    private Colaborador() { }

    public Guid Id { get; private set; }
    public string Nombre { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public Pais Pais { get; private set; } = null!;

    public static Result<Colaborador> Crear(string nombre, string email, string pais)
    {
        var colaborador = new Colaborador { Id = Guid.NewGuid() };
        var datos = colaborador.Modificar(nombre, email, pais);

        return datos.IsSuccess ? colaborador : datos.Error!;
    }

    public Result Modificar(string nombre, string email, string pais)
    {
        // Se valida todo antes de asignar, para no dejar al colaborador a medias
        if (string.IsNullOrWhiteSpace(nombre))
            return Invalido("El nombre del colaborador es obligatorio.");
        if (nombre.Trim().Length > MaximoDelNombre)
            return Invalido($"El nombre del colaborador no puede superar los {MaximoDelNombre} caracteres.");

        var emailLimpio = email.Trim();
        if (emailLimpio.Length > MaximoDelEmail)
            return Invalido($"El email del colaborador no puede superar los {MaximoDelEmail} caracteres.");
        if (!MailAddress.TryCreate(emailLimpio, out var direccion) || direccion.Address != emailLimpio)
            return Invalido("El email del colaborador no es válido.");

        var paisValido = Pais.Crear(pais);
        if (!paisValido.IsSuccess)
            return paisValido.Error!;

        Nombre = nombre.Trim();
        Email = NormalizarEmail(emailLimpio);
        Pais = paisValido.Value;
        return Result.Success();
    }

    /// <summary>ADR 000007: el email se compara sin distinguir mayúsculas.</summary>
    public static string NormalizarEmail(string email) => email.Trim().ToLowerInvariant();

    private static Error Invalido(string mensaje) => new(ErrorType.Validation, mensaje);
}
