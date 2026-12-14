using GestionTurnos.Infra.Apis;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Polly;
using Polly.CircuitBreaker;

namespace GestionTurnos.UnitTest;

public class FestivoHealthCheckTests
{
    [Theory]
    [InlineData(false, HealthStatus.Healthy)]
    [InlineData(true, HealthStatus.Degraded)]
    public async Task La_salud_de_los_festivos_refleja_el_circuito(bool abierto, HealthStatus esperado)
    {
        // Arrange
        var estado = new CircuitBreakerStateProvider();
        var control = new CircuitBreakerManualControl();
        new ResiliencePipelineBuilder()
            .AddCircuitBreaker(new CircuitBreakerStrategyOptions { StateProvider = estado, ManualControl = control })
            .Build();
        if (abierto) await control.IsolateAsync();

        // Act
        var salud = await new FestivoHealthCheck(estado)
            .CheckHealthAsync(new HealthCheckContext(), CancellationToken.None);

        // Assert
        Assert.Equal(esperado, salud.Status);
    }
}
