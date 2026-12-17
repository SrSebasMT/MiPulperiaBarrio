using MiPulperiaBarrio.BusinessLogic.Interface;

namespace MiPulperiaBarrio.Servicios;

public sealed class VencimientoReservas(IServiceScopeFactory scopes, ILogger<VencimientoReservas> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        try
        {
            await CancelarVencidas(stoppingToken);
            while (await timer.WaitForNextTickAsync(stoppingToken))
                await CancelarVencidas(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task CancelarVencidas(CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var servicio = scope.ServiceProvider.GetRequiredService<IMovimientoService>();
            var cantidad = await servicio.CancelarVencidas(ct);

            if (cantidad > 0)
                logger.LogInformation("Se cancelaron {Cantidad} reservas vencidas.", cantidad);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "No se pudieron cancelar las reservas vencidas. Se reintentará en la siguiente ejecución.");
        }
    }
}
