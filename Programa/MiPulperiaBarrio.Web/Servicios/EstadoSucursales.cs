using Microsoft.AspNetCore.SignalR;
using MiPulperiaBarrio.BusinessLogic.Interface;
using MiPulperiaBarrio.DataAccess.Interface;
using MiPulperiaBarrio.Hubs;

namespace MiPulperiaBarrio.Servicios;

public sealed class EstadoSucursales(ICircuitosSucursales circuitos, IServiceScopeFactory scopes,
    IHubContext<SucursalesHub> hub, ILogger<EstadoSucursales> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        long[] anterior = [];
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    var actual = circuitos.NoDisponibles();
                    if (!actual.SequenceEqual(anterior))
                    {
                        await hub.Clients.All.SendAsync("CircuitosActualizados", stoppingToken);
                        anterior = actual;
                    }

                    var pendientes = circuitos.PendientesDeSondeo();
                    if (pendientes.Length == 0)
                        continue;

                    await using var scope = scopes.CreateAsyncScope();
                    var consultas = scope.ServiceProvider.GetRequiredService<IConsultaRepository>();
                    await Task.WhenAll(pendientes.Select(id => circuitos.Consultar(id,
                        ct => consultas.Inventario("", id, ct, limite: 1), stoppingToken)));
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogWarning(ex, "No se pudo actualizar el estado de las sucursales.");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }
}
