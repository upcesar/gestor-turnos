using GestionTurnos.Dominio;
using GestionTurnos.Dominio.Entities;
using GestionTurnos.Dominio.Errors;
using GestionTurnos.Dominio.Interfaces.Repositories;
using GestionTurnos.Dominio.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace GestionTurnos.Infra.Repositories;

public class TurnoRepository(GestionTurnosDbContext db) : ITurnoRepository
{
    public async Task<IReadOnlyList<Turno>> ListarAsync(CancellationToken ct) =>
        await db.Turnos.AsNoTracking().OrderBy(t => t.Inicio).ToListAsync(ct);

    public Task<Turno?> BuscarAsync(Guid id, CancellationToken ct) =>
        db.Turnos.SingleOrDefaultAsync(t => t.Id == id, ct);

    public async Task<IReadOnlyList<Turno>> ListarCercanosAsync(Turno turno, CancellationToken ct)
    {
        // Un turno dura menos de 24 horas: antes de esa ventana ninguno llega a solaparse
        var desde = turno.Inicio.AddDays(-1);
        return await db.Turnos.AsNoTracking()
            .Where(t => t.ColaboradorId == turno.ColaboradorId && t.Inicio > desde && t.Inicio < turno.Fin)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Turno>> ListarCandidatosAsync(RangoDeFechas rango, CancellationToken ct)
    {
        // La misma ventana que los cercanos: un turno dura menos de 24 horas
        var desde = rango.Desde.ToDateTime(TimeOnly.MinValue).AddDays(-1);
        var hasta = rango.Hasta.AddDays(1).ToDateTime(TimeOnly.MinValue);
        return await db.Turnos.AsNoTracking()
            .Where(t => t.Inicio > desde && t.Inicio < hasta)
            .ToListAsync(ct);
    }

    public void Agregar(Turno turno) => db.Turnos.Add(turno);

    public void Borrar(Turno turno) => db.Turnos.Remove(turno);

    public async Task<Result> GuardarAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return Result.Success();
        }
        // Dos peticiones simultáneas pueden superar la comprobación previa: decide la base de datos.
        // La segunda recibe la violación de la exclusión o, si ambas se esperan, un interbloqueo
        catch (Exception e) when (e.SqlState() is PostgresErrorCodes.ExclusionViolation
                                                   or PostgresErrorCodes.DeadlockDetected)
        {
            return Descartar(TurnoErrors.Solape);
        }
        catch (Exception e) when (e.SqlState() is PostgresErrorCodes.ForeignKeyViolation)
        {
            return Descartar(TurnoErrors.ColaboradorNoExiste);
        }
    }

    // El turno rechazado sigue pendiente en el contexto: sin esto se reintentaría en el siguiente guardado
    private Error Descartar(Error error)
    {
        db.ChangeTracker.Clear();
        return error;
    }
}
