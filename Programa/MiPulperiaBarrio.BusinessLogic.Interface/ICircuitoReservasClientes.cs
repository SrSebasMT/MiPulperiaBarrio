namespace MiPulperiaBarrio.BusinessLogic.Interface;

public interface ICircuitoReservasClientes
{
    Task Reservar(long clienteId, DateTime? bloqueadoHasta, Func<CancellationToken, Task> reserva, CancellationToken ct);
}
