using MiPulperiaBarrio.Models;

namespace MiPulperiaBarrio.DataAccess.Interface;

public interface IConsultaRepository
{
    Task<(long Sucursales, long Clientes, long Productos, long ReservasPendientes)> ObtenerTotales(CancellationToken ct);
    Task<IReadOnlyList<FilaInventario>> Inventario(string buscar, long? sucursalId, CancellationToken ct,
        long? productoId = null, int? limite = null);
    Task<IReadOnlyList<FilaReserva>> Reservas(string buscar, string estado, CancellationToken ct, long? clienteId = null);
}
