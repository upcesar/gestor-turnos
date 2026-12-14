using GestionTurnos.Dominio.Interfaces.Apis;
using GestionTurnos.Dominio.Interfaces.Files;
using GestionTurnos.Dominio.Interfaces.Repositories;
using GestionTurnos.Infra.Apis;
using GestionTurnos.Infra.Files.Excel;
using GestionTurnos.Infra.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;
using Polly;
using Polly.CircuitBreaker;

namespace GestionTurnos.Infra;

public static class InfraExtensions
{
    public static IServiceCollection AddInfra(this IServiceCollection services)
    {
        services.AddFestivos();
        services.AddHealthChecks()
            .AddDbContextCheck<GestionTurnosDbContext>("postgresql")
            .AddCheck<FestivoHealthCheck>("festivos");

        return services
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
    }

    // Un valor inválido impide arrancar: si no, fallaría más tarde al pedir el listado
    private static void AddFestivos(this IServiceCollection services)
    {
        const int unDia = 86_400;
        services.AddOptions<FestivoOptions>()
            .BindConfiguration(FestivoOptions.Seccion)
            .Validate(o => o.BaseUrl is { IsAbsoluteUri: true } url && url.Scheme.StartsWith("http"),
                "Festivos:BaseUrl debe ser una dirección http o https completa.")
            .Validate(o => o.IntentosAntesDeAbrir >= 2, "Festivos:IntentosAntesDeAbrir debe ser 2 o más.")
            .Validate(o => o.TiempoLimiteSegundos is > 0 and <= unDia,
                "Festivos:TiempoLimiteSegundos debe estar entre 1 y 86400.")
            .Validate(o => o.SegundosAbierto is > 0 and <= unDia,
                "Festivos:SegundosAbierto debe estar entre 1 y 86400.")
            .ValidateOnStart();

        services.AddMemoryCache();
        services.AddSingleton<CircuitBreakerStateProvider>();
        services
            .AddHttpClient<IFestivoClient, NagerFestivoClient>((provider, client) =>
            {
                var url = provider.GetRequiredService<IOptions<FestivoOptions>>().Value.BaseUrl!.AbsoluteUri;
                // Sin la barra final, la ruta relativa sustituiría al último tramo
                client.BaseAddress = new Uri(url.TrimEnd('/') + "/");
            })
            .AddResilienceHandler("festivos", (pipeline, context) =>
            {
                var options = context.ServiceProvider.GetRequiredService<IOptions<FestivoOptions>>().Value;
                var limite = TimeSpan.FromSeconds(options.TiempoLimiteSegundos);
                // La ventana tiene que abarcar todos los intentos de una consulta
                var ventana = Math.Clamp(2L * options.IntentosAntesDeAbrir * options.TiempoLimiteSegundos, 30, unDia);

                pipeline
                    .AddRetry(new HttpRetryStrategyOptions
                    {
                        MaxRetryAttempts = options.IntentosAntesDeAbrir - 1,
                        Delay = TimeSpan.FromMilliseconds(200),
                        BackoffType = DelayBackoffType.Constant,
                        UseJitter = false,
                        // Lo que pida el servidor podría dejar el listado esperando
                        ShouldRetryAfterHeader = false
                    })
                    .AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
                    {
                        FailureRatio = 1,
                        MinimumThroughput = options.IntentosAntesDeAbrir,
                        SamplingDuration = TimeSpan.FromSeconds(ventana),
                        BreakDuration = TimeSpan.FromSeconds(options.SegundosAbierto),
                        StateProvider = context.ServiceProvider.GetRequiredService<CircuitBreakerStateProvider>()
                    })
                    .AddTimeout(limite);
            });
    }

    public static async Task AplicarMigracionesAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<GestionTurnosDbContext>().Database.MigrateAsync();
    }
}
