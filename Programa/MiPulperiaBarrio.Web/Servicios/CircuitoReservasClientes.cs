using Microsoft.Extensions.Caching.Memory;
using MiPulperiaBarrio.BusinessLogic.Interface;
using MiPulperiaBarrio.Models;
using Polly;
using Polly.CircuitBreaker;

namespace MiPulperiaBarrio.Servicios;

public sealed class CircuitoReservasClientes(IMemoryCache cache) : ICircuitoReservasClientes
{
    private sealed record Circuito(ResiliencePipeline Pipeline, CircuitBreakerManualControl Control);

    public async Task Reservar(long clienteId, DateTime? bloqueadoHasta, Func<CancellationToken, Task> reserva,
        CancellationToken ct)
    {
        if (bloqueadoHasta is not { } hasta)
        {
            await reserva(ct);
            return;
        }

        var circuito = cache.GetOrCreate((clienteId, hasta), entrada =>
        {
            entrada.AbsoluteExpiration = new DateTimeOffset(hasta);
            var control = new CircuitBreakerManualControl();
            var pipeline = new ResiliencePipelineBuilder().AddCircuitBreaker(new CircuitBreakerStrategyOptions
            {
                ManualControl = control
            }).Build();
            return new Circuito(pipeline, control);
        })!;

        await circuito.Control.IsolateAsync(ct);
        try
        {
            await circuito.Pipeline.ExecuteAsync(token => new ValueTask(reserva(token)), ct);
        }
        catch (BrokenCircuitException)
        {
            throw new OperacionInventarioException($"El cliente no puede reservar hasta el {hasta.AddHours(-6):dd/MM/yyyy HH:mm}.");
        }
    }
}
