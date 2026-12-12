namespace GestionTurnos.Dominio;

/// <summary>País de un colaborador: código ISO 3166-1 de dos letras (ADR 000008).</summary>
public sealed record Pais
{
    public Pais(string codigo)
    {
        var normalizado = codigo.Trim().ToUpperInvariant();
        if (normalizado.Length != 2 || !normalizado.All(char.IsAsciiLetterUpper))
            throw new DominioException("El país debe ser un código de dos letras, por ejemplo ES.");

        Codigo = normalizado;
    }

    public string Codigo { get; }
}
