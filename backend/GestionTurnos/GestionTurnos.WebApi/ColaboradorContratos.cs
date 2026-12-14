using GestionTurnos.Dominio.Entities;
using GestionTurnos.Dominio.ValueObjects;

namespace GestionTurnos.WebApi;

// Campos anulables: así es el dominio quien explica, en español, qué dato falta
public record ColaboradorRequest(string? Nombre, string? Email, string? Pais);

public record ColaboradorResponse(Guid Id, string Nombre, string Email, string Pais)
{
    public static ColaboradorResponse Desde(Colaborador colaborador) =>
        new(colaborador.Id, colaborador.Nombre, colaborador.Email, colaborador.Pais.Codigo);
}
