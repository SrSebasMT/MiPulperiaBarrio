namespace MiPulperiaBarrio.BusinessLogic.Interface;

public interface ICircuitosSucursales
{
    Task<T?> Consultar<T>(long sucursalId, Func<CancellationToken, Task<T>> consulta, CancellationToken ct)
        where T : class;
    long[] NoDisponibles();
    bool Pausada(long sucursalId);
    long[] PendientesDeSondeo();
    Task CambiarPausa(long sucursalId, bool pausar);
}
