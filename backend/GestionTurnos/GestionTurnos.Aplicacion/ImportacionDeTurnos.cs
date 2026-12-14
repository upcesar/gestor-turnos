using GestionTurnos.Dominio;
using GestionTurnos.Dominio.Entities;
using GestionTurnos.Dominio.Interfaces.Files;
using GestionTurnos.Dominio.Interfaces.Repositories;

namespace GestionTurnos.Aplicacion;

/// <summary>Alta de turnos desde un archivo, validada fila a fila (ADR 000013).</summary>
public class ImportacionDeTurnos(ITurnoReader reader, TurnoService turnos, IColaboradorRepository colaboradores)
{
    public const int MaximoDeFilas = 10_000;
    public const int MaximoDeBytes = 2 * 1024 * 1024;

    public async Task<Result<InformeDeImportacion>> ImportarAsync(Stream archivo, CancellationToken ct)
    {
        var lectura = reader.Leer(archivo);
        if (!lectura.IsSuccess) return lectura.Error!;
        if (lectura.Value.Count > MaximoDeFilas)
            return new Error(ErrorType.Validation, $"El archivo supera el máximo de {MaximoDeFilas} filas.");

        var importadas = new List<FilaImportada>();
        var fallidas = new List<FilaFallida>();

        // En orden y una a una: si dos filas se solapan, la primera ya está guardada al llegar la segunda
        foreach (var fila in lectura.Value)
        {
            var alta = await ImportarFilaAsync(fila, ct);
            if (alta.IsSuccess)
                importadas.Add(new FilaImportada(fila.Numero, alta.Value.Id));
            else
                fallidas.Add(new FilaFallida(fila.Numero, alta.Error!.Message));
        }

        return new InformeDeImportacion(importadas, fallidas);
    }

    private async Task<Result<Turno>> ImportarFilaAsync(FilaDeImportacion fila, CancellationToken ct)
    {
        if (fila.Error is not null) return fila.Error;
        if (fila.Email is null)
            return new Error(ErrorType.Validation, "El email del colaborador es obligatorio.");

        var email = Colaborador.NormalizarEmail(fila.Email);
        var colaborador = await colaboradores.BuscarPorEmailAsync(email, ct);
        if (colaborador is null)
            return new Error(ErrorType.Validation, $"No existe un colaborador con el email {email}.");

        return await turnos.CrearAsync(colaborador.Id, fila.Fecha, fila.HoraInicio, fila.HoraFin, ct);
    }
}
