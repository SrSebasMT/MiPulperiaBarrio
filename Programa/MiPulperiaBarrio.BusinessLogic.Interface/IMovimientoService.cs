using MiPulperiaBarrio.Models;

namespace MiPulperiaBarrio.BusinessLogic.Interface;

public interface IMovimientoService
{
    Task<FormularioMovimiento> PrepararFormulario(bool esReserva, MovimientoInventario datos, CancellationToken ct);
    Task<IReadOnlyList<Registro>> SucursalesParaReserva(long productoId, CancellationToken ct);
    Task Ingresar(MovimientoInventario datos, CancellationToken ct);
    Task Reservar(MovimientoInventario datos, CancellationToken ct);
    Task Comprar(long reservaId, CancellationToken ct);
    Task<int> CancelarVencidas(CancellationToken ct);
}
