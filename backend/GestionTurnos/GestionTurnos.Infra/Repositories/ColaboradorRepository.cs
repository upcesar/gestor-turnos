using GestionTurnos.Dominio;
using GestionTurnos.Dominio.Entities;
using GestionTurnos.Dominio.Errors;
using GestionTurnos.Dominio.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace GestionTurnos.Infra.Repositories;

public class ColaboradorRepository(GestionTurnosDbContext db) : IColaboradorRepository
{
    public async Task<IReadOnlyList<Colaborador>> ListarAsync(CancellationToken ct) =>
        await db.Colaboradores.AsNoTracking().OrderBy(c => c.Nombre).ToListAsync(ct);

    public Task<Colaborador?> BuscarAsync(Guid id, CancellationToken ct) =>
        db.Colaboradores.SingleOrDefaultAsync(c => c.Id == id, ct);

    public Task<Colaborador?> BuscarPorEmailAsync(string email, CancellationToken ct) =>
        db.Colaboradores.SingleOrDefaultAsync(c => c.Email == email, ct);

    public Task<bool> ExisteEmailAsync(string email, Guid idExcluido, CancellationToken ct) =>
        db.Colaboradores.AnyAsync(c => c.Email == email && c.Id != idExcluido, ct);

    public Task<bool> TieneTurnosAsync(Guid id, CancellationToken ct) =>
        db.Turnos.AnyAsync(t => t.ColaboradorId == id, ct);

    public void Agregar(Colaborador colaborador) => db.Colaboradores.Add(colaborador);

    public void Borrar(Colaborador colaborador) => db.Colaboradores.Remove(colaborador);

    public async Task<Result> GuardarAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return Result.Success();
        }
        // Dos altas simultáneas pueden superar la comprobación previa: decide el índice único
        catch (DbUpdateException e) when (e.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: GestionTurnosDbContext.IndiceEmail
        })
        {
            var email = e.Entries.Select(entry => entry.Entity).OfType<Colaborador>().First().Email;
            return ColaboradorErrors.EmailDuplicado(email);
        }
        // Un turno creado después de la comprobación previa: decide la clave foránea
        catch (Exception e) when (e.SqlState() is PostgresErrorCodes.ForeignKeyViolation)
        {
            return ColaboradorErrors.ConTurnos;
        }
    }
}
