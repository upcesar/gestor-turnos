namespace GestionTurnos.Dominio.ValueObjects;

/// <summary>País de un colaborador: código ISO 3166-1 de dos letras (ADR 000008).</summary>
public sealed record Pais
{
    private Pais(string codigo) => Codigo = codigo;

    public string Codigo { get; }

    public static Result<Pais> Crear(string codigo)
    {
        var normalizado = codigo.Trim().ToUpperInvariant();
        if (normalizado.Length != 2 || !normalizado.All(char.IsAsciiLetterUpper))
            return new Error(ErrorType.Validation, "El país debe ser un código de dos letras, por ejemplo ES.");

        return new Pais(normalizado);
    }
}
