using GestionTurnos.Aplicacion;
using GestionTurnos.Aplicacion.Interfaces.Files;
using GestionTurnos.Aplicacion.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace GestionTurnos.Infra;

public static class InfraExtensions
{
    public static IServiceCollection AddInfra(this IServiceCollection services) =>
        services
            .AddDbContext<GestionTurnosDbContext>((provider, options) =>
            {
                var cadena = provider.GetRequiredService<IConfiguration>().GetConnectionString("GestionTurnos")
                    ?? throw new InvalidOperationException("Falta la cadena de conexión 'GestionTurnos'.");
                options.UseNpgsql(cadena);
            })
            .AddScoped<IColaboradorRepository, ColaboradorRepository>()
            .AddScoped<ITurnoRepository, TurnoRepository>()
            .AddScoped<ITurnoReader, ExcelTurnoReader>()
            .AddScoped<ITurnoWriter, ExcelTurnoWriter>();

    public static async Task AplicarMigracionesAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<GestionTurnosDbContext>().Database.MigrateAsync();
    }
}
