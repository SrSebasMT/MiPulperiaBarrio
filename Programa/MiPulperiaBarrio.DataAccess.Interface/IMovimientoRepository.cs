namespace MiPulperiaBarrio.DataAccess.Interface;

public interface IMovimientoRepository
{
    Task<bool> Ingresar(long sucursalId, long productoId, int cantidad, CancellationToken ct);
    Task<DateTime?> BloqueoReservas(long clienteId, CancellationToken ct);
    Task Reservar(long clienteId, long sucursalId, long productoId, int cantidad, CancellationToken ct);
    Task<bool> Comprar(long reservaId, CancellationToken ct);
    Task<int> CancelarVencidas(int maximo, CancellationToken ct);
}
