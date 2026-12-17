using System.Collections.Concurrent;
using MiPulperiaBarrio.BusinessLogic.Interface;
using Npgsql;
using Polly;
using Polly.CircuitBreaker;

namespace MiPulperiaBarrio.Servicios;

public sealed class CircuitosSucursales : ICircuitosSucursales
{
    private readonly ConcurrentDictionary<long, Circuito> circuitos = new();
    private sealed record Circuito(ResiliencePipeline Pipeline, CircuitBreakerStateProvider Estado,
        CircuitBreakerManualControl Control);

    public async Task<T?> Consultar<T>(long sucursalId, Func<CancellationToken, Task<T>> consulta, CancellationToken ct)
        where T : class
    {
        try
        {
            return await Obtener(sucursalId).Pipeline.ExecuteAsync(token => new ValueTask<T>(consulta(token)), ct);
        }
        catch (BrokenCircuitException)
        {
            return null;
        }
        catch (NpgsqlException ex) when (ex.IsTransient && !ct.IsCancellationRequested)
        {
            return null;
        }
        catch (TimeoutException) when (!ct.IsCancellationRequested)
        {
            return null;
        }
    }

    public long[] NoDisponibles() => circuitos
        .Where(par => par.Value.Estado.CircuitState != CircuitState.Closed)
        .Select(par => par.Key).Order().ToArray();

    public long[] PendientesDeSondeo() => circuitos
        .Where(par => par.Value.Estado.CircuitState == CircuitState.Open)
        .Select(par => par.Key).ToArray();

    public bool Pausada(long sucursalId) =>
        circuitos.TryGetValue(sucursalId, out var circuito) && circuito.Estado.CircuitState == CircuitState.Isolated;

    public async Task CambiarPausa(long sucursalId, bool pausar)
    {
        var circuito = Obtener(sucursalId);
        if (pausar)
            await circuito.Control.IsolateAsync();
        else if (circuito.Estado.CircuitState == CircuitState.Isolated)
            await circuito.Control.CloseAsync();
    }

    private Circuito Obtener(long sucursalId) => circuitos.GetOrAdd(sucursalId, static _ =>
    {
        var estado = new CircuitBreakerStateProvider();
        var control = new CircuitBreakerManualControl();
        var pipeline = new ResiliencePipelineBuilder().AddCircuitBreaker(new CircuitBreakerStrategyOptions
        {
            ShouldHandle = new PredicateBuilder()
                .Handle<NpgsqlException>(ex => ex.IsTransient)
                .Handle<TimeoutException>(),
            FailureRatio = 0.5,
            MinimumThroughput = 2,
            SamplingDuration = TimeSpan.FromSeconds(30),
            BreakDuration = TimeSpan.FromSeconds(15),
            StateProvider = estado,
            ManualControl = control
        }).Build();
        return new(pipeline, estado, control);
    });
}
