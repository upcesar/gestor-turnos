using Microsoft.Extensions.Diagnostics.HealthChecks;
using Polly.CircuitBreaker;

namespace GestionTurnos.Infra.Apis;

/// <summary>Lee el circuito de festivos sin llamar a la API: su caída degrada, no detiene.</summary>
public class FestivoHealthCheck(CircuitBreakerStateProvider circuito) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct) =>
        Task.FromResult(circuito.CircuitState == CircuitState.Closed
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Degraded("La API de festivos no responde."));
}
